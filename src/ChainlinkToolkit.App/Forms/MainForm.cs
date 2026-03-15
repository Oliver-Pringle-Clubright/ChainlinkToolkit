using System.Text.Json;
using ChainlinkToolkit.Core;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace ChainlinkToolkit.App.Forms;

public partial class MainForm : Form
{
    private readonly IServiceProvider _services;
    private readonly ToolkitSettings _settings;

    // Cached data for cross-feature use
    private List<NetworkRecord> _cachedNetworks = new();
    private List<FunctionsTemplate> _loadedTemplates = new();
    private ParsedAbi? _currentParsedAbi;
    private string _currentAbiJson = string.Empty;
    private AbiFunction? _selectedContractFunction;
    private readonly List<(Label Label, TextBox Input)> _dynamicParamControls = new();
    private Dictionary<string, (decimal NativeBalance, List<string> Consumers, List<VrfConsumerDetail>? ConsumerDetails)> _vrfOnChainData = new();
    private Dictionary<string, (List<string> Consumers, FunctionsSubscriptionInfo? OnChainInfo)> _funcSubOnChainData = new();

    // Unfiltered data for VRF/Functions grids — used by filter combos
    private List<object> _allVrfRows = new();
    private List<object> _allFuncSubRows = new();

    // Centralized wallet balance cache — populated during dashboard load,
    // consumed by Networks, VRF, Functions tabs to avoid redundant RPC calls.
    private Dictionary<(string Address, int ChainId), (WalletBalance Balance, DateTime FetchedAtUtc)> _walletBalanceCache = new();
    private static readonly TimeSpan BalanceCacheTtl = TimeSpan.FromMinutes(5);

    // Grid sort state — tracks current sort column and direction per grid
    private readonly Dictionary<string, (string Column, bool Ascending)> _gridSortState = new();

    // Event sync — periodic background sync of on-chain events
    private System.Windows.Forms.Timer? _eventSyncTimer;
    private CancellationTokenSource? _eventSyncCts;

    /// <summary>
    /// Returns chain IDs classified as testnets from cached network data.
    /// </summary>
    private HashSet<int> GetTestnetChainIds()
    {
        var ids = new HashSet<int>();
        foreach (var net in _cachedNetworks)
        {
            if (net.ConfigJson is null) continue;
            try
            {
                var cfg = System.Text.Json.JsonSerializer.Deserialize<ChainlinkToolkit.Core.Configuration.NetworkConfig>(net.ConfigJson);
                if (cfg?.IsTestnet == true)
                    ids.Add(net.ChainId);
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[ChainlinkToolkit] NetworkConfig deserialization failed: {ex.Message}"); }
        }
        return ids;
    }

    /// <summary>
    /// Invalidates a cached wallet balance entry so the next query fetches fresh data.
    /// </summary>
    private void InvalidateCachedBalance(string address, int chainId)
    {
        _walletBalanceCache.Remove((address.ToLowerInvariant(), chainId));
    }

    /// <summary>
    /// Gets a cached wallet balance, or queries the blockchain if not cached or expired.
    /// </summary>
    private async Task<WalletBalance> GetCachedBalanceAsync(string address, int chainId)
    {
        var key = (address.ToLowerInvariant(), chainId);
        if (_walletBalanceCache.TryGetValue(key, out var cached) &&
            DateTime.UtcNow - cached.FetchedAtUtc < BalanceCacheTtl)
            return cached.Balance;

        // Fallback: query blockchain and cache the result
        var walletService = _services.GetRequiredService<IWalletService>();
        var bal = await walletService.GetBalanceAsync(address, chainId);
        _walletBalanceCache[key] = (bal, DateTime.UtcNow);
        return bal;
    }

    /// <summary>
    /// Sorts a DataGridView bound to any list of anonymous types.
    /// Toggles ascending/descending per column, using alphanumeric-aware comparison.
    /// </summary>
    private void SortGrid(DataGridView grid, int columnIndex)
    {
        if (grid.DataSource is not System.Collections.IList rawList || rawList.Count == 0 || columnIndex < 0)
            return;

        var colName = grid.Columns[columnIndex].DataPropertyName;
        if (string.IsNullOrEmpty(colName))
            colName = grid.Columns[columnIndex].Name;

        var gridKey = grid.Name;
        bool ascending = true;
        if (_gridSortState.TryGetValue(gridKey, out var prev) && prev.Column == colName && prev.Ascending)
            ascending = false;

        _gridSortState[gridKey] = (colName, ascending);

        var prop = rawList[0]!.GetType().GetProperty(colName);
        if (prop is null) return;

        // Copy to object list, sort, and re-bind
        var items = new List<object>(rawList.Count);
        foreach (var item in rawList) items.Add(item!);

        items.Sort((a, b) =>
        {
            var va = prop.GetValue(a);
            var vb = prop.GetValue(b);
            int cmp = CompareValues(va, vb);
            return ascending ? cmp : -cmp;
        });

        grid.DataSource = null;
        grid.DataSource = items;

        // Show sort glyph
        grid.Columns[columnIndex].HeaderCell.SortGlyphDirection =
            ascending ? SortOrder.Ascending : SortOrder.Descending;
    }

    /// <summary>
    /// Same as SortGrid but operates on the master list and re-applies filter afterward.
    /// Used for VRF and Functions grids that have filter combos.
    /// </summary>
    private void SortFilteredGrid(DataGridView grid, int columnIndex,
        List<object> masterList, Action applyFilter)
    {
        if (masterList.Count == 0 || columnIndex < 0)
            return;

        var colName = grid.Columns[columnIndex].DataPropertyName;
        if (string.IsNullOrEmpty(colName))
            colName = grid.Columns[columnIndex].Name;

        var gridKey = grid.Name;
        bool ascending = true;
        if (_gridSortState.TryGetValue(gridKey, out var prev) && prev.Column == colName && prev.Ascending)
            ascending = false;

        _gridSortState[gridKey] = (colName, ascending);

        var prop = masterList[0].GetType().GetProperty(colName);
        if (prop is null) return;

        masterList.Sort((a, b) =>
        {
            var va = prop.GetValue(a);
            var vb = prop.GetValue(b);
            int cmp = CompareValues(va, vb);
            return ascending ? cmp : -cmp;
        });

        applyFilter();

        // Show sort glyph after re-bind
        if (columnIndex < grid.Columns.Count)
            grid.Columns[columnIndex].HeaderCell.SortGlyphDirection =
                ascending ? SortOrder.Ascending : SortOrder.Descending;
    }

    private static int CompareValues(object? a, object? b)
    {
        if (a is null && b is null) return 0;
        if (a is null) return -1;
        if (b is null) return 1;

        // Try numeric comparison for strings that look like numbers
        var sa = a.ToString() ?? "";
        var sb = b.ToString() ?? "";
        if (decimal.TryParse(sa.Replace(",", ""), out var da) &&
            decimal.TryParse(sb.Replace(",", ""), out var db))
            return da.CompareTo(db);

        if (a is IComparable ca)
            return ca.CompareTo(b);

        return string.Compare(sa, sb, StringComparison.OrdinalIgnoreCase);
    }

    public MainForm(IServiceProvider services)
    {
        _services = services;
        _settings = services.GetRequiredService<ToolkitSettings>();

        InitializeComponent();

        // Populate settings fields from current configuration
        txtSqlConn.Text = _settings.SqlConnectionString;
        txtScanRoot.Text = _settings.ProjectScanRoot;

        // Load initial data after the form is shown
        Shown += MainForm_Shown;

        // Event sync timer — runs every 60 seconds
        _eventSyncTimer = new System.Windows.Forms.Timer { Interval = 60_000 };
        _eventSyncTimer.Tick += EventSyncTimer_Tick;

        // Dispose event sync resources when the form closes
        FormClosing += (_, _) =>
        {
            _eventSyncTimer?.Stop();
            _eventSyncTimer?.Dispose();
            _eventSyncCts?.Cancel();
            _eventSyncCts?.Dispose();
        };
    }

    // ────────────────────────────────────────────────────────────────────
    //  Lifecycle
    // ────────────────────────────────────────────────────────────────────

    private async void MainForm_Shown(object? sender, EventArgs e)
    {
        await LoadNetworksAsync();
        await LoadWalletsAsync();
        await LoadProjectsAsync();
        await LoadVrfAsync();
        await LoadFuncSubsAsync();
        await LoadDashboardAsync();

        _eventSyncTimer?.Start();
    }

    // ════════════════════════════════════════════════════════════════════
    //  DASHBOARD  –  Cross-Chain Aggregation
    // ════════════════════════════════════════════════════════════════════

    private async Task LoadDashboardAsync()
    {
        try
        {
            SetStatus("Loading cross-chain dashboard...");

            // ── Basic info ──────────────────────────────────────────
            lblActiveNetwork.Text = $"Default Network: {_settings.DefaultNetwork}";
            lblMcpStatus.Text = _settings.Mcp.Enabled
                ? $"MCP Server: Running ({_settings.Mcp.ServerName} v{_settings.Mcp.ServerVersion})"
                : "MCP Server: Disabled";

            var walletRepo = _services.GetRequiredService<WalletRepository>();
            var activeWallet = await walletRepo.GetActiveAsync();
            if (activeWallet is not null)
            {
                lblActiveWallet.Text = $"Active Wallet: {activeWallet.Name} ({activeWallet.Address})";
                // Balance will be appended after the wallet balance cache is populated below
            }
            else
            {
                lblActiveWallet.Text = "Active Wallet: (none set) — go to Wallets tab or Settings to set one";
            }

            // ── Gather network list ─────────────────────────────────
            var networkRepo = _services.GetRequiredService<NetworkRepository>();
            var networks = await networkRepo.GetAllAsync();
            _cachedNetworks = networks;
            var enabledNetworks = networks.Where(n => n.IsEnabled).ToList();

            // ── Aggregate VRF subscriptions ─────────────────────────
            var vrfRepo = _services.GetRequiredService<VrfSubscriptionRepository>();
            var allVrfSubs = await vrfRepo.GetAllAsync();
            decimal totalVrfLink = allVrfSubs.Sum(s => s.LinkBalance);

            // ── Aggregate Functions subscriptions ───────────────────
            var subRepo = _services.GetRequiredService<SubscriptionRepository>();
            var allFuncSubs = await subRepo.GetAllAsync();
            decimal totalFuncLink = allFuncSubs.Sum(s => s.LinkBalance);

            // ── Aggregate Automation upkeeps ────────────────────────
            var autoRepo = _services.GetRequiredService<AutomationUpkeepRepository>();
            var allUpkeeps = new List<AutomationUpkeepRecord>();
            foreach (var net in enabledNetworks)
            {
                var upkeeps = await autoRepo.GetAllAsync(net.ChainId);
                allUpkeeps.AddRange(upkeeps);
            }
            decimal totalAutoLink = allUpkeeps.Sum(u => u.Balance);

            // ── Recent transactions ─────────────────────────────────
            var txRepo = _services.GetRequiredService<TransactionRepository>();
            int recentTxCount = await txRepo.GetCountSinceAsync(DateTime.UtcNow.AddHours(-24));
            var recentTx = await txRepo.GetRecentAcrossAllChainsAsync(20);

            // ── Classify networks as mainnet/testnet ─────────────
            var testnetChainIds = new HashSet<int>();
            foreach (var net in enabledNetworks)
            {
                if (net.ConfigJson is not null)
                {
                    try
                    {
                        var cfg = System.Text.Json.JsonSerializer.Deserialize<ChainlinkToolkit.Core.Configuration.NetworkConfig>(net.ConfigJson);
                        if (cfg?.IsTestnet == true)
                            testnetChainIds.Add(net.ChainId);
                    }
                    catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[ChainlinkToolkit] NetworkConfig deserialization failed: {ex.Message}"); }
                }
            }

            // ── Split LINK by mainnet/testnet ─────────────────────
            decimal mainnetLink = allVrfSubs.Where(s => !testnetChainIds.Contains(s.ChainId)).Sum(s => s.LinkBalance)
                                + allFuncSubs.Where(s => !testnetChainIds.Contains(s.ChainId)).Sum(s => s.LinkBalance)
                                + allUpkeeps.Where(u => !testnetChainIds.Contains(u.ChainId)).Sum(u => u.Balance);
            decimal testnetLink = allVrfSubs.Where(s => testnetChainIds.Contains(s.ChainId)).Sum(s => s.LinkBalance)
                                + allFuncSubs.Where(s => testnetChainIds.Contains(s.ChainId)).Sum(s => s.LinkBalance)
                                + allUpkeeps.Where(u => testnetChainIds.Contains(u.ChainId)).Sum(u => u.Balance);

            // ── Aggregate ETH + wallet LINK across all wallets on ALL enabled networks ──
            // This also populates the centralized _walletBalanceCache used by all tabs.
            decimal mainnetEth = 0, testnetEth = 0;
            decimal mainnetWalletLink = 0, testnetWalletLink = 0;
            var walletLinkByChain = new Dictionary<int, decimal>();
            var walletLinkByAddress = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            var wallets = await walletRepo.GetAllAsync();
            var newBalanceCache = new Dictionary<(string Address, int ChainId), (WalletBalance Balance, DateTime FetchedAtUtc)>();
            if (wallets.Count > 0 && enabledNetworks.Count > 0)
            {
                SetStatus("Querying wallet balances across all networks (parallel)...");
                var walletService = _services.GetRequiredService<IWalletService>();

                // Fire all balance queries in parallel — the RPC rate limiter handles throttling
                var balanceTasks = new List<(string Address, int ChainId, bool IsTestnet, Task<WalletBalance> Task)>();
                foreach (var net in enabledNetworks)
                {
                    bool isTestnet = testnetChainIds.Contains(net.ChainId);
                    foreach (var w in wallets)
                    {
                        balanceTasks.Add((w.Address, net.ChainId, isTestnet, walletService.GetBalanceAsync(w.Address, net.ChainId)));
                    }
                }

                // Await all tasks and aggregate results
                foreach (var (address, chainId, isTestnet, task) in balanceTasks)
                {
                    try
                    {
                        var bal = await task;
                        newBalanceCache[(address.ToLowerInvariant(), chainId)] = (bal, DateTime.UtcNow);
                        if (isTestnet)
                        {
                            testnetEth += bal.EthBalance;
                            testnetWalletLink += bal.LinkBalance;
                        }
                        else
                        {
                            mainnetEth += bal.EthBalance;
                            mainnetWalletLink += bal.LinkBalance;
                        }
                        walletLinkByChain[chainId] = walletLinkByChain.GetValueOrDefault(chainId) + bal.LinkBalance;
                        walletLinkByAddress[address] = walletLinkByAddress.GetValueOrDefault(address) + bal.LinkBalance;
                    }
                    catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[ChainlinkToolkit] Balance query failed: {ex.Message}"); }
                }
            }
            _walletBalanceCache = newBalanceCache;

            // ── Update active wallet label with cached balance ────
            if (activeWallet is not null && enabledNetworks.Count > 0)
            {
                var defaultNet = enabledNetworks.FirstOrDefault(n => n.Name == _settings.DefaultNetwork)
                    ?? enabledNetworks[0];
                var awCacheKey = (activeWallet.Address.ToLowerInvariant(), defaultNet.ChainId);
                if (_walletBalanceCache.TryGetValue(awCacheKey, out var awBalCached))
                {
                    lblActiveWallet.Text += $"  —  {awBalCached.Balance.EthBalance:N6} ETH / {awBalCached.Balance.LinkBalance:N4} LINK on {defaultNet.Name}";
                }
            }

            // ── Compute totals (subscription LINK + wallet LINK) ────
            mainnetLink += mainnetWalletLink;
            testnetLink += testnetWalletLink;
            decimal totalLink = mainnetLink + testnetLink;
            decimal totalEth = mainnetEth + testnetEth;
            int totalSubs = allVrfSubs.Count + allFuncSubs.Count + allUpkeeps.Count;

            // ── Populate summary cards (All Wallets) ─────────────
            lblTotalLinkValue.Text = $"Mainnet: {mainnetLink:N4}";
            lblTotalLinkTestnet.Text = $"Testnet: {testnetLink:N4}";
            lblTotalEthValue.Text = $"Mainnet: {mainnetEth:N6}";
            lblTotalEthTestnet.Text = $"Testnet: {testnetEth:N6}";
            lblActiveSubsValue.Text = totalSubs.ToString();
            lblChainsValue.Text = enabledNetworks.Count.ToString();
            lblRecentTxValue.Text = recentTxCount.ToString();

            // ── Active Wallet summary (simple totals, no mainnet/testnet split)
            if (activeWallet is not null)
            {
                var awAddress = activeWallet.Address;
                var awVrf = allVrfSubs.Where(s => s.Owner.Equals(awAddress, StringComparison.OrdinalIgnoreCase)).ToList();
                var awFunc = allFuncSubs.Where(s => s.Owner.Equals(awAddress, StringComparison.OrdinalIgnoreCase)).ToList();
                var awUpkeeps = allUpkeeps.Where(u => u.Admin.Equals(awAddress, StringComparison.OrdinalIgnoreCase)).ToList();

                int awSubCount = awVrf.Count + awFunc.Count + awUpkeeps.Count;

                decimal awEth = 0;
                decimal awLink = 0;
                if (enabledNetworks.Count > 0)
                {
                    var defNet = enabledNetworks.FirstOrDefault(n => n.Name == _settings.DefaultNetwork)
                        ?? enabledNetworks[0];
                    var cacheKey = (awAddress.ToLowerInvariant(), defNet.ChainId);
                    if (_walletBalanceCache.TryGetValue(cacheKey, out var awBal))
                    {
                        awEth = awBal.Balance.EthBalance;
                        awLink = awBal.Balance.LinkBalance;
                    }
                }

                lblAwLinkValue.Text = awLink.ToString("N4");
                lblAwEthValue.Text = awEth.ToString("N6");
                lblAwSubsValue.Text = awSubCount.ToString();
                lblActiveWalletHeader.Text = $"Active Wallet: {activeWallet.Name}";
            }
            else
            {
                lblAwLinkValue.Text = "—";
                lblAwEthValue.Text = "—";
                lblAwSubsValue.Text = "—";
                lblActiveWalletHeader.Text = "Active Wallet: (none)";
            }

            // ── Cross-chain overview grid ───────────────────────────
            var crossChainRows = new List<object>();
            foreach (var net in enabledNetworks)
            {
                var netVrfSubs = allVrfSubs.Where(s => s.ChainId == net.ChainId).ToList();
                var netFuncSubs = allFuncSubs.Where(s => s.ChainId == net.ChainId).ToList();
                var netUpkeeps = allUpkeeps.Where(u => u.ChainId == net.ChainId).ToList();
                decimal netLink = netVrfSubs.Sum(s => s.LinkBalance)
                                + netFuncSubs.Sum(s => s.LinkBalance)
                                + netUpkeeps.Sum(u => u.Balance)
                                + walletLinkByChain.GetValueOrDefault(net.ChainId);

                crossChainRows.Add(new
                {
                    Network = net.Name,
                    net.ChainId,
                    VrfSubs = netVrfSubs.Count,
                    FuncSubs = netFuncSubs.Count,
                    Upkeeps = netUpkeeps.Count,
                    TotalLINK = netLink.ToString("N4"),
                    Status = net.IsEnabled ? "Connected" : "Disabled"
                });
            }
            dgvCrossChain.DataSource = crossChainRows;

            // ── Subscription health list ────────────────────────────
            lstSubscriptionHealth.Items.Clear();

            foreach (var vrf in allVrfSubs)
            {
                var netName = networks.FirstOrDefault(n => n.ChainId == vrf.ChainId)?.Name ?? vrf.ChainId.ToString();
                var status = vrf.LinkBalance < 1m ? "[LOW]" : "[OK]";
                lstSubscriptionHealth.Items.Add(
                    $"{status} VRF #{vrf.SubscriptionId} on {netName} - {vrf.LinkBalance:N4} LINK");
            }

            foreach (var func in allFuncSubs)
            {
                var netName = networks.FirstOrDefault(n => n.ChainId == func.ChainId)?.Name ?? func.ChainId.ToString();
                var status = func.LinkBalance < 1m ? "[LOW]" : "[OK]";
                lstSubscriptionHealth.Items.Add(
                    $"{status} Functions #{func.SubscriptionId} on {netName} - {func.LinkBalance:N4} LINK");
            }

            foreach (var upkeep in allUpkeeps)
            {
                var netName = networks.FirstOrDefault(n => n.ChainId == upkeep.ChainId)?.Name ?? upkeep.ChainId.ToString();
                string status;
                if (upkeep.Paused) status = "[PAUSED]";
                else if (upkeep.Balance < 1m) status = "[LOW]";
                else status = "[OK]";
                lstSubscriptionHealth.Items.Add(
                    $"{status} Upkeep {upkeep.UpkeepId[..Math.Min(10, upkeep.UpkeepId.Length)]}... on {netName} - {upkeep.Balance:N4} LINK");
            }

            // ── Recent activity list ────────────────────────────────
            lstRecentActivity.Items.Clear();
            foreach (var tx in recentTx)
            {
                var netName = networks.FirstOrDefault(n => n.ChainId == tx.ChainId)?.Name ?? tx.ChainId.ToString();
                var hash = tx.TransactionHash.Length > 14
                    ? tx.TransactionHash[..6] + "..." + tx.TransactionHash[^6..]
                    : tx.TransactionHash;
                var result = tx.Success ? "OK" : "FAIL";
                lstRecentActivity.Items.Add(
                    $"[{tx.Timestamp:HH:mm}] {result} {tx.Method ?? "transfer"} on {netName} ({hash})");
            }

            lblDashboardStatus.Text = $"Dashboard loaded - {totalSubs} subscriptions across {enabledNetworks.Count} chains, {totalLink:N2} LINK total";
            SetStatus("Ready");

            await LoadRpcHealthAsync();
        }
        catch (Exception ex)
        {
            lblDashboardStatus.Text = $"Error loading dashboard: {ex.Message}";
            SetStatus("Error");
        }
    }

    private async Task LoadRpcHealthAsync()
    {
        try
        {
            var service = _services.GetRequiredService<IRpcHealthService>();
            var report = await service.GetHealthReportAsync();
            dgvRpcHealth.DataSource = report.Endpoints.Select(e => new
            {
                Network = e.NetworkName,
                e.ChainId,
                e.RpcUrl,
                Reachable = e.IsReachable ? "Yes" : "No",
                Latency = e.IsReachable ? $"{e.LatencyMs:N0}ms" : "\u2014",
                Block = e.IsReachable ? e.LatestBlock.ToString("N0") : "\u2014",
                Circuit = e.CircuitBreakerState,
                Failures = e.ConsecutiveFailures,
                Error = e.LastErrorMessage ?? ""
            }).ToList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ChainlinkToolkit] RPC health load failed: {ex.Message}");
        }
    }

    private async void BtnFundAllUnderThreshold_Click(object? sender, EventArgs e)
    {
        var threshold = numFundingThreshold.Value;
        try
        {
            SetStatus("Scanning for underfunded subscriptions...");
            var vrfRepo = _services.GetRequiredService<VrfSubscriptionRepository>();
            var funcRepo = _services.GetRequiredService<SubscriptionRepository>();
            var allVrf = await vrfRepo.GetAllAsync();
            var allFunc = await funcRepo.GetAllAsync();

            var underfundedVrf = allVrf.Where(s => s.LinkBalance < threshold).ToList();
            var underfundedFunc = allFunc.Where(s => s.LinkBalance < threshold).ToList();
            int total = underfundedVrf.Count + underfundedFunc.Count;

            if (total == 0)
            {
                MessageBox.Show($"All subscriptions have >= {threshold} LINK.", "No Action Needed", MessageBoxButtons.OK, MessageBoxIcon.Information);
                SetStatus("Ready");
                return;
            }

            var msg = $"Found {total} underfunded subscription(s):\n\n";
            msg += $"  VRF: {underfundedVrf.Count} subscriptions\n";
            msg += $"  Functions: {underfundedFunc.Count} subscriptions\n\n";
            msg += $"Top up each to {threshold} LINK?";

            if (MessageBox.Show(msg, "Fund Under-Threshold", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            { SetStatus("Ready"); return; }

            int funded = 0, failed = 0;
            var vrfService = _services.GetRequiredService<IVrfService>();
            var funcService = _services.GetRequiredService<IFunctionsService>();

            foreach (var sub in underfundedVrf)
            {
                try
                {
                    var amount = threshold - sub.LinkBalance;
                    SetStatus($"Funding VRF #{sub.SubscriptionId} with {amount:N4} LINK...");
                    await vrfService.FundSubscriptionAsync(sub.SubscriptionId, amount, sub.ChainId);
                    funded++;
                }
                catch { failed++; }
            }
            foreach (var sub in underfundedFunc)
            {
                try
                {
                    var amount = threshold - sub.LinkBalance;
                    SetStatus($"Funding Functions #{sub.SubscriptionId} with {amount:N4} LINK...");
                    await funcService.FundSubscriptionAsync((ulong)sub.SubscriptionId, amount, sub.ChainId);
                    funded++;
                }
                catch { failed++; }
            }

            await LoadDashboardAsync();
            MessageBox.Show($"Funding complete!\n\nFunded: {funded}\nFailed: {failed}", "Results", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show($"Error: {ex.Message}", "Funding Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private async void BtnRefreshDashboard_Click(object? sender, EventArgs e)
    {
        await LoadDashboardAsync();
    }

    // ────────────────────────────────────────────────────────────────────
    //  Event Sync — periodic background sync of on-chain events
    // ────────────────────────────────────────────────────────────────────

    private async void EventSyncTimer_Tick(object? sender, EventArgs e)
    {
        await RunEventSyncAsync();
    }

    private async Task RunEventSyncAsync()
    {
        try
        {
            _eventSyncTimer?.Stop(); // Prevent overlapping runs
            _eventSyncCts?.Cancel();
            _eventSyncCts = new CancellationTokenSource(TimeSpan.FromMinutes(2));

            var syncService = _services.GetRequiredService<IEventSyncService>();

            // Subscribe to progress for status updates
            void OnProgress(EventSyncProgress p)
            {
                if (InvokeRequired)
                    BeginInvoke(() => SetStatus($"Syncing events: {p.NetworkName} ({p.Stage}) — {p.NewEventsFound} new"));
                else
                    SetStatus($"Syncing events: {p.NetworkName} ({p.Stage}) — {p.NewEventsFound} new");
            }

            syncService.OnProgress += OnProgress;
            try
            {
                await syncService.SyncAllAsync(_eventSyncCts.Token);
            }
            finally
            {
                syncService.OnProgress -= OnProgress;
            }

            if (InvokeRequired)
                BeginInvoke(() => SetStatus("Event sync complete."));
            else
                SetStatus("Event sync complete.");
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ChainlinkToolkit] Event sync error: {ex.Message}");
        }
        finally
        {
            _eventSyncTimer?.Start(); // Re-enable for next cycle
        }
    }

    private async void BtnSyncEvents_Click(object? sender, EventArgs e)
    {
        await RunEventSyncAsync();
        // Refresh VRF and Functions grids after sync to pick up new data
        await LoadVrfAsync();
        await LoadFuncSubsAsync();
    }

    // ════════════════════════════════════════════════════════════════════
    //  NETWORKS
    // ════════════════════════════════════════════════════════════════════

    private async Task LoadNetworksAsync()
    {
        try
        {
            SetStatus("Loading networks...");
            var repo = _services.GetRequiredService<NetworkRepository>();
            var networks = await repo.GetAllAsync();
            _cachedNetworks = networks;

            // Get active wallet for balance columns (from cache)
            var walletRepo2 = _services.GetRequiredService<WalletRepository>();
            var activeW = await walletRepo2.GetActiveAsync();

            var faucetUrls = new Dictionary<int, string>
            {
                [11155111] = "https://faucets.chain.link/sepolia",
                [80002] = "https://faucets.chain.link/polygon-amoy",
                [43113] = "https://faucets.chain.link/fuji",
                [421614] = "https://faucets.chain.link/arbitrum-sepolia",
                [84532] = "https://faucets.chain.link/base-sepolia",
                [11155420] = "https://faucets.chain.link/optimism-sepolia",
            };

            var rows = new List<object>();
            foreach (var n in networks)
            {
                string linkBal = "", ethBal = "";
                if (activeW is not null && n.IsEnabled)
                {
                    var cacheKey = (activeW.Address.ToLowerInvariant(), n.ChainId);
                    if (_walletBalanceCache.TryGetValue(cacheKey, out var cachedBal))
                    {
                        linkBal = cachedBal.Balance.LinkBalance.ToString("N4");
                        ethBal = cachedBal.Balance.EthBalance.ToString("N6");
                    }
                }

                // Determine if testnet from ConfigJson
                bool isTestnet = false;
                if (n.ConfigJson is not null)
                {
                    try
                    {
                        var cfg = System.Text.Json.JsonSerializer.Deserialize<ChainlinkToolkit.Core.Configuration.NetworkConfig>(n.ConfigJson);
                        isTestnet = cfg?.IsTestnet == true;
                    }
                    catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[ChainlinkToolkit] NetworkConfig deserialization failed: {ex.Message}"); }
                }

                rows.Add(new
                {
                    n.Id,
                    n.Name,
                    n.ChainId,
                    n.RpcUrl,
                    Enabled = n.IsEnabled ? "Yes" : "No",
                    LINK = linkBal,
                    ETH = ethBal,
                    Faucet = isTestnet && faucetUrls.TryGetValue(n.ChainId, out var url) ? url : ""
                });
            }
            dgvNetworks.DataSource = rows;

            // Style Faucet column as clickable link
            if (dgvNetworks.Columns.Contains("Faucet"))
            {
                dgvNetworks.Columns["Faucet"].DefaultCellStyle.ForeColor = System.Drawing.Color.Blue;
                dgvNetworks.Columns["Faucet"].DefaultCellStyle.Font = new Font(dgvNetworks.Font, FontStyle.Underline);
            }

            // Populate price feed network combo
            cmbPriceFeedNetwork.Items.Clear();
            foreach (var net in networks)
            {
                cmbPriceFeedNetwork.Items.Add($"{net.Name} ({net.ChainId})");
            }
            if (cmbPriceFeedNetwork.Items.Count > 0)
            {
                cmbPriceFeedNetwork.SelectedIndex = 0;
            }

            // Populate settings Default Network combo
            cmbDefaultNet.Items.Clear();
            foreach (var net in networks)
                cmbDefaultNet.Items.Add(net.Name);
            var defaultIdx = cmbDefaultNet.Items.IndexOf(_settings.DefaultNetwork);
            cmbDefaultNet.SelectedIndex = defaultIdx >= 0 ? defaultIdx : (cmbDefaultNet.Items.Count > 0 ? 0 : -1);

            // Populate settings Active Wallet combo
            var walletRepo = _services.GetRequiredService<WalletRepository>();
            var wallets = await walletRepo.GetAllAsync();
            cmbActiveWalletSetting.Items.Clear();
            cmbActiveWalletSetting.Items.Add("(none)");
            foreach (var w in wallets)
                cmbActiveWalletSetting.Items.Add(new WalletItem(w.Id, $"{w.Name} ({w.Address[..8]}...)"));
            var activeWallet = wallets.FirstOrDefault(w => w.IsActive);
            if (activeWallet is not null)
            {
                for (int i = 1; i < cmbActiveWalletSetting.Items.Count; i++)
                {
                    if (cmbActiveWalletSetting.Items[i] is WalletItem wi && wi.Id == activeWallet.Id)
                    {
                        cmbActiveWalletSetting.SelectedIndex = i;
                        break;
                    }
                }
            }
            else
            {
                cmbActiveWalletSetting.SelectedIndex = 0;
            }

            SetStatus($"Loaded {networks.Count} networks.");
        }
        catch (Exception ex)
        {
            SetStatus($"Error loading networks: {ex.Message}");
        }
    }

    private async void BtnRefreshNetworks_Click(object? sender, EventArgs e)
    {
        await LoadNetworksAsync();
    }

    private void DgvNetworks_CellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0) return;
        if (dgvNetworks.Columns[e.ColumnIndex].Name != "Faucet") return;
        var url = dgvNetworks.Rows[e.RowIndex].Cells[e.ColumnIndex].Value?.ToString();
        if (!string.IsNullOrWhiteSpace(url))
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[ChainlinkToolkit] Faucet URL launch failed: {ex.Message}"); }
        }
    }

    private async void BtnAddNetwork_Click(object? sender, EventArgs e)
    {
        using var form = new Form { Text = "Add Network", Size = new Size(460, 280), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
        var lblName = new Label { Text = "Name:", Location = new Point(15, 20), Size = new Size(100, 20) };
        var txtName = new TextBox { Location = new Point(120, 17), Size = new Size(300, 23) };
        var lblChain = new Label { Text = "Chain ID:", Location = new Point(15, 55), Size = new Size(100, 20) };
        var txtChain = new TextBox { Location = new Point(120, 52), Size = new Size(150, 23) };
        var lblRpc = new Label { Text = "RPC URL:", Location = new Point(15, 90), Size = new Size(100, 20) };
        var txtRpc = new TextBox { Location = new Point(120, 87), Size = new Size(300, 23) };
        var lblExplorer = new Label { Text = "Explorer URL:", Location = new Point(15, 125), Size = new Size(100, 20) };
        var txtExplorer = new TextBox { Location = new Point(120, 122), Size = new Size(300, 23) };
        var chkTestnet = new CheckBox { Text = "Testnet", Location = new Point(120, 155), Size = new Size(100, 24) };
        var btnOk = new Button { Text = "Add", DialogResult = DialogResult.OK, Location = new Point(120, 190), Size = new Size(80, 30) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(210, 190), Size = new Size(80, 30) };
        form.Controls.AddRange(new Control[] { lblName, txtName, lblChain, txtChain, lblRpc, txtRpc, lblExplorer, txtExplorer, chkTestnet, btnOk, btnCancel });
        form.AcceptButton = btnOk;
        form.CancelButton = btnCancel;

        if (form.ShowDialog(this) != DialogResult.OK) return;
        if (!int.TryParse(txtChain.Text.Trim(), out int chainId) || string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtRpc.Text))
        {
            MessageBox.Show("Name, Chain ID, and RPC URL are required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var config = new ChainlinkToolkit.Core.Configuration.NetworkConfig
            {
                Name = txtName.Text.Trim(),
                ChainId = chainId,
                RpcUrl = txtRpc.Text.Trim(),
                ExplorerUrl = txtExplorer.Text.Trim(),
                IsTestnet = chkTestnet.Checked
            };
            var repo = _services.GetRequiredService<NetworkRepository>();
            await repo.UpsertAsync(config.Name, config.ChainId, config.RpcUrl, System.Text.Json.JsonSerializer.Serialize(config), true);
            await LoadNetworksAsync();
            SetStatus($"Network '{config.Name}' added.");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error adding network: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ════════════════════════════════════════════════════════════════════
    //  WALLETS
    // ════════════════════════════════════════════════════════════════════

    private async Task LoadWalletsAsync()
    {
        try
        {
            SetStatus("Loading wallets...");
            var repo = _services.GetRequiredService<WalletRepository>();
            var wallets = await repo.GetAllAsync();

            dgvWallets.DataSource = wallets.Select(w => new
            {
                w.Id,
                w.Name,
                w.Address,
                Active = w.IsActive ? "Yes" : "No",
                Created = w.CreatedAt.ToString("yyyy-MM-dd HH:mm")
            }).ToList();

            SetStatus($"Loaded {wallets.Count} wallets.");
        }
        catch (Exception ex)
        {
            SetStatus($"Error loading wallets: {ex.Message}");
        }
    }

    private async void BtnRefreshWallets_Click(object? sender, EventArgs e)
    {
        await LoadWalletsAsync();
    }

    // ════════════════════════════════════════════════════════════════════
    //  PRICE FEEDS
    // ════════════════════════════════════════════════════════════════════

    private async Task LoadPriceFeedsAsync()
    {
        try
        {
            SetStatus("Loading price feed data...");

            var networkRepo = _services.GetRequiredService<NetworkRepository>();
            var networks = await networkRepo.GetAllAsync();

            var feedRows = new List<object>();
            foreach (var net in networks)
            {
                if (net.ConfigJson is null) continue;
                try
                {
                    var config = JsonSerializer.Deserialize<NetworkConfig>(net.ConfigJson);
                    if (config?.PriceFeeds is null) continue;
                    foreach (var (pair, address) in config.PriceFeeds)
                    {
                        feedRows.Add(new
                        {
                            Network = net.Name,
                            net.ChainId,
                            Pair = pair,
                            FeedAddress = address
                        });
                    }
                }
                catch
                {
                    // Skip networks with invalid config JSON
                }
            }

            dgvPriceFeeds.DataSource = feedRows;
            SetStatus($"Loaded {feedRows.Count} configured price feeds.");
        }
        catch (Exception ex)
        {
            SetStatus($"Error loading price feeds: {ex.Message}");
        }
    }

    private async void BtnRefreshPriceFeeds_Click(object? sender, EventArgs e)
    {
        await LoadPriceFeedsAsync();
    }

    // ════════════════════════════════════════════════════════════════════
    //  VRF
    // ════════════════════════════════════════════════════════════════════

    private async Task LoadVrfAsync()
    {
        try
        {
            SetStatus("Discovering VRF subscriptions from blockchain...");

            var networkRepo = _services.GetRequiredService<NetworkRepository>();
            var vrfRepo = _services.GetRequiredService<VrfSubscriptionRepository>();
            var walletRepo = _services.GetRequiredService<WalletRepository>();
            var vrfService = _services.GetRequiredService<IVrfService>();
            var networks = await networkRepo.GetAllAsync();
            var enabledNetworks = networks.Where(n => n.IsEnabled).ToList();

            // Get all wallet addresses to discover subscriptions for
            var wallets = await walletRepo.GetAllAsync();
            var walletAddresses = wallets.Select(w => w.Address).ToList();

            // Cache on-chain data from discovery (NativeBalance + Consumers)
            var onChainCache = new Dictionary<string, VrfSubscriptionInfo>();

            // Discover subscriptions from blockchain — scan all chains in parallel
            SetStatus("Discovering VRF subs across all chains (parallel)...");
            var vrfDiscoveryTasks = enabledNetworks.Select(async net =>
            {
                try
                {
                    var discovered = await vrfService.DiscoverSubscriptionsForOwnersAsync(walletAddresses, net.ChainId);
                    return (net, discovered, (Exception?)null);
                }
                catch (Exception ex)
                {
                    return (net, new List<VrfSubscriptionInfo>(), (Exception?)ex);
                }
            }).ToList();
            var vrfDiscoveryResults = await Task.WhenAll(vrfDiscoveryTasks);

            foreach (var (net, discovered, error) in vrfDiscoveryResults)
            {
                if (error is not null)
                {
                    SetStatus($"VRF discovery skipped for {net.Name}: {error.Message}");
                    continue;
                }
                foreach (var sub in discovered)
                {
                    onChainCache[$"{sub.SubscriptionId}_{net.ChainId}"] = sub;
                    await vrfRepo.UpsertAsync(
                        sub.SubscriptionId,
                        sub.Owner,
                        sub.LinkBalance,
                        net.ChainId);
                }
            }

            // Now load all from DB and enrich with on-chain data
            _vrfOnChainData.Clear();
            var allSubs = new List<object>();
            foreach (var net in networks)
            {
                var subs = await vrfRepo.GetAllAsync(net.ChainId);
                foreach (var s in subs)
                {
                    var key = $"{s.SubscriptionId}_{net.ChainId}";
                    decimal nativeBalance = 0;
                    List<string> consumers = new();

                    if (onChainCache.TryGetValue(key, out var cached))
                    {
                        nativeBalance = cached.NativeBalance;
                        consumers = cached.Consumers;
                    }
                    else
                    {
                        // Sub in DB but not discovered this round — try on-chain fetch
                        try
                        {
                            SetStatus($"Querying subscription {s.SubscriptionId} on {net.Name}...");
                            var info = await vrfService.GetSubscriptionAsync(s.SubscriptionId, net.ChainId);
                            nativeBalance = info.NativeBalance;
                            consumers = info.Consumers;
                        }
                        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[ChainlinkToolkit] VRF subscription query failed: {ex.Message}"); }
                    }

                    _vrfOnChainData[key] = (nativeBalance, consumers, null);

                    allSubs.Add(new
                    {
                        s.Id,
                        s.SubscriptionId,
                        Version = "2.5",
                        s.Owner,
                        LinkBalance = s.LinkBalance.ToString("N4"),
                        NativeBalance = nativeBalance.ToString("N6"),
                        Consumers = consumers.Count,
                        Network = net.Name,
                        s.ChainId,
                        s.Email,
                        s.ProjectName,
                        LastChecked = s.LastChecked.ToString("yyyy-MM-dd HH:mm")
                    });
                }
            }

            _allVrfRows = allSubs;
            PopulateVrfFilter();
            ApplyVrfFilter();
            SetStatus($"Loaded {allSubs.Count} VRF subscriptions across all chains.");

            // Update consumers grid for current selection
            await UpdateVrfConsumersGridAsync();

            await LoadVrfRequestHistoryAsync();
        }
        catch (Exception ex)
        {
            SetStatus($"Error loading VRF data: {ex.Message}");
        }
    }

    private async Task LoadVrfRequestHistoryAsync()
    {
        try
        {
            var repo = _services.GetRequiredService<VrfRequestRepository>();
            var requests = await repo.GetRecentAsync(50);
            dgvVrfRequestHistory.DataSource = requests.Select(r => new
            {
                r.RequestId,
                r.SubscriptionId,
                r.ChainId,
                r.Status,
                Words = r.NumWords,
                Requested = r.RequestedAt.ToString("yyyy-MM-dd HH:mm"),
                Fulfilled = r.FulfilledAt?.ToString("yyyy-MM-dd HH:mm") ?? "\u2014",
                Error = r.ErrorMessage ?? ""
            }).ToList();
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[ChainlinkToolkit] VRF request history load failed: {ex.Message}"); }
    }

    private async void BtnRefreshVrf_Click(object? sender, EventArgs e)
    {
        await LoadVrfAsync();
    }

    private void PopulateVrfFilter()
    {
        var previous = cmbVrfFilter.SelectedItem?.ToString();
        cmbVrfFilter.Items.Clear();
        cmbVrfFilter.Items.Add("All");
        cmbVrfFilter.Items.Add("All Mainnet");
        cmbVrfFilter.Items.Add("All Testnet");

        var networks = _allVrfRows
            .Select(r => r.GetType().GetProperty("Network")!.GetValue(r)!.ToString()!)
            .Distinct()
            .OrderBy(n => n);
        foreach (var net in networks)
            cmbVrfFilter.Items.Add(net);

        // Restore previous selection or default to "All"
        var idx = previous != null ? cmbVrfFilter.Items.IndexOf(previous) : -1;
        cmbVrfFilter.SelectedIndex = idx >= 0 ? idx : 0;
    }

    private void ApplyVrfFilter()
    {
        var filter = cmbVrfFilter.SelectedItem?.ToString() ?? "All";
        List<object> filtered;

        if (filter == "All")
        {
            filtered = _allVrfRows.ToList();
        }
        else if (filter == "All Mainnet" || filter == "All Testnet")
        {
            bool wantTestnet = filter == "All Testnet";
            var testnetChainIds = GetTestnetChainIds();
            filtered = _allVrfRows.Where(r =>
            {
                var chainId = (int)r.GetType().GetProperty("ChainId")!.GetValue(r)!;
                return testnetChainIds.Contains(chainId) == wantTestnet;
            }).ToList();
        }
        else
        {
            filtered = _allVrfRows.Where(r =>
                r.GetType().GetProperty("Network")!.GetValue(r)!.ToString() == filter
            ).ToList();
        }

        dgvVrf.DataSource = filtered;
    }

    private void CmbVrfFilter_SelectedIndexChanged(object? sender, EventArgs e)
    {
        ApplyVrfFilter();
    }

    private void DgvVrf_ColumnHeaderMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        SortFilteredGrid(dgvVrf, e.ColumnIndex, _allVrfRows, ApplyVrfFilter);
    }

    private void DgvVrfConsumers_ColumnHeaderMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        SortGrid(dgvVrfConsumers, e.ColumnIndex);
    }

    private async void DgvVrf_SelectionChanged(object? sender, EventArgs e)
    {
        await UpdateVrfConsumersGridAsync();
    }

    private async Task UpdateVrfConsumersGridAsync()
    {
        if (dgvVrf.SelectedRows.Count == 0 || dgvVrf.SelectedRows[0].Cells.Count == 0)
        {
            dgvVrfConsumers.DataSource = null;
            lblVrfConsumers.Text = "Consumers:";
            return;
        }

        var row = dgvVrf.SelectedRows[0];
        var subscriptionId = row.Cells["SubscriptionId"].Value?.ToString();
        var chainId = row.Cells["ChainId"].Value;
        if (subscriptionId == null || chainId == null)
        {
            dgvVrfConsumers.DataSource = null;
            return;
        }

        var key = $"{subscriptionId}_{chainId}";
        if (!_vrfOnChainData.TryGetValue(key, out var data) || data.Consumers.Count == 0)
        {
            lblVrfConsumers.Text = "Consumers (0):";
            dgvVrfConsumers.DataSource = null;
            return;
        }

        lblVrfConsumers.Text = $"Consumers ({data.Consumers.Count}): loading details...";

        // Lazy-load consumer details on first selection
        if (data.ConsumerDetails == null)
        {
            try
            {
                var vrfService = _services.GetRequiredService<IVrfService>();
                var details = await vrfService.GetConsumerDetailsAsync(subscriptionId, data.Consumers, (int)chainId);
                _vrfOnChainData[key] = (data.NativeBalance, data.Consumers, details);
                data = _vrfOnChainData[key];
            }
            catch (Exception ex)
            {
                SetStatus($"Error loading consumer details: {ex.Message}");
                // Fall back to basic display
                _vrfOnChainData[key] = (data.NativeBalance, data.Consumers,
                    data.Consumers.Select(c => new VrfConsumerDetail(c, null, 0, 0, 0, 0, null)).ToList());
                data = _vrfOnChainData[key];
            }
        }

        lblVrfConsumers.Text = $"Consumers ({data.Consumers.Count}):";
        dgvVrfConsumers.DataSource = data.ConsumerDetails!
            .Select((d, i) => new
            {
                Index = i + 1,
                Address = d.ConsumerAddress,
                DateAdded = d.DateAdded?.ToString("yyyy-MM-dd HH:mm") ?? "—",
                Requests = d.TotalRequests,
                Fulfillments = d.TotalFulfillments,
                SpentLINK = d.TotalSpentLink.ToString("N6"),
                SpentNative = d.TotalSpentNative.ToString("N6"),
                LastFulfillment = d.LastFulfillment?.ToString("yyyy-MM-dd HH:mm") ?? "—"
            })
            .ToList();
    }

    private async void BtnDeleteVrfSub_Click(object? sender, EventArgs e)
    {
        if (dgvVrf.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a VRF subscription first.", "Cancel Subscription", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var row = dgvVrf.SelectedRows[0];
        var subscriptionId = row.Cells["SubscriptionId"].Value?.ToString()
            ?? throw new InvalidOperationException("No subscription ID found.");
        var chainId = (int)row.Cells["ChainId"].Value;
        var consumerCount = row.Cells["Consumers"].Value is int cc ? cc : 0;

        var key = $"{subscriptionId}_{chainId}";
        _vrfOnChainData.TryGetValue(key, out var cachedData);
        var consumers = cachedData.Consumers ?? new List<string>();

        var msg = $"Are you sure you want to cancel VRF subscription?\n\nSubscription ID: {subscriptionId}";
        if (consumers.Count > 0)
            msg += $"\n\nThis will first remove {consumers.Count} consumer(s), then withdraw all funds back to your wallet, and finally cancel the subscription.";
        else
            msg += "\n\nThis will withdraw all remaining funds and cancel the subscription.";
        msg += "\n\nThis action cannot be undone.";

        var confirm = MessageBox.Show(msg, "Cancel VRF Subscription", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes)
            return;

        try
        {
            btnDeleteVrfSub.Enabled = false;

            var walletService = _services.GetRequiredService<IWalletService>();
            var activeWallet = await walletService.GetActiveWalletAsync();
            if (activeWallet == null)
            {
                MessageBox.Show("No active wallet set.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var vrfService = _services.GetRequiredService<IVrfService>();

            // Step 1: Remove all consumers one by one
            for (int i = 0; i < consumers.Count; i++)
            {
                SetStatus($"Removing consumer {i + 1}/{consumers.Count}: {consumers[i][..10]}...");
                var removeResult = await vrfService.RemoveConsumerAsync(subscriptionId, consumers[i], chainId);
                if (!removeResult.Success)
                {
                    MessageBox.Show($"Failed to remove consumer {consumers[i]}. Aborting cancellation.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            // Step 2: Cancel subscription (withdraws all funds back to wallet)
            SetStatus($"Canceling VRF subscription {subscriptionId} and withdrawing funds...");
            var result = await vrfService.CancelSubscriptionAsync(subscriptionId, activeWallet.Address, chainId);

            if (result.Success)
            {
                // Step 3: Remove from DB
                var vrfRepo = _services.GetRequiredService<VrfSubscriptionRepository>();
                var dbRecord = await vrfRepo.GetBySubscriptionIdAsync(subscriptionId, chainId);
                if (dbRecord != null)
                    await vrfRepo.DeleteAsync(dbRecord.Id);

                await LoadVrfAsync();
                SetStatus($"Subscription {subscriptionId} canceled. Tx: {result.TransactionHash[..10]}...");
                MessageBox.Show(
                    $"Subscription canceled!\n\n{(consumers.Count > 0 ? $"Consumers removed: {consumers.Count}\n" : "")}Funds refunded to: {activeWallet.Address}\nTx Hash: {result.TransactionHash}",
                    "Subscription Canceled",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("Cancel transaction failed on-chain.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error canceling subscription:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Error");
        }
        finally
        {
            btnDeleteVrfSub.Enabled = true;
        }
    }

    private async void BtnDeleteVrfConsumer_Click(object? sender, EventArgs e)
    {
        if (dgvVrf.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a VRF subscription first.", "Remove Consumer", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (dgvVrfConsumers.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a consumer to remove.", "Remove Consumer", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var subRow = dgvVrf.SelectedRows[0];
        var subscriptionId = subRow.Cells["SubscriptionId"].Value?.ToString()
            ?? throw new InvalidOperationException("No subscription ID found.");
        var chainId = (int)subRow.Cells["ChainId"].Value;

        var consumerRow = dgvVrfConsumers.SelectedRows[0];
        var consumerAddress = consumerRow.Cells["Address"].Value?.ToString()
            ?? throw new InvalidOperationException("No consumer address found.");

        var confirm = MessageBox.Show(
            $"Are you sure you want to remove this consumer?\n\nConsumer: {consumerAddress}\nSubscription: {subscriptionId}\n\nThis action cannot be undone.",
            "Remove Consumer",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes)
            return;

        try
        {
            SetStatus($"Removing consumer {consumerAddress[..10]}... from subscription {subscriptionId}...");
            btnDeleteVrfConsumer.Enabled = false;

            var vrfService = _services.GetRequiredService<IVrfService>();
            var result = await vrfService.RemoveConsumerAsync(subscriptionId, consumerAddress, chainId);

            if (result.Success)
            {
                // Clear cached consumer details so they reload
                var key = $"{subscriptionId}_{chainId}";
                if (_vrfOnChainData.TryGetValue(key, out var cached))
                {
                    var updatedConsumers = cached.Consumers.Where(c => !c.Equals(consumerAddress, StringComparison.OrdinalIgnoreCase)).ToList();
                    _vrfOnChainData[key] = (cached.NativeBalance, updatedConsumers, null);
                }

                await LoadVrfAsync();
                SetStatus($"Consumer removed. Tx: {result.TransactionHash[..10]}...");
                MessageBox.Show(
                    $"Consumer removed!\n\nTx Hash: {result.TransactionHash}",
                    "Consumer Removed",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("Transaction failed on-chain.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error removing consumer:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Error");
        }
        finally
        {
            btnDeleteVrfConsumer.Enabled = true;
        }
    }

    private async void BtnCreateVrfSub_Click(object? sender, EventArgs e)
    {
        // Fetch wallet balances per chain for display
        var walletService = _services.GetRequiredService<IWalletService>();
        var activeWallet = await walletService.GetActiveWalletAsync();
        if (activeWallet == null)
        {
            MessageBox.Show("No active wallet set.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var enabledNetworks = _cachedNetworks.Where(n => n.IsEnabled).ToList();

        using var dlg = new Form
        {
            Text = "Create VRF Subscriptions",
            Size = new Size(560, 420),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };

        var lblProject = new Label { Text = "Project Name:", Location = new Point(15, 15), AutoSize = true };
        var txtProject = new TextBox { Location = new Point(110, 12), Size = new Size(200, 25) };

        var lblEmail = new Label { Text = "Email:", Location = new Point(320, 15), AutoSize = true };
        var txtEmail = new TextBox { Location = new Point(360, 12), Size = new Size(175, 25) };

        var lblChains = new Label { Text = "Select chains (subscription name = Project | Network):", Location = new Point(15, 48), AutoSize = true };

        var clbChains = new CheckedListBox
        {
            Location = new Point(15, 68),
            Size = new Size(520, 250),
            CheckOnClick = true
        };

        // Populate chain list with balances (from cache)
        foreach (var net in enabledNetworks)
        {
            decimal eth = 0, link = 0;
            var cacheKey = (activeWallet.Address.ToLowerInvariant(), net.ChainId);
            if (_walletBalanceCache.TryGetValue(cacheKey, out var cachedBal))
            {
                eth = cachedBal.Balance.EthBalance;
                link = cachedBal.Balance.LinkBalance;
            }
            clbChains.Items.Add($"{net.Name} ({net.ChainId})  |  ETH: {eth:N6}  |  LINK: {link:N4}");
        }

        var btnOk = new Button { Text = "Create", DialogResult = DialogResult.OK, Location = new Point(360, 335), Size = new Size(80, 30) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(450, 335), Size = new Size(80, 30) };
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancel;
        dlg.Controls.AddRange(new Control[] { lblProject, txtProject, lblEmail, txtEmail, lblChains, clbChains, btnOk, btnCancel });

        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        var selectedIndices = clbChains.CheckedIndices.Cast<int>().ToList();
        if (selectedIndices.Count == 0)
        {
            MessageBox.Show("Select at least one chain.", "No Chains Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var projectName = string.IsNullOrWhiteSpace(txtProject.Text) ? null : txtProject.Text.Trim();
        var email = string.IsNullOrWhiteSpace(txtEmail.Text) ? null : txtEmail.Text.Trim();

        try
        {
            btnCreateVrfSub.Enabled = false;
            var vrfService = _services.GetRequiredService<IVrfService>();
            var vrfRepo = _services.GetRequiredService<VrfSubscriptionRepository>();

            var created = new List<(string subId, int chainId, string networkName)>();
            var errors = new List<string>();

            foreach (var idx in selectedIndices)
            {
                var net = enabledNetworks[idx];
                var subName = projectName != null ? $"{projectName} | {net.Name}" : net.Name;
                try
                {
                    SetStatus($"Creating VRF subscription on {net.Name}...");
                    var subId = await vrfService.CreateSubscriptionAsync(net.ChainId);
                    await vrfRepo.UpsertAsync(subId, activeWallet.Address, 0, net.ChainId, email, subName);
                    created.Add((subId, net.ChainId, net.Name));
                }
                catch (Exception ex)
                {
                    errors.Add($"{net.Name}: {ex.Message}");
                }
            }

            // If any failed, rollback all that succeeded
            if (errors.Count > 0 && created.Count > 0)
            {
                SetStatus("Rolling back created subscriptions due to errors...");
                foreach (var (subId, chainId, networkName) in created)
                {
                    try
                    {
                        await vrfService.CancelSubscriptionAsync(subId, activeWallet.Address, chainId);
                        var dbRecord = await vrfRepo.GetBySubscriptionIdAsync(subId, chainId);
                        if (dbRecord != null)
                            await vrfRepo.DeleteAsync(dbRecord.Id);
                    }
                    catch (Exception rollbackEx)
                    {
                        errors.Add($"Rollback {networkName}: {rollbackEx.Message}");
                    }
                }

                await LoadVrfAsync();
                MessageBox.Show(
                    $"Failed to create subscriptions on all chains. Rolled back {created.Count} that succeeded.\n\nErrors:\n{string.Join("\n", errors)}",
                    "Creation Failed",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                SetStatus("Subscription creation rolled back.");
            }
            else if (errors.Count > 0)
            {
                await LoadVrfAsync();
                MessageBox.Show(
                    $"Failed to create subscriptions:\n\n{string.Join("\n", errors)}",
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                SetStatus("Error");
            }
            else
            {
                await LoadVrfAsync();
                var summary = string.Join("\n", created.Select(c => $"  {c.networkName}: #{c.subId}"));
                SetStatus($"Created {created.Count} VRF subscription(s).");
                MessageBox.Show(
                    $"Created {created.Count} VRF subscription(s)!\n\n{summary}",
                    "VRF Subscriptions Created",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error creating VRF subscriptions:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Error");
        }
        finally
        {
            btnCreateVrfSub.Enabled = true;
        }
    }

    private async void BtnFundVrfSub_Click(object? sender, EventArgs e)
    {
        if (dgvVrf.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a VRF subscription first.", "Fund Subscription", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var row = dgvVrf.SelectedRows[0];
        var subscriptionId = row.Cells["SubscriptionId"].Value?.ToString()
            ?? throw new InvalidOperationException("No subscription ID found.");
        var chainId = (int)row.Cells["ChainId"].Value;

        // Get wallet balances from cache
        decimal availableEth = 0, availableLink = 0;
        try
        {
            var walletService = _services.GetRequiredService<IWalletService>();
            var wallet = await walletService.GetActiveWalletAsync();
            if (wallet != null)
            {
                var bal = await GetCachedBalanceAsync(wallet.Address, chainId);
                availableEth = bal.EthBalance;
                availableLink = bal.LinkBalance;
            }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[ChainlinkToolkit] VRF funding balance query failed: {ex.Message}"); }

        using var dlg = new Form
        {
            Text = $"Fund VRF Subscription #{subscriptionId}",
            Size = new Size(380, 235),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };

        var lblBalance = new Label
        {
            Text = $"Available:  {availableEth:N6} ETH  |  {availableLink:N4} LINK",
            Location = new Point(15, 15),
            AutoSize = true,
            Font = new Font(Font.FontFamily, 8.5f),
            ForeColor = SystemColors.GrayText
        };

        var lblToken = new Label { Text = "Token:", Location = new Point(15, 45), AutoSize = true };
        var rbLink = new RadioButton { Text = "LINK", Location = new Point(120, 43), AutoSize = true, Checked = true };
        var rbNative = new RadioButton { Text = "Native (ETH)", Location = new Point(200, 43), AutoSize = true };

        var lblAmount = new Label { Text = "Amount:", Location = new Point(15, 80), AutoSize = true };
        var txtAmount = new TextBox { Location = new Point(120, 77), Size = new Size(230, 25), PlaceholderText = "e.g. 5.0" };

        var btnOk = new Button { Text = "Fund", DialogResult = DialogResult.OK, Location = new Point(190, 125), Size = new Size(75, 30) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(275, 125), Size = new Size(75, 30) };
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancel;
        dlg.Controls.AddRange(new Control[] { lblBalance, lblToken, rbLink, rbNative, lblAmount, txtAmount, btnOk, btnCancel });

        if (dlg.ShowDialog(this) != DialogResult.OK
            || !decimal.TryParse(txtAmount.Text.Trim(), out var amount)
            || amount <= 0)
        {
            if (dlg.DialogResult == DialogResult.OK)
                MessageBox.Show("Enter a valid positive amount.", "Invalid Amount", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var isNative = rbNative.Checked;
        var tokenLabel = isNative ? "native" : "LINK";

        try
        {
            SetStatus($"Funding VRF subscription #{subscriptionId} with {amount} {tokenLabel}...");
            btnFundVrfSub.Enabled = false;
            var vrfService = _services.GetRequiredService<IVrfService>();

            TransactionResult result;
            if (isNative)
                result = await vrfService.FundSubscriptionWithNativeAsync(subscriptionId, amount, chainId);
            else
                result = await vrfService.FundSubscriptionAsync(subscriptionId, amount, chainId);

            // Invalidate cached balance so next fund dialog shows fresh data
            if (result.Success)
            {
                var activeW = await _services.GetRequiredService<WalletRepository>().GetActiveAsync();
                if (activeW != null)
                    InvalidateCachedBalance(activeW.Address, chainId);
            }

            await LoadVrfAsync();
            var statusMsg = result.Success ? "Success" : "Failed";
            SetStatus($"Fund {statusMsg} — Tx: {result.TransactionHash[..10]}...");
            MessageBox.Show(
                $"Fund {statusMsg}!\n\nToken: {tokenLabel}\nAmount: {amount}\nTx Hash: {result.TransactionHash}\nGas Used: {result.GasUsed}",
                "Fund VRF Subscription",
                MessageBoxButtons.OK,
                result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error funding subscription:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Error");
        }
        finally
        {
            btnFundVrfSub.Enabled = true;
        }
    }

    private async void BtnWithdrawVrfSub_Click(object? sender, EventArgs e)
    {
        if (dgvVrf.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a VRF subscription first.", "Withdraw", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var row = dgvVrf.SelectedRows[0];
        var subscriptionId = row.Cells["SubscriptionId"].Value?.ToString()
            ?? throw new InvalidOperationException("No subscription ID found.");
        var chainId = (int)row.Cells["ChainId"].Value;
        var linkBal = row.Cells["LinkBalance"].Value?.ToString() ?? "0";
        var nativeBal = row.Cells["NativeBalance"].Value?.ToString() ?? "0";

        var confirm = MessageBox.Show(
            $"Withdraw all funds from VRF subscription?\n\nSubscription: {subscriptionId}\nLINK Balance: {linkBal}\nNative Balance: {nativeBal}\n\nNote: VRF V2.5 does not support partial withdrawal. This will cancel the subscription on-chain and refund all remaining balances to your active wallet.",
            "Withdraw VRF Subscription",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes)
            return;

        try
        {
            SetStatus($"Withdrawing funds from VRF subscription {subscriptionId}...");
            btnWithdrawVrfSub.Enabled = false;

            var walletService = _services.GetRequiredService<IWalletService>();
            var activeWallet = await walletService.GetActiveWalletAsync();
            if (activeWallet == null)
            {
                MessageBox.Show("No active wallet set.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var vrfService = _services.GetRequiredService<IVrfService>();
            var result = await vrfService.CancelSubscriptionAsync(subscriptionId, activeWallet.Address, chainId);

            if (result.Success)
            {
                var vrfRepo = _services.GetRequiredService<VrfSubscriptionRepository>();
                var dbRecord = await vrfRepo.GetBySubscriptionIdAsync(subscriptionId, chainId);
                if (dbRecord != null)
                    await vrfRepo.DeleteAsync(dbRecord.Id);

                await LoadVrfAsync();
                SetStatus($"Withdrawn from {subscriptionId}. Tx: {result.TransactionHash[..10]}...");
                MessageBox.Show(
                    $"Funds withdrawn!\n\nLINK refunded: {linkBal}\nNative refunded: {nativeBal}\nTx Hash: {result.TransactionHash}",
                    "Withdrawal Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("Transaction failed on-chain.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error withdrawing:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Error");
        }
        finally
        {
            btnWithdrawVrfSub.Enabled = true;
        }
    }

    private async void BtnAddVrfConsumer_Click(object? sender, EventArgs e)
    {
        if (dgvVrf.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a VRF subscription first.", "Add Consumer", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var subRow = dgvVrf.SelectedRows[0];
        var subscriptionId = subRow.Cells["SubscriptionId"].Value?.ToString()
            ?? throw new InvalidOperationException("No subscription ID found.");
        var chainId = (int)subRow.Cells["ChainId"].Value;
        var networkName = subRow.Cells["Network"].Value?.ToString() ?? "";

        using var dlg = new Form
        {
            Text = $"Add Consumer to Subscription #{subscriptionId}",
            Size = new Size(420, 160),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };

        var lblAddr = new Label { Text = "Consumer Address:", Location = new Point(15, 20), AutoSize = true };
        var txtAddr = new TextBox { Location = new Point(135, 17), Size = new Size(255, 25), PlaceholderText = "0x..." };
        var btnOk = new Button { Text = "Add", DialogResult = DialogResult.OK, Location = new Point(230, 65), Size = new Size(75, 30) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(315, 65), Size = new Size(75, 30) };
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancel;
        dlg.Controls.AddRange(new Control[] { lblAddr, txtAddr, btnOk, btnCancel });

        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        var consumerAddress = txtAddr.Text.Trim();
        if (string.IsNullOrEmpty(consumerAddress) || !consumerAddress.StartsWith("0x") || consumerAddress.Length != 42)
        {
            MessageBox.Show("Enter a valid Ethereum address (0x... 42 characters).", "Invalid Address", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            SetStatus($"Adding consumer {consumerAddress[..10]}... to subscription {subscriptionId}...");
            btnAddVrfConsumer.Enabled = false;

            var vrfService = _services.GetRequiredService<IVrfService>();
            var result = await vrfService.AddConsumerAsync(subscriptionId, consumerAddress, chainId);

            if (result.Success)
            {
                // Clear cached consumer details so they reload
                var key = $"{subscriptionId}_{chainId}";
                if (_vrfOnChainData.TryGetValue(key, out var cached))
                {
                    var updatedConsumers = new List<string>(cached.Consumers) { consumerAddress };
                    _vrfOnChainData[key] = (cached.NativeBalance, updatedConsumers, null);
                }

                await LoadVrfAsync();
                SetStatus($"Consumer added. Tx: {result.TransactionHash[..10]}...");
                MessageBox.Show(
                    $"Consumer added!\n\nAddress: {consumerAddress}\nTx Hash: {result.TransactionHash}",
                    "Consumer Added",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("Transaction failed on-chain.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error adding consumer:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Error");
        }
        finally
        {
            btnAddVrfConsumer.Enabled = true;
        }
    }

    // ════════════════════════════════════════════════════════════════════
    //  FUNCTIONS (Subscriptions)
    // ════════════════════════════════════════════════════════════════════

    private async Task LoadFuncSubsAsync()
    {
        try
        {
            SetStatus("Discovering Functions subscriptions from blockchain...");

            var networkRepo = _services.GetRequiredService<NetworkRepository>();
            var subRepo = _services.GetRequiredService<SubscriptionRepository>();
            var walletRepo = _services.GetRequiredService<WalletRepository>();
            var funcService = _services.GetRequiredService<IFunctionsService>();
            var networks = await networkRepo.GetAllAsync();
            var enabledNetworks = networks.Where(n => n.IsEnabled).ToList();

            var wallets = await walletRepo.GetAllAsync();
            var walletAddresses = wallets.Select(w => w.Address).ToList();

            var onChainCache = new Dictionary<string, FunctionsSubscriptionInfo>();

            // Discover subscriptions from blockchain — scan all chains in parallel
            SetStatus("Discovering Functions subs across all chains (parallel)...");
            var funcDiscoveryTasks = enabledNetworks.Select(async net =>
            {
                try
                {
                    var discovered = await funcService.DiscoverSubscriptionsForOwnersAsync(walletAddresses, net.ChainId);
                    return (net, discovered, (Exception?)null);
                }
                catch (Exception ex)
                {
                    return (net, new List<FunctionsSubscriptionInfo>(), (Exception?)ex);
                }
            }).ToList();
            var funcDiscoveryResults = await Task.WhenAll(funcDiscoveryTasks);

            foreach (var (net, discovered, error) in funcDiscoveryResults)
            {
                if (error is not null)
                {
                    SetStatus($"Functions discovery skipped for {net.Name}: {error.Message}");
                    continue;
                }
                foreach (var sub in discovered)
                {
                    onChainCache[$"{sub.SubscriptionId}_{net.ChainId}"] = sub;
                    await subRepo.UpsertAsync(
                        (long)sub.SubscriptionId,
                        sub.Owner,
                        sub.LinkBalance,
                        net.ChainId);
                }
            }

            _funcSubOnChainData.Clear();
            var allSubs = new List<object>();
            foreach (var net in networks)
            {
                var subs = await subRepo.GetAllAsync(net.ChainId);
                foreach (var s in subs)
                {
                    var key = $"{s.SubscriptionId}_{net.ChainId}";
                    List<string> consumers = new();

                    if (onChainCache.TryGetValue(key, out var cached))
                    {
                        consumers = cached.Consumers;
                        _funcSubOnChainData[key] = (consumers, cached);
                    }
                    else
                    {
                        try
                        {
                            SetStatus($"Querying subscription {s.SubscriptionId} on {net.Name}...");
                            var info = await funcService.GetSubscriptionAsync((ulong)s.SubscriptionId, net.ChainId);
                            consumers = info.Consumers;
                            _funcSubOnChainData[key] = (consumers, info);
                            await subRepo.UpsertAsync(s.SubscriptionId, s.Owner, info.LinkBalance, net.ChainId);
                        }
                        catch
                        {
                            _funcSubOnChainData[key] = (consumers, null);
                        }
                    }

                    // Use on-chain balance when available, fall back to DB value
                    decimal displayBalance = s.LinkBalance;
                    if (_funcSubOnChainData.TryGetValue(key, out var ocData) && ocData.OnChainInfo is not null)
                        displayBalance = ocData.OnChainInfo.LinkBalance;

                    allSubs.Add(new
                    {
                        s.Id,
                        s.SubscriptionId,
                        s.Owner,
                        LinkBalance = displayBalance.ToString("N4"),
                        Consumers = consumers.Count,
                        Network = net.Name,
                        s.ChainId,
                        s.Email,
                        s.ProjectName,
                        LastChecked = s.LastChecked.ToString("yyyy-MM-dd HH:mm")
                    });
                }
            }

            _allFuncSubRows = allSubs;
            PopulateFuncFilter();
            ApplyFuncFilter();
            SetStatus($"Loaded {allSubs.Count} Functions subscriptions across all chains.");

            await UpdateFuncSubConsumersGridAsync();

            await LoadFuncRequestHistoryAsync();
        }
        catch (Exception ex)
        {
            SetStatus($"Error loading Functions data: {ex.Message}");
        }
    }

    private async Task LoadFuncRequestHistoryAsync()
    {
        try
        {
            var repo = _services.GetRequiredService<FunctionsRequestRepository>();
            var requests = await repo.GetRecentAsync(50);
            dgvFuncRequestHistory.DataSource = requests.Select(r => new
            {
                r.RequestId,
                SubscriptionId = r.SubscriptionId.ToString(),
                r.ChainId,
                r.Status,
                Response = r.Response != null ? r.Response[..Math.Min(50, r.Response.Length)] : "\u2014",
                Requested = r.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                Error = ""
            }).ToList();
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[ChainlinkToolkit] Functions request history load failed: {ex.Message}"); }
    }

    private async void BtnRefreshFuncSubs_Click(object? sender, EventArgs e)
    {
        await LoadFuncSubsAsync();
    }

    private void PopulateFuncFilter()
    {
        var previous = cmbFuncFilter.SelectedItem?.ToString();
        cmbFuncFilter.Items.Clear();
        cmbFuncFilter.Items.Add("All");
        cmbFuncFilter.Items.Add("All Mainnet");
        cmbFuncFilter.Items.Add("All Testnet");

        var networks = _allFuncSubRows
            .Select(r => r.GetType().GetProperty("Network")!.GetValue(r)!.ToString()!)
            .Distinct()
            .OrderBy(n => n);
        foreach (var net in networks)
            cmbFuncFilter.Items.Add(net);

        var idx = previous != null ? cmbFuncFilter.Items.IndexOf(previous) : -1;
        cmbFuncFilter.SelectedIndex = idx >= 0 ? idx : 0;
    }

    private void ApplyFuncFilter()
    {
        var filter = cmbFuncFilter.SelectedItem?.ToString() ?? "All";
        List<object> filtered;

        if (filter == "All")
        {
            filtered = _allFuncSubRows.ToList();
        }
        else if (filter == "All Mainnet" || filter == "All Testnet")
        {
            bool wantTestnet = filter == "All Testnet";
            var testnetChainIds = GetTestnetChainIds();
            filtered = _allFuncSubRows.Where(r =>
            {
                var chainId = (int)r.GetType().GetProperty("ChainId")!.GetValue(r)!;
                return testnetChainIds.Contains(chainId) == wantTestnet;
            }).ToList();
        }
        else
        {
            filtered = _allFuncSubRows.Where(r =>
                r.GetType().GetProperty("Network")!.GetValue(r)!.ToString() == filter
            ).ToList();
        }

        dgvFuncSubs.DataSource = filtered;
    }

    private void CmbFuncFilter_SelectedIndexChanged(object? sender, EventArgs e)
    {
        ApplyFuncFilter();
    }

    private void DgvFuncSubs_ColumnHeaderMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        SortFilteredGrid(dgvFuncSubs, e.ColumnIndex, _allFuncSubRows, ApplyFuncFilter);
    }

    private void DgvFuncSubConsumers_ColumnHeaderMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        SortGrid(dgvFuncSubConsumers, e.ColumnIndex);
    }

    private async void DgvFuncSubs_SelectionChanged(object? sender, EventArgs e)
    {
        await UpdateFuncSubConsumersGridAsync();
    }

    private Task UpdateFuncSubConsumersGridAsync()
    {
        if (dgvFuncSubs.SelectedRows.Count == 0 || dgvFuncSubs.SelectedRows[0].Cells.Count == 0)
        {
            dgvFuncSubConsumers.DataSource = null;
            lblFuncSubConsumers.Text = "Consumers:";
            return Task.CompletedTask;
        }

        var row = dgvFuncSubs.SelectedRows[0];
        var subscriptionId = row.Cells["SubscriptionId"].Value?.ToString();
        var chainId = row.Cells["ChainId"].Value;
        if (subscriptionId == null || chainId == null)
        {
            dgvFuncSubConsumers.DataSource = null;
            return Task.CompletedTask;
        }

        var key = $"{subscriptionId}_{chainId}";
        if (!_funcSubOnChainData.TryGetValue(key, out var data) || data.Consumers.Count == 0)
        {
            lblFuncSubConsumers.Text = "Consumers (0):";
            dgvFuncSubConsumers.DataSource = null;
            return Task.CompletedTask;
        }

        lblFuncSubConsumers.Text = $"Consumers ({data.Consumers.Count}):";
        dgvFuncSubConsumers.DataSource = data.Consumers
            .Select((c, i) => new { Index = i + 1, Address = c })
            .ToList();

        return Task.CompletedTask;
    }

    private async void BtnDeleteFuncSub_Click(object? sender, EventArgs e)
    {
        if (dgvFuncSubs.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a Functions subscription first.", "Cancel Subscription", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var row = dgvFuncSubs.SelectedRows[0];
        var subscriptionId = Convert.ToInt64(row.Cells["SubscriptionId"].Value);
        var chainId = (int)row.Cells["ChainId"].Value;

        var key = $"{subscriptionId}_{chainId}";
        _funcSubOnChainData.TryGetValue(key, out var cachedData);
        var consumers = cachedData.Consumers ?? new List<string>();

        var msg = $"Are you sure you want to cancel Functions subscription?\n\nSubscription ID: {subscriptionId}";
        if (consumers.Count > 0)
            msg += $"\n\nThis will first remove {consumers.Count} consumer(s), then withdraw all LINK back to your wallet, and finally cancel the subscription.";
        else
            msg += "\n\nThis will withdraw all remaining LINK and cancel the subscription.";
        msg += "\n\nThis action cannot be undone.";

        if (MessageBox.Show(msg, "Cancel Functions Subscription", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            btnDeleteFuncSub.Enabled = false;

            var walletService = _services.GetRequiredService<IWalletService>();
            var activeWallet = await walletService.GetActiveWalletAsync();
            if (activeWallet == null)
            {
                MessageBox.Show("No active wallet set.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var funcService = _services.GetRequiredService<IFunctionsService>();

            // Step 1: Remove all consumers
            for (int i = 0; i < consumers.Count; i++)
            {
                SetStatus($"Removing consumer {i + 1}/{consumers.Count}: {consumers[i][..10]}...");
                var removeResult = await funcService.RemoveConsumerAsync((ulong)subscriptionId, consumers[i], chainId);
                if (!removeResult.Success)
                {
                    MessageBox.Show($"Failed to remove consumer {consumers[i]}. Aborting.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            // Step 2: Cancel (withdraws all LINK)
            SetStatus($"Canceling Functions subscription {subscriptionId}...");
            var result = await funcService.CancelSubscriptionAsync((ulong)subscriptionId, activeWallet.Address, chainId);

            if (result.Success)
            {
                var subRepo = _services.GetRequiredService<SubscriptionRepository>();
                var dbRecord = await subRepo.GetBySubscriptionIdAsync(subscriptionId, chainId);
                if (dbRecord != null)
                    await subRepo.DeleteAsync(dbRecord.Id);

                await LoadFuncSubsAsync();
                SetStatus($"Subscription {subscriptionId} canceled. Tx: {result.TransactionHash[..10]}...");
                MessageBox.Show(
                    $"Subscription canceled!\n\n{(consumers.Count > 0 ? $"Consumers removed: {consumers.Count}\n" : "")}Funds refunded to: {activeWallet.Address}\nTx Hash: {result.TransactionHash}",
                    "Subscription Canceled",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("Cancel transaction failed on-chain.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error canceling subscription:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Error");
        }
        finally
        {
            btnDeleteFuncSub.Enabled = true;
        }
    }

    private async void BtnDeleteFuncConsumer_Click(object? sender, EventArgs e)
    {
        if (dgvFuncSubs.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a Functions subscription first.", "Remove Consumer", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (dgvFuncSubConsumers.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a consumer to remove.", "Remove Consumer", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var subRow = dgvFuncSubs.SelectedRows[0];
        var subscriptionId = Convert.ToInt64(subRow.Cells["SubscriptionId"].Value);
        var chainId = (int)subRow.Cells["ChainId"].Value;

        var consumerRow = dgvFuncSubConsumers.SelectedRows[0];
        var consumerAddress = consumerRow.Cells["Address"].Value?.ToString()
            ?? throw new InvalidOperationException("No consumer address found.");

        if (MessageBox.Show(
            $"Remove consumer?\n\nConsumer: {consumerAddress}\nSubscription: {subscriptionId}",
            "Remove Consumer", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            SetStatus($"Removing consumer {consumerAddress[..10]}...");
            btnDeleteFuncConsumer.Enabled = false;

            var funcService = _services.GetRequiredService<IFunctionsService>();
            var result = await funcService.RemoveConsumerAsync((ulong)subscriptionId, consumerAddress, chainId);

            if (result.Success)
            {
                var key = $"{subscriptionId}_{chainId}";
                if (_funcSubOnChainData.TryGetValue(key, out var cached))
                {
                    var updated = cached.Consumers.Where(c => !c.Equals(consumerAddress, StringComparison.OrdinalIgnoreCase)).ToList();
                    _funcSubOnChainData[key] = (updated, cached.OnChainInfo);
                }

                await LoadFuncSubsAsync();
                SetStatus($"Consumer removed. Tx: {result.TransactionHash[..10]}...");
                MessageBox.Show($"Consumer removed!\n\nTx Hash: {result.TransactionHash}", "Consumer Removed", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("Transaction failed on-chain.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error removing consumer:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Error");
        }
        finally
        {
            btnDeleteFuncConsumer.Enabled = true;
        }
    }

    private async void BtnCreateFuncSub_Click(object? sender, EventArgs e)
    {
        var walletService = _services.GetRequiredService<IWalletService>();
        var activeWallet = await walletService.GetActiveWalletAsync();
        if (activeWallet == null)
        {
            MessageBox.Show("No active wallet set.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var enabledNetworks = _cachedNetworks.Where(n => n.IsEnabled).ToList();

        using var dlg = new Form
        {
            Text = "Create Functions Subscriptions",
            Size = new Size(560, 420),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };

        var lblProject = new Label { Text = "Project Name:", Location = new Point(15, 15), AutoSize = true };
        var txtProject = new TextBox { Location = new Point(110, 12), Size = new Size(200, 25) };

        var lblEmail = new Label { Text = "Email:", Location = new Point(320, 15), AutoSize = true };
        var txtEmail = new TextBox { Location = new Point(360, 12), Size = new Size(175, 25) };

        var lblChains = new Label { Text = "Select chains (subscription name = Project | Network):", Location = new Point(15, 48), AutoSize = true };

        var clbChains = new CheckedListBox
        {
            Location = new Point(15, 68),
            Size = new Size(520, 250),
            CheckOnClick = true
        };

        // Populate chain list with balances (from cache)
        foreach (var net in enabledNetworks)
        {
            decimal eth = 0, link = 0;
            var cacheKey = (activeWallet.Address.ToLowerInvariant(), net.ChainId);
            if (_walletBalanceCache.TryGetValue(cacheKey, out var cachedBal))
            {
                eth = cachedBal.Balance.EthBalance;
                link = cachedBal.Balance.LinkBalance;
            }
            clbChains.Items.Add($"{net.Name} ({net.ChainId})  |  ETH: {eth:N6}  |  LINK: {link:N4}");
        }

        var btnOk = new Button { Text = "Create", DialogResult = DialogResult.OK, Location = new Point(360, 335), Size = new Size(80, 30) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(450, 335), Size = new Size(80, 30) };
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancel;
        dlg.Controls.AddRange(new Control[] { lblProject, txtProject, lblEmail, txtEmail, lblChains, clbChains, btnOk, btnCancel });

        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        var selectedIndices = clbChains.CheckedIndices.Cast<int>().ToList();
        if (selectedIndices.Count == 0)
        {
            MessageBox.Show("Select at least one chain.", "No Chains Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var projectName = string.IsNullOrWhiteSpace(txtProject.Text) ? null : txtProject.Text.Trim();
        var email = string.IsNullOrWhiteSpace(txtEmail.Text) ? null : txtEmail.Text.Trim();

        try
        {
            btnCreateFuncSub.Enabled = false;
            var funcService = _services.GetRequiredService<IFunctionsService>();
            var subRepo = _services.GetRequiredService<SubscriptionRepository>();

            // Pre-check Terms of Service allow list on each selected chain
            SetStatus("Checking Terms of Service status...");
            var notAllowed = new List<string>();
            foreach (var idx in selectedIndices)
            {
                var net = enabledNetworks[idx];
                var allowed = await funcService.IsAllowlistedAsync(activeWallet.Address, net.ChainId);
                if (!allowed)
                    notAllowed.Add(net.Name);
            }
            if (notAllowed.Count > 0)
            {
                SetStatus("Terms of Service not accepted on some chains.");
                MessageBox.Show(
                    $"Your wallet must accept the Chainlink Functions Terms of Service on the following networks before creating subscriptions:\n\n" +
                    $"  {string.Join("\n  ", notAllowed)}\n\n" +
                    $"Please visit https://functions.chain.link, connect your wallet, select each network, and accept the Terms of Service.",
                    "Terms of Service Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var created = new List<(ulong subId, int chainId, string networkName)>();
            var errors = new List<string>();

            foreach (var idx in selectedIndices)
            {
                var net = enabledNetworks[idx];
                var subName = projectName != null ? $"{projectName} | {net.Name}" : net.Name;
                try
                {
                    SetStatus($"Creating Functions subscription on {net.Name}...");
                    var subId = await funcService.CreateSubscriptionAsync(net.ChainId);
                    await subRepo.UpsertAsync((long)subId, activeWallet.Address, 0, net.ChainId, email, subName);
                    created.Add((subId, net.ChainId, net.Name));
                }
                catch (Exception ex)
                {
                    errors.Add($"{net.Name}: {ex.Message}");
                }
            }

            if (errors.Count > 0 && created.Count > 0)
            {
                SetStatus("Rolling back created subscriptions due to errors...");
                foreach (var (subId, chainId, networkName) in created)
                {
                    try
                    {
                        await funcService.CancelSubscriptionAsync(subId, activeWallet.Address, chainId);
                        var dbRecord = await subRepo.GetBySubscriptionIdAsync((long)subId, chainId);
                        if (dbRecord != null)
                            await subRepo.DeleteAsync(dbRecord.Id);
                    }
                    catch (Exception rollbackEx)
                    {
                        errors.Add($"Rollback {networkName}: {rollbackEx.Message}");
                    }
                }

                await LoadFuncSubsAsync();
                MessageBox.Show(
                    $"Failed on some chains. Rolled back {created.Count} that succeeded.\n\nErrors:\n{string.Join("\n", errors)}",
                    "Creation Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            else if (errors.Count > 0)
            {
                await LoadFuncSubsAsync();
                MessageBox.Show($"Failed:\n\n{string.Join("\n", errors)}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            else
            {
                await LoadFuncSubsAsync();
                var summary = string.Join("\n", created.Select(c => $"  {c.networkName}: #{c.subId}"));
                SetStatus($"Created {created.Count} Functions subscription(s).");
                MessageBox.Show($"Created {created.Count} subscription(s)!\n\n{summary}", "Functions Subscriptions Created", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Error");
        }
        finally
        {
            btnCreateFuncSub.Enabled = true;
        }
    }

    private async void BtnFundFuncSub_Click(object? sender, EventArgs e)
    {
        if (dgvFuncSubs.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a Functions subscription first.", "Fund Subscription", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var row = dgvFuncSubs.SelectedRows[0];
        var subscriptionId = Convert.ToInt64(row.Cells["SubscriptionId"].Value);
        var chainId = (int)row.Cells["ChainId"].Value;

        decimal availableLink = 0;
        try
        {
            var walletService = _services.GetRequiredService<IWalletService>();
            var wallet = await walletService.GetActiveWalletAsync();
            if (wallet != null)
            {
                var bal = await GetCachedBalanceAsync(wallet.Address, chainId);
                availableLink = bal.LinkBalance;
            }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[ChainlinkToolkit] Functions funding balance query failed: {ex.Message}"); }

        using var dlg = new Form
        {
            Text = $"Fund Functions Subscription #{subscriptionId}",
            Size = new Size(380, 190),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };

        var lblBalance = new Label
        {
            Text = $"Available:  {availableLink:N4} LINK",
            Location = new Point(15, 15),
            AutoSize = true,
            Font = new Font(Font.FontFamily, 8.5f),
            ForeColor = SystemColors.GrayText
        };

        var lblAmount = new Label { Text = "LINK Amount:", Location = new Point(15, 50), AutoSize = true };
        var txtAmount = new TextBox { Location = new Point(120, 47), Size = new Size(230, 25), PlaceholderText = "e.g. 5.0" };

        var btnOk = new Button { Text = "Fund", DialogResult = DialogResult.OK, Location = new Point(190, 95), Size = new Size(75, 30) };
        var btnCancelDlg = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(275, 95), Size = new Size(75, 30) };
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancelDlg;
        dlg.Controls.AddRange(new Control[] { lblBalance, lblAmount, txtAmount, btnOk, btnCancelDlg });

        if (dlg.ShowDialog(this) != DialogResult.OK
            || !decimal.TryParse(txtAmount.Text.Trim(), out var amount)
            || amount <= 0)
        {
            if (dlg.DialogResult == DialogResult.OK)
                MessageBox.Show("Enter a valid positive amount.", "Invalid Amount", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            SetStatus($"Funding Functions subscription #{subscriptionId} with {amount} LINK...");
            btnFundFuncSub.Enabled = false;
            var funcService = _services.GetRequiredService<IFunctionsService>();
            var result = await funcService.FundSubscriptionAsync((ulong)subscriptionId, amount, chainId);

            // Invalidate cached balance so next fund dialog shows fresh data
            if (result.Success)
            {
                var activeW = await _services.GetRequiredService<WalletRepository>().GetActiveAsync();
                if (activeW != null)
                    InvalidateCachedBalance(activeW.Address, chainId);
            }

            await LoadFuncSubsAsync();
            var statusMsg = result.Success ? "Success" : "Failed";
            SetStatus($"Fund {statusMsg} — Tx: {result.TransactionHash[..10]}...");
            MessageBox.Show(
                $"Fund {statusMsg}!\n\nAmount: {amount} LINK\nTx Hash: {result.TransactionHash}\nGas Used: {result.GasUsed}",
                "Fund Functions Subscription",
                MessageBoxButtons.OK,
                result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error funding subscription:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Error");
        }
        finally
        {
            btnFundFuncSub.Enabled = true;
        }
    }

    private async void BtnWithdrawFuncSub_Click(object? sender, EventArgs e)
    {
        if (dgvFuncSubs.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a Functions subscription first.", "Withdraw", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var row = dgvFuncSubs.SelectedRows[0];
        var subscriptionId = Convert.ToInt64(row.Cells["SubscriptionId"].Value);
        var chainId = (int)row.Cells["ChainId"].Value;
        var linkBal = row.Cells["LinkBalance"].Value?.ToString() ?? "0";

        if (MessageBox.Show(
            $"Withdraw all LINK from Functions subscription?\n\nSubscription: {subscriptionId}\nLINK Balance: {linkBal}\n\nThis will cancel the subscription on-chain and refund all remaining LINK to your active wallet.",
            "Withdraw Functions Subscription", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            SetStatus($"Withdrawing from Functions subscription {subscriptionId}...");
            btnWithdrawFuncSub.Enabled = false;

            var walletService = _services.GetRequiredService<IWalletService>();
            var activeWallet = await walletService.GetActiveWalletAsync();
            if (activeWallet == null)
            {
                MessageBox.Show("No active wallet set.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var funcService = _services.GetRequiredService<IFunctionsService>();
            var result = await funcService.CancelSubscriptionAsync((ulong)subscriptionId, activeWallet.Address, chainId);

            if (result.Success)
            {
                var subRepo = _services.GetRequiredService<SubscriptionRepository>();
                var dbRecord = await subRepo.GetBySubscriptionIdAsync(subscriptionId, chainId);
                if (dbRecord != null)
                    await subRepo.DeleteAsync(dbRecord.Id);

                await LoadFuncSubsAsync();
                SetStatus($"Withdrawn from {subscriptionId}. Tx: {result.TransactionHash[..10]}...");
                MessageBox.Show(
                    $"Funds withdrawn!\n\nLINK refunded: {linkBal}\nTx Hash: {result.TransactionHash}",
                    "Withdrawal Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("Transaction failed on-chain.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error withdrawing:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Error");
        }
        finally
        {
            btnWithdrawFuncSub.Enabled = true;
        }
    }

    private async void BtnAddFuncConsumer_Click(object? sender, EventArgs e)
    {
        if (dgvFuncSubs.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a Functions subscription first.", "Add Consumer", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var subRow = dgvFuncSubs.SelectedRows[0];
        var subscriptionId = Convert.ToInt64(subRow.Cells["SubscriptionId"].Value);
        var chainId = (int)subRow.Cells["ChainId"].Value;

        using var dlg = new Form
        {
            Text = $"Add Consumer to Subscription #{subscriptionId}",
            Size = new Size(420, 160),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };

        var lblAddr = new Label { Text = "Consumer Address:", Location = new Point(15, 20), AutoSize = true };
        var txtAddr = new TextBox { Location = new Point(135, 17), Size = new Size(255, 25), PlaceholderText = "0x..." };
        var btnOk = new Button { Text = "Add", DialogResult = DialogResult.OK, Location = new Point(230, 65), Size = new Size(75, 30) };
        var btnCancelDlg = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(315, 65), Size = new Size(75, 30) };
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancelDlg;
        dlg.Controls.AddRange(new Control[] { lblAddr, txtAddr, btnOk, btnCancelDlg });

        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        var consumerAddress = txtAddr.Text.Trim();
        if (string.IsNullOrEmpty(consumerAddress) || !consumerAddress.StartsWith("0x") || consumerAddress.Length != 42)
        {
            MessageBox.Show("Enter a valid Ethereum address (0x... 42 characters).", "Invalid Address", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            SetStatus($"Adding consumer {consumerAddress[..10]}... to subscription {subscriptionId}...");
            btnAddFuncConsumer.Enabled = false;

            var funcService = _services.GetRequiredService<IFunctionsService>();
            var result = await funcService.AddConsumerAsync((ulong)subscriptionId, consumerAddress, chainId);

            if (result.Success)
            {
                // Update in-memory cache with the new consumer
                var key = $"{subscriptionId}_{chainId}";
                if (_funcSubOnChainData.TryGetValue(key, out var cached))
                {
                    var updated = new List<string>(cached.Consumers) { consumerAddress };
                    _funcSubOnChainData[key] = (updated, cached.OnChainInfo);
                }

                // Increment the Consumers count in both master list and displayed grid
                {
                    var subId = subscriptionId;
                    var cId = chainId;
                    // Helper to rebuild a row with incremented Consumers
                    object RebuildRow(object oldItem)
                    {
                        var t = oldItem.GetType();
                        return new
                        {
                            Id = (int)t.GetProperty("Id")!.GetValue(oldItem)!,
                            SubscriptionId = (long)t.GetProperty("SubscriptionId")!.GetValue(oldItem)!,
                            Owner = (string)t.GetProperty("Owner")!.GetValue(oldItem)!,
                            LinkBalance = (string)t.GetProperty("LinkBalance")!.GetValue(oldItem)!,
                            Consumers = (int)t.GetProperty("Consumers")!.GetValue(oldItem)! + 1,
                            Network = (string)t.GetProperty("Network")!.GetValue(oldItem)!,
                            ChainId = (int)t.GetProperty("ChainId")!.GetValue(oldItem)!,
                            Email = (string?)t.GetProperty("Email")!.GetValue(oldItem),
                            ProjectName = (string?)t.GetProperty("ProjectName")!.GetValue(oldItem),
                            LastChecked = (string)t.GetProperty("LastChecked")!.GetValue(oldItem)!
                        };
                    }

                    // Update master list
                    for (int i = 0; i < _allFuncSubRows.Count; i++)
                    {
                        var t = _allFuncSubRows[i].GetType();
                        if ((long)t.GetProperty("SubscriptionId")!.GetValue(_allFuncSubRows[i])! == subId
                            && (int)t.GetProperty("ChainId")!.GetValue(_allFuncSubRows[i])! == cId)
                        {
                            _allFuncSubRows[i] = RebuildRow(_allFuncSubRows[i]);
                            break;
                        }
                    }

                    // Re-apply filter to refresh the displayed grid
                    int displayIdx = subRow.Index;
                    ApplyFuncFilter();
                    if (displayIdx < dgvFuncSubs.Rows.Count)
                    {
                        dgvFuncSubs.ClearSelection();
                        dgvFuncSubs.Rows[displayIdx].Selected = true;
                    }
                }

                // Refresh the consumers sub-grid for the selected subscription
                await UpdateFuncSubConsumersGridAsync();

                SetStatus($"Consumer added. Tx: {result.TransactionHash[..10]}...");
                MessageBox.Show($"Consumer added!\n\nAddress: {consumerAddress}\nTx Hash: {result.TransactionHash}", "Consumer Added", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("Transaction failed on-chain.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error adding consumer:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Error");
        }
        finally
        {
            btnAddFuncConsumer.Enabled = true;
        }
    }

    // ════════════════════════════════════════════════════════════════════
    //  AUTOMATION
    // ════════════════════════════════════════════════════════════════════

    private async Task LoadAutomationAsync()
    {
        try
        {
            SetStatus("Loading automation upkeeps...");

            var networkRepo = _services.GetRequiredService<NetworkRepository>();
            var autoRepo = _services.GetRequiredService<AutomationUpkeepRepository>();
            var networks = await networkRepo.GetAllAsync();

            var allUpkeeps = new List<object>();
            foreach (var net in networks)
            {
                var upkeeps = await autoRepo.GetAllAsync(net.ChainId);
                foreach (var u in upkeeps)
                {
                    allUpkeeps.Add(new
                    {
                        u.Id,
                        u.UpkeepId,
                        u.Target,
                        Balance = u.Balance.ToString("N4"),
                        u.Admin,
                        Paused = u.Paused ? "Yes" : "No",
                        Network = net.Name,
                        u.ChainId,
                        LastChecked = u.LastChecked.ToString("yyyy-MM-dd HH:mm")
                    });
                }
            }

            dgvAutomation.DataSource = allUpkeeps;
            SetStatus($"Loaded {allUpkeeps.Count} automation upkeeps.");
        }
        catch (Exception ex)
        {
            SetStatus($"Error loading automation data: {ex.Message}");
        }
    }

    private async void BtnRefreshAutomation_Click(object? sender, EventArgs e)
    {
        await LoadAutomationAsync();
    }

    private void DgvAutomation_ColumnHeaderMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        SortGrid(dgvAutomation, e.ColumnIndex);
    }

    private async void BtnUpkeepAnalytics_Click(object? sender, EventArgs e)
    {
        if (dgvAutomation.SelectedRows.Count == 0) { MessageBox.Show("Select an upkeep first."); return; }
        var row = dgvAutomation.SelectedRows[0];
        var upkeepId = row.Cells["UpkeepId"].Value?.ToString();
        var chainId = row.Cells["ChainId"].Value is int cid ? cid : 0;
        if (upkeepId == null || chainId == 0) return;

        try
        {
            SetStatus($"Loading analytics for upkeep {upkeepId[..Math.Min(10, upkeepId.Length)]}...");
            var service = _services.GetRequiredService<IUpkeepAnalyticsService>();
            var analytics = await service.GetAnalyticsAsync(upkeepId, chainId);

            lblUpkeepAnalyticsHeader.Text = $"Upkeep Analytics: {analytics.TotalExecutions} executions, {analytics.SuccessRate:P0} success rate, avg gas: {analytics.AvgGasUsed:N0}";
            dgvUpkeepExecutions.DataSource = analytics.RecentExecutions.Select(x => new
            {
                x.TxHash,
                Block = x.BlockNumber,
                Gas = x.GasUsed.ToString("N0"),
                Success = x.Success ? "Yes" : "No",
                Failure = x.FailureReason ?? "",
                Executed = x.ExecutedAt.ToString("yyyy-MM-dd HH:mm")
            }).ToList();
            SetStatus("Ready");
        }
        catch (Exception ex) { SetStatus($"Error: {ex.Message}"); }
    }

    // ════════════════════════════════════════════════════════════════════
    //  CCIP
    // ════════════════════════════════════════════════════════════════════

    private async Task LoadCcipAsync()
    {
        try
        {
            SetStatus("Loading CCIP messages...");
            var repo = _services.GetRequiredService<CcipMessageRepository>();
            var messages = await repo.GetRecentAsync(100);

            dgvCcip.DataSource = messages.Select(m => new
            {
                m.MessageId,
                m.SourceChain,
                m.DestChain,
                m.Status,
                m.TransactionHash,
                Sent = m.SentAt.ToString("yyyy-MM-dd HH:mm"),
                Completed = m.CompletedAt?.ToString("yyyy-MM-dd HH:mm") ?? ""
            }).ToList();

            SetStatus($"Loaded {messages.Count} CCIP messages.");
        }
        catch (Exception ex)
        {
            SetStatus($"Error loading CCIP data: {ex.Message}");
        }
    }

    private async void BtnRefreshCcip_Click(object? sender, EventArgs e)
    {
        await LoadCcipAsync();
    }

    private void DgvCcip_ColumnHeaderMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        SortGrid(dgvCcip, e.ColumnIndex);
    }

    private async Task LoadCcipLifecycleAsync()
    {
        try
        {
            var service = _services.GetRequiredService<ICcipLifecycleService>();
            var summary = await service.GetPendingSummaryAsync();
            lblCcipLifecycleHeader.Text = $"CCIP Messages: {summary.TotalTracked} tracked \u2014 {summary.Pending} pending, {summary.Committed} committed, {summary.Executed} executed, {summary.Failed} failed \u2014 avg latency: {summary.AvgLatencySeconds:N0}s";
            dgvCcipLifecycle.DataSource = summary.RecentMessages.Select(m => new
            {
                m.MessageId,
                Source = m.SourceNetwork ?? m.SourceChainId.ToString(),
                Dest = m.DestNetwork ?? m.DestChainId.ToString(),
                m.Status,
                Sent = m.SentAt.ToString("yyyy-MM-dd HH:mm"),
                Executed = m.ExecutedAt?.ToString("yyyy-MM-dd HH:mm") ?? "\u2014",
                Latency = m.LatencySeconds.HasValue ? $"{m.LatencySeconds:N0}s" : "\u2014",
                SourceTx = m.SourceTxHash?[..Math.Min(10, m.SourceTxHash.Length)] ?? ""
            }).ToList();
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[ChainlinkToolkit] CCIP lifecycle load failed: {ex.Message}"); }
    }

    private async void BtnRefreshCcipLifecycle_Click(object? sender, EventArgs e) => await LoadCcipLifecycleAsync();

    // ════════════════════════════════════════════════════════════════════
    //  FUNCTIONS  –  Templates + Execution + Recent Requests
    // ════════════════════════════════════════════════════════════════════

    private async Task LoadFunctionsAsync()
    {
        try
        {
            SetStatus("Loading Functions templates and requests...");

            // ── Load templates into list ────────────────────────────
            await LoadFuncTemplatesAsync();

            // ── Populate chain combo ────────────────────────────────
            await PopulateFuncChainComboAsync();

            // ── Load recent requests ────────────────────────────────
            await LoadFuncRecentRequestsAsync();

            SetStatus("Functions tab ready.");
        }
        catch (Exception ex)
        {
            SetStatus($"Error loading Functions data: {ex.Message}");
        }
    }

    private async Task LoadFuncTemplatesAsync()
    {
        var repo = _services.GetRequiredService<FunctionsTemplateRepository>();
        _loadedTemplates = await repo.GetAllAsync();

        lstFuncTemplates.Items.Clear();
        foreach (var t in _loadedTemplates)
        {
            lstFuncTemplates.Items.Add(t.Name);
        }

        // Show first template if available
        if (lstFuncTemplates.Items.Count > 0)
        {
            lstFuncTemplates.SelectedIndex = 0;
        }
        else
        {
            txtFuncSource.Text = string.Empty;
            lblFuncTemplateName.Text = "No templates";
            lblFuncTemplateDesc.Text = string.Empty;
        }
    }

    private async Task PopulateFuncChainComboAsync()
    {
        var networkRepo = _services.GetRequiredService<NetworkRepository>();
        var networks = await networkRepo.GetAllAsync();
        _cachedNetworks = networks;

        cmbFuncChain.Items.Clear();
        foreach (var net in networks.Where(n => n.IsEnabled))
        {
            cmbFuncChain.Items.Add(new ChainItem(net.Name, net.ChainId));
        }
        if (cmbFuncChain.Items.Count > 0)
        {
            cmbFuncChain.SelectedIndex = 0;
        }
    }

    private async Task LoadFuncRecentRequestsAsync()
    {
        var reqRepo = _services.GetRequiredService<FunctionsRequestRepository>();
        var requests = await reqRepo.GetRecentAsync(50);

        var rows = requests.Select(r =>
        {
            var netName = _cachedNetworks.FirstOrDefault(n => n.ChainId == r.ChainId)?.Name ?? r.ChainId.ToString();
            return new
            {
                r.Id,
                r.RequestId,
                SubId = r.SubscriptionId,
                r.Status,
                Network = netName,
                Response = r.Response ?? "",
                Created = r.CreatedAt.ToString("yyyy-MM-dd HH:mm")
            };
        }).ToList();

        dgvFuncRequests.DataSource = rows;
    }

    private void LstFuncTemplates_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (lstFuncTemplates.SelectedIndex < 0 || lstFuncTemplates.SelectedIndex >= _loadedTemplates.Count)
            return;

        var template = _loadedTemplates[lstFuncTemplates.SelectedIndex];
        lblFuncTemplateName.Text = template.Name;
        lblFuncTemplateDesc.Text = template.Description ?? "(no description)";
        txtFuncSource.Text = template.SourceCode;
        txtFuncArgs.Text = template.DefaultArgs ?? string.Empty;
    }

    private async void CmbFuncChain_SelectedIndexChanged(object? sender, EventArgs e)
    {
        await LoadFuncSubscriptionsForSelectedChainAsync();
    }

    private async Task LoadFuncSubscriptionsForSelectedChainAsync()
    {
        cmbFuncSubscription.Items.Clear();

        if (cmbFuncChain.SelectedItem is not ChainItem chain) return;

        var subRepo = _services.GetRequiredService<SubscriptionRepository>();
        var allSubs = await subRepo.GetAllAsync();
        var chainSubs = allSubs.Where(s => s.ChainId == chain.ChainId).ToList();

        foreach (var s in chainSubs)
        {
            cmbFuncSubscription.Items.Add(new FuncSubItem(s.SubscriptionId, s.LinkBalance));
        }

        if (cmbFuncSubscription.Items.Count > 0)
            cmbFuncSubscription.SelectedIndex = 0;
    }

    private async void BtnAddTemplate_Click(object? sender, EventArgs e)
    {
        var (ok, name, desc, source, args, lang) = ShowFuncTemplateDialog("Add Template", "", "", "", "", "JavaScript");
        if (!ok) return;

        var repo = _services.GetRequiredService<FunctionsTemplateRepository>();
        await repo.InsertAsync(name!, desc, source!, args, lang!);
        await LoadFuncTemplatesAsync();
        SetStatus("Template added.");
    }

    private async void BtnEditTemplate_Click(object? sender, EventArgs e)
    {
        if (lstFuncTemplates.SelectedIndex < 0 || lstFuncTemplates.SelectedIndex >= _loadedTemplates.Count)
        {
            MessageBox.Show("Select a template to edit.", "Edit Template", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var existing = _loadedTemplates[lstFuncTemplates.SelectedIndex];
        var (ok, name, desc, source, args, lang) = ShowFuncTemplateDialog(
            "Edit Template", existing.Name, existing.Description ?? "", existing.SourceCode,
            existing.DefaultArgs ?? "", existing.Language);
        if (!ok) return;

        var repo = _services.GetRequiredService<FunctionsTemplateRepository>();
        await repo.UpdateAsync(existing.Id, name!, desc, source!, args, lang!);
        await LoadFuncTemplatesAsync();
        SetStatus("Template updated.");
    }

    private async void BtnDeleteTemplate_Click(object? sender, EventArgs e)
    {
        if (lstFuncTemplates.SelectedIndex < 0 || lstFuncTemplates.SelectedIndex >= _loadedTemplates.Count)
        {
            MessageBox.Show("Select a template to delete.", "Delete Template", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var existing = _loadedTemplates[lstFuncTemplates.SelectedIndex];
        if (MessageBox.Show($"Delete template \"{existing.Name}\"?", "Confirm Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        var repo = _services.GetRequiredService<FunctionsTemplateRepository>();
        await repo.DeleteAsync(existing.Id);
        await LoadFuncTemplatesAsync();
        SetStatus("Template deleted.");
    }

    private async void BtnDuplicateTemplate_Click(object? sender, EventArgs e)
    {
        if (lstFuncTemplates.SelectedIndex < 0 || lstFuncTemplates.SelectedIndex >= _loadedTemplates.Count)
        {
            MessageBox.Show("Select a template to duplicate.", "Duplicate Template", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var existing = _loadedTemplates[lstFuncTemplates.SelectedIndex];
        var newName = existing.Name + " (Copy)";

        var repo = _services.GetRequiredService<FunctionsTemplateRepository>();
        await repo.InsertAsync(newName, existing.Description, existing.SourceCode, existing.DefaultArgs, existing.Language);
        await LoadFuncTemplatesAsync();
        SetStatus($"Template duplicated as \"{newName}\".");
    }

    private async void BtnExecuteFunc_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtFuncSource.Text))
        {
            MessageBox.Show("Enter or select source code to execute.", "Execute Functions",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (cmbFuncChain.SelectedItem is not ChainItem chain)
        {
            MessageBox.Show("Select a chain.", "Execute Functions",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (cmbFuncSubscription.SelectedItem is not FuncSubItem sub)
        {
            MessageBox.Show("Select a subscription.", "Execute Functions",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!uint.TryParse(txtFuncGasLimit.Text, out var gasLimit) || gasLimit == 0)
        {
            gasLimit = 300_000;
        }

        try
        {
            SetStatus("Sending Functions request...");
            btnExecuteFunc.Enabled = false;

            // Parse args: expect JSON array of strings, e.g. ["arg1","arg2"]
            var argsText = txtFuncArgs.Text.Trim();
            string[] args = Array.Empty<string>();
            if (!string.IsNullOrEmpty(argsText))
            {
                try
                {
                    args = JsonSerializer.Deserialize<string[]>(argsText) ?? Array.Empty<string>();
                }
                catch
                {
                    // If not valid JSON array, treat as single arg
                    args = new[] { argsText };
                }
            }

            var functionsService = _services.GetRequiredService<IFunctionsService>();
            var result = await functionsService.SendRequestAsync(
                txtFuncSource.Text, args, (ulong)sub.SubscriptionId, gasLimit, chain.ChainId);

            // Record in the database
            var reqRepo = _services.GetRequiredService<FunctionsRequestRepository>();
            await reqRepo.InsertAsync(result.RequestId, (long)result.SubscriptionId,
                txtFuncSource.Text[..Math.Min(500, txtFuncSource.Text.Length)], "Sent", chain.ChainId);

            MessageBox.Show(
                $"Request sent successfully!\n\nRequest ID: {result.RequestId}\nTx Hash: {result.TransactionHash}",
                "Functions Request Sent", MessageBoxButtons.OK, MessageBoxIcon.Information);

            await LoadFuncRecentRequestsAsync();
            SetStatus("Functions request sent.");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error sending request: {ex.Message}", "Functions Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Functions request failed.");
        }
        finally
        {
            btnExecuteFunc.Enabled = true;
        }
    }

    private async void BtnRefreshFunctions_Click(object? sender, EventArgs e)
    {
        await LoadFunctionsAsync();
    }

    private async void BtnRefreshFuncRequests_Click(object? sender, EventArgs e)
    {
        await LoadFuncRecentRequestsAsync();
    }

    private (bool Ok, string? Name, string? Description, string? SourceCode, string? DefaultArgs, string? Language)
        ShowFuncTemplateDialog(string title, string name, string desc, string source, string args, string lang)
    {
        using var dlg = new Form
        {
            Text = title,
            Size = new Size(600, 550),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };

        var lblName = new Label { Text = "Name:", Location = new Point(15, 20), Size = new Size(80, 20) };
        var txtName = new TextBox { Text = name, Location = new Point(100, 17), Size = new Size(470, 25) };

        var lblDesc = new Label { Text = "Description:", Location = new Point(15, 55), Size = new Size(80, 20) };
        var txtDesc = new TextBox { Text = desc, Location = new Point(100, 52), Size = new Size(470, 25) };

        var lblLang = new Label { Text = "Language:", Location = new Point(15, 90), Size = new Size(80, 20) };
        var cmbLang = new ComboBox
        {
            Location = new Point(100, 87), Size = new Size(150, 25),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        cmbLang.Items.AddRange(new object[] { "JavaScript", "Solidity" });
        cmbLang.SelectedItem = lang;

        var lblSrc = new Label { Text = "Source Code:", Location = new Point(15, 125), Size = new Size(100, 20) };
        var txtSrc = new TextBox
        {
            Text = source, Location = new Point(15, 148), Size = new Size(555, 220),
            Multiline = true, ScrollBars = ScrollBars.Both, Font = new Font("Consolas", 9)
        };

        var lblArgs = new Label { Text = "Default Args:", Location = new Point(15, 378), Size = new Size(100, 20) };
        var txtArgs = new TextBox { Text = args, Location = new Point(120, 375), Size = new Size(450, 25) };

        var btnOk = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(400, 470), Size = new Size(80, 30) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(490, 470), Size = new Size(80, 30) };
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancel;

        dlg.Controls.AddRange(new Control[] { lblName, txtName, lblDesc, txtDesc, lblLang, cmbLang, lblSrc, txtSrc, lblArgs, txtArgs, btnOk, btnCancel });

        if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(txtName.Text))
            return (false, null, null, null, null, null);

        return (true, txtName.Text.Trim(), txtDesc.Text.Trim(), txtSrc.Text,
            string.IsNullOrWhiteSpace(txtArgs.Text) ? null : txtArgs.Text.Trim(),
            cmbLang.SelectedItem?.ToString() ?? "JavaScript");
    }

    private record FuncSubItem(long SubscriptionId, decimal LinkBalance)
    {
        public override string ToString() => $"Sub #{SubscriptionId} ({LinkBalance:N2} LINK)";
    }

    // ════════════════════════════════════════════════════════════════════
    //  PROJECTS
    // ════════════════════════════════════════════════════════════════════

    private async Task LoadProjectsAsync()
    {
        try
        {
            SetStatus("Loading projects...");
            var repo = _services.GetRequiredService<ProjectRepository>();
            var projects = await repo.GetAllWithIdAsync();

            // Resolve wallet names for display
            var walletRepo = _services.GetRequiredService<WalletRepository>();
            var wallets = await walletRepo.GetAllAsync();
            var walletMap = wallets.ToDictionary(w => w.Id, w => w);

            dgvProjects.DataSource = projects.Select(p =>
            {
                var walletDisplay = "(none)";
                if (p.WalletId is int wId && walletMap.TryGetValue(wId, out var w))
                    walletDisplay = $"{w.Name} ({w.Address[..8]}...)";

                return new
                {
                    p.Id,
                    p.Name,
                    p.Path,
                    p.ProjectType,
                    Wallet = walletDisplay,
                    ChainlinkServices = string.Join(", ", p.ChainlinkServicesUsed),
                    LastScanned = p.LastModified.ToString("yyyy-MM-dd HH:mm")
                };
            }).ToList();

            SetStatus($"Loaded {projects.Count} projects.");
        }
        catch (Exception ex)
        {
            SetStatus($"Error loading projects: {ex.Message}");
        }
    }

    private async void BtnRefreshProjects_Click(object? sender, EventArgs e)
    {
        await LoadProjectsAsync();
    }

    private async void BtnAddProject_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select a project folder to add",
            ShowNewFolderButton = false,
            UseDescriptionForTitle = true,
            InitialDirectory = _settings.ProjectScanRoot ?? ""
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        var folderPath = dialog.SelectedPath;

        try
        {
            SetStatus($"Scanning {folderPath}...");

            var scanner = _services.GetRequiredService<IProjectScannerService>();
            var detail = await scanner.GetProjectDetailAsync(folderPath);

            if (detail is null)
            {
                MessageBox.Show(
                    "No recognized project found in the selected folder.\n\nSupported types: Hardhat, Foundry, Truffle, .NET, etc.",
                    "Add Project",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                SetStatus("Ready");
                return;
            }

            var repo = _services.GetRequiredService<ProjectRepository>();
            var servicesStr = detail.ChainlinkServicesUsed.Count > 0
                ? string.Join(",", detail.ChainlinkServicesUsed)
                : null;
            await repo.UpsertAsync(detail.Name, detail.Path, detail.ProjectType, servicesStr);

            await LoadProjectsAsync();
            SetStatus($"Added project: {detail.Name}");
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Error adding project:\n\n{ex.Message}",
                "Add Project",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            SetStatus("Error");
        }
    }

    private int GetSelectedProjectId()
    {
        if (dgvProjects.SelectedRows.Count == 0) return -1;
        var row = dgvProjects.SelectedRows[0];
        var idCell = row.Cells["Id"];
        return idCell?.Value is int id ? id : -1;
    }

    private async void DgvProjects_SelectionChanged(object? sender, EventArgs e)
    {
        var projectId = GetSelectedProjectId();
        if (projectId < 0)
        {
            dgvProjectVrfSubs.DataSource = null;
            dgvProjectFuncSubs.DataSource = null;
            return;
        }

        await LoadProjectVrfSubsAsync(projectId);
        await LoadProjectFuncSubsAsync(projectId);
    }

    private async Task LoadProjectVrfSubsAsync(int projectId)
    {
        try
        {
            var repo = _services.GetRequiredService<ProjectVrfSubscriptionRepository>();
            var links = await repo.GetByProjectIdAsync(projectId);

            dgvProjectVrfSubs.DataSource = links.Select(l => new
            {
                l.Id,
                l.Name,
                l.ChainId,
                VrfSubId = l.VrfSubscriptionId?.ToString() ?? "(none)"
            }).ToList();
        }
        catch (Exception ex)
        {
            SetStatus($"Error loading VRF links: {ex.Message}");
        }
    }

    private async Task LoadProjectFuncSubsAsync(int projectId)
    {
        try
        {
            var repo = _services.GetRequiredService<ProjectSubscriptionRepository>();
            var links = await repo.GetByProjectIdAsync(projectId);

            dgvProjectFuncSubs.DataSource = links.Select(l => new
            {
                l.Id,
                l.Name,
                l.ChainId,
                FuncSubId = l.SubscriptionId?.ToString() ?? "(none)"
            }).ToList();
        }
        catch (Exception ex)
        {
            SetStatus($"Error loading Functions links: {ex.Message}");
        }
    }

    private async void BtnAddVrfLink_Click(object? sender, EventArgs e)
    {
        var projectId = GetSelectedProjectId();
        if (projectId < 0) { MessageBox.Show("Select a project first."); return; }

        var (ok, name, chainId, subDbId) = await ShowSubscriptionLinkDialog("Add VRF Subscription Link", isVrf: true);
        if (!ok) return;

        var repo = _services.GetRequiredService<ProjectVrfSubscriptionRepository>();
        await repo.InsertAsync(projectId, chainId, name!, subDbId);
        await LoadProjectVrfSubsAsync(projectId);
    }

    private async void BtnEditVrfLink_Click(object? sender, EventArgs e)
    {
        var projectId = GetSelectedProjectId();
        if (projectId < 0 || dgvProjectVrfSubs.SelectedRows.Count == 0) return;

        var linkId = (int)dgvProjectVrfSubs.SelectedRows[0].Cells["Id"].Value;

        var (ok, name, chainId, subDbId) = await ShowSubscriptionLinkDialog("Edit VRF Subscription Link", isVrf: true);
        if (!ok) return;

        var repo = _services.GetRequiredService<ProjectVrfSubscriptionRepository>();
        await repo.UpdateAsync(linkId, chainId, name!, subDbId);
        await LoadProjectVrfSubsAsync(projectId);
    }

    private async void BtnDeleteVrfLink_Click(object? sender, EventArgs e)
    {
        var projectId = GetSelectedProjectId();
        if (projectId < 0 || dgvProjectVrfSubs.SelectedRows.Count == 0) return;

        var linkId = (int)dgvProjectVrfSubs.SelectedRows[0].Cells["Id"].Value;

        if (MessageBox.Show("Delete this VRF subscription link?", "Confirm",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        var repo = _services.GetRequiredService<ProjectVrfSubscriptionRepository>();
        await repo.DeleteAsync(linkId);
        await LoadProjectVrfSubsAsync(projectId);
    }

    private async void BtnAddFuncLink_Click(object? sender, EventArgs e)
    {
        var projectId = GetSelectedProjectId();
        if (projectId < 0) { MessageBox.Show("Select a project first."); return; }

        var (ok, name, chainId, subDbId) = await ShowSubscriptionLinkDialog("Add Functions Subscription Link", isVrf: false);
        if (!ok) return;

        var repo = _services.GetRequiredService<ProjectSubscriptionRepository>();
        await repo.InsertAsync(projectId, chainId, name!, subDbId);
        await LoadProjectFuncSubsAsync(projectId);
    }

    private async void BtnEditFuncLink_Click(object? sender, EventArgs e)
    {
        var projectId = GetSelectedProjectId();
        if (projectId < 0 || dgvProjectFuncSubs.SelectedRows.Count == 0) return;

        var linkId = (int)dgvProjectFuncSubs.SelectedRows[0].Cells["Id"].Value;

        var (ok, name, chainId, subDbId) = await ShowSubscriptionLinkDialog("Edit Functions Subscription Link", isVrf: false);
        if (!ok) return;

        var repo = _services.GetRequiredService<ProjectSubscriptionRepository>();
        await repo.UpdateAsync(linkId, chainId, name!, subDbId);
        await LoadProjectFuncSubsAsync(projectId);
    }

    private async void BtnDeleteFuncLink_Click(object? sender, EventArgs e)
    {
        var projectId = GetSelectedProjectId();
        if (projectId < 0 || dgvProjectFuncSubs.SelectedRows.Count == 0) return;

        var linkId = (int)dgvProjectFuncSubs.SelectedRows[0].Cells["Id"].Value;

        if (MessageBox.Show("Delete this Functions subscription link?", "Confirm",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        var repo = _services.GetRequiredService<ProjectSubscriptionRepository>();
        await repo.DeleteAsync(linkId);
        await LoadProjectFuncSubsAsync(projectId);
    }

    private async Task<(bool Ok, string? Name, int ChainId, int? SubDbId)> ShowSubscriptionLinkDialog(
        string title, bool isVrf)
    {
        using var dlg = new Form
        {
            Text = title,
            Size = new Size(400, 260),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };

        var lblName = new Label { Text = "Name:", Location = new Point(15, 20), Size = new Size(80, 20) };
        var txtName = new TextBox { Location = new Point(100, 17), Size = new Size(260, 25) };

        var lblChain = new Label { Text = "Chain:", Location = new Point(15, 55), Size = new Size(80, 20) };
        var cmbChain = new ComboBox { Location = new Point(100, 52), Size = new Size(260, 25), DropDownStyle = ComboBoxStyle.DropDownList };

        var lblSub = new Label { Text = "Subscription:", Location = new Point(15, 90), Size = new Size(80, 20) };
        var cmbSub = new ComboBox { Location = new Point(100, 87), Size = new Size(260, 25), DropDownStyle = ComboBoxStyle.DropDownList };

        var btnOk = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(200, 175), Size = new Size(75, 30) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(285, 175), Size = new Size(75, 30) };
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancel;

        dlg.Controls.AddRange(new Control[] { lblName, txtName, lblChain, cmbChain, lblSub, cmbSub, btnOk, btnCancel });

        // Populate chain dropdown from networks
        var networkRepo = _services.GetRequiredService<NetworkRepository>();
        var networks = await networkRepo.GetAllAsync();
        foreach (var net in networks)
            cmbChain.Items.Add(new ChainItem(net.Name, net.ChainId));
        if (cmbChain.Items.Count > 0) cmbChain.SelectedIndex = 0;

        // When chain changes, reload subscription dropdown
        cmbChain.SelectedIndexChanged += async (_, _) =>
        {
            cmbSub.Items.Clear();
            cmbSub.Items.Add(new SubItem("(none)", null));
            if (cmbChain.SelectedItem is ChainItem ci)
            {
                if (isVrf)
                {
                    var vrfRepo = _services.GetRequiredService<VrfSubscriptionRepository>();
                    var subs = await vrfRepo.GetAllAsync(ci.ChainId);
                    foreach (var s in subs)
                        cmbSub.Items.Add(new SubItem($"#{s.SubscriptionId} ({s.Owner[..8]}...)", s.Id));
                }
                else
                {
                    var funcRepo = _services.GetRequiredService<SubscriptionRepository>();
                    var subs = await funcRepo.GetAllAsync();
                    foreach (var s in subs.Where(x => x.ChainId == ci.ChainId))
                        cmbSub.Items.Add(new SubItem($"#{s.SubscriptionId} ({s.Owner[..Math.Min(8, s.Owner.Length)]}...)", s.Id));
                }
            }
            cmbSub.SelectedIndex = 0;
        };

        // Trigger initial load
        cmbChain.SelectedIndex = cmbChain.Items.Count > 0 ? 0 : -1;

        if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(txtName.Text))
            return (false, null, 0, null);

        var selectedChain = cmbChain.SelectedItem is ChainItem chain ? chain.ChainId : 0;
        var selectedSub = cmbSub.SelectedItem is SubItem sub ? sub.DbId : null;

        return (true, txtName.Text.Trim(), selectedChain, selectedSub);
    }

    private record ChainItem(string Name, int ChainId)
    {
        public override string ToString() => $"{Name} ({ChainId})";
    }

    private record SubItem(string Display, int? DbId)
    {
        public override string ToString() => Display;
    }

    // ════════════════════════════════════════════════════════════════════
    //  TRANSACTIONS
    // ════════════════════════════════════════════════════════════════════

    private async Task LoadTransactionsAsync()
    {
        try
        {
            SetStatus("Loading transactions...");

            var networkRepo = _services.GetRequiredService<NetworkRepository>();
            var txRepo = _services.GetRequiredService<TransactionRepository>();
            var networks = await networkRepo.GetAllAsync();

            var allTx = new List<object>();
            foreach (var net in networks)
            {
                var transactions = await txRepo.GetRecentAsync(net.ChainId, 50);
                foreach (var t in transactions)
                {
                    allTx.Add(new
                    {
                        t.Id,
                        t.TransactionHash,
                        From = t.From,
                        To = t.To,
                        Value = t.Value.ToString("N8"),
                        t.Method,
                        t.GasUsed,
                        Success = t.Success ? "Yes" : "No",
                        Network = net.Name,
                        t.ChainId,
                        Time = t.Timestamp.ToString("yyyy-MM-dd HH:mm")
                    });
                }
            }

            // Sort by timestamp descending (most recent first), take top 200
            dgvTransactions.DataSource = allTx;
            SetStatus($"Loaded {allTx.Count} transactions.");
        }
        catch (Exception ex)
        {
            SetStatus($"Error loading transactions: {ex.Message}");
        }
    }

    private async void BtnRefreshTransactions_Click(object? sender, EventArgs e)
    {
        await LoadTransactionsAsync();
    }

    private void DgvTransactions_ColumnHeaderMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        SortGrid(dgvTransactions, e.ColumnIndex);
    }

    // ════════════════════════════════════════════════════════════════════
    //  CONTRACTS  –  Interaction UI
    // ════════════════════════════════════════════════════════════════════

    private async Task LoadContractsTabAsync()
    {
        try
        {
            SetStatus("Loading Contracts tab...");

            // ── Populate chain combo ────────────────────────────────
            cmbContractChain.Items.Clear();
            var networkRepo = _services.GetRequiredService<NetworkRepository>();
            var networks = await networkRepo.GetAllAsync();
            _cachedNetworks = networks;

            foreach (var net in networks.Where(n => n.IsEnabled))
            {
                cmbContractChain.Items.Add(new ChainItem(net.Name, net.ChainId));
            }
            if (cmbContractChain.Items.Count > 0)
                cmbContractChain.SelectedIndex = 0;

            // ── Populate ABI preset combo ───────────────────────────
            cmbAbiPreset.Items.Clear();
            cmbAbiPreset.Items.Add("(Custom ABI)");
            cmbAbiPreset.Items.Add("ERC-20 Token");
            cmbAbiPreset.Items.Add("LINK Token");
            cmbAbiPreset.Items.Add("Price Feed");
            cmbAbiPreset.Items.Add("VRF Coordinator");
            cmbAbiPreset.Items.Add("Functions Router");
            cmbAbiPreset.Items.Add("CCIP Router");
            cmbAbiPreset.Items.Add("Automation Registry");
            cmbAbiPreset.Items.Add("Data Streams Verifier");
            cmbAbiPreset.SelectedIndex = 0;

            // ── Load saved contracts for current chain ──────────────
            await LoadSavedContractsForSelectedChainAsync();

            SetStatus("Contracts tab ready.");
        }
        catch (Exception ex)
        {
            SetStatus($"Error loading Contracts tab: {ex.Message}");
        }
    }

    private async Task LoadSavedContractsForSelectedChainAsync()
    {
        cmbSavedContracts.Items.Clear();
        cmbSavedContracts.Items.Add("(New Contract)");

        if (cmbContractChain.SelectedItem is ChainItem chain)
        {
            var repo = _services.GetRequiredService<SavedContractRepository>();
            var contracts = await repo.GetByChainIdAsync(chain.ChainId);
            foreach (var c in contracts)
            {
                cmbSavedContracts.Items.Add(new SavedContractItem(c.Id, c.Name, c.Address, c.Abi));
            }
        }

        cmbSavedContracts.SelectedIndex = 0;
    }

    private async void CmbContractChain_SelectedIndexChanged(object? sender, EventArgs e)
    {
        await LoadSavedContractsForSelectedChainAsync();
        await LoadContractTxHistoryAsync();
    }

    private void CmbSavedContracts_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (cmbSavedContracts.SelectedItem is SavedContractItem saved)
        {
            txtContractAddress.Text = saved.Address;
            _currentAbiJson = saved.AbiJson;
            ParseAndDisplayAbi(saved.AbiJson);
        }
    }

    private void CmbAbiPreset_SelectedIndexChanged(object? sender, EventArgs e)
    {
        var selectedIndex = cmbAbiPreset.SelectedIndex;
        if (selectedIndex <= 0) return; // Custom or nothing

        string abiJson = selectedIndex switch
        {
            1 => Blockchain.AbiDefinitions.Erc20Abi.Abi,
            2 => Blockchain.AbiDefinitions.LinkTokenAbi.Abi,
            3 => Blockchain.AbiDefinitions.PriceFeedAbi.Abi,
            4 => Blockchain.AbiDefinitions.VrfCoordinatorAbi.Abi,
            5 => Blockchain.AbiDefinitions.FunctionsRouterAbi.Abi,
            6 => Blockchain.AbiDefinitions.CcipRouterAbi.Abi,
            7 => Blockchain.AbiDefinitions.AutomationRegistryAbi.Abi,
            8 => Blockchain.AbiDefinitions.DataStreamsVerifierAbi.Abi,
            _ => string.Empty
        };

        if (!string.IsNullOrEmpty(abiJson))
        {
            _currentAbiJson = abiJson;
            ParseAndDisplayAbi(abiJson);
        }
    }

    private void BtnPasteAbi_Click(object? sender, EventArgs e)
    {
        var clipText = Clipboard.GetText();
        if (string.IsNullOrWhiteSpace(clipText))
        {
            MessageBox.Show("Clipboard is empty.", "Paste ABI", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!AbiParser.IsValidAbi(clipText))
        {
            MessageBox.Show("Clipboard does not contain a valid ABI JSON array.", "Invalid ABI",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        cmbAbiPreset.SelectedIndex = 0; // Set to Custom
        _currentAbiJson = clipText;
        ParseAndDisplayAbi(clipText);
        SetStatus("ABI pasted from clipboard.");
    }

    private void ParseAndDisplayAbi(string abiJson)
    {
        try
        {
            _currentParsedAbi = AbiParser.Parse(abiJson);

            lstContractFunctions.Items.Clear();
            foreach (var func in _currentParsedAbi.Functions)
            {
                var prefix = func.IsReadOnly ? "[R]" : "[W]";
                var paramsList = string.Join(", ", func.Inputs.Select(p => $"{p.Type} {p.Name}"));
                lstContractFunctions.Items.Add($"{prefix} {func.Name}({paramsList})");
            }

            if (lstContractFunctions.Items.Count > 0)
                lstContractFunctions.SelectedIndex = 0;

            SetStatus($"Parsed ABI: {_currentParsedAbi.Functions.Count} functions, {_currentParsedAbi.Events.Count} events.");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error parsing ABI: {ex.Message}", "ABI Parse Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LstContractFunctions_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_currentParsedAbi is null || lstContractFunctions.SelectedIndex < 0
            || lstContractFunctions.SelectedIndex >= _currentParsedAbi.Functions.Count)
            return;

        _selectedContractFunction = _currentParsedAbi.Functions[lstContractFunctions.SelectedIndex];
        BuildParamInputs(_selectedContractFunction);

        // Show/hide write vs read buttons
        btnExecuteRead.Visible = _selectedContractFunction.IsReadOnly;
        btnExecuteWrite.Visible = !_selectedContractFunction.IsReadOnly;

        // Show ETH value input for payable functions
        var isPayable = _selectedContractFunction.StateMutability == "payable";
        txtEthValue.Visible = isPayable;
        lblEthValue.Visible = isPayable;

        lblSelectedFunc.Text = _selectedContractFunction.IsReadOnly
            ? $"Read: {_selectedContractFunction.Name}"
            : $"Write: {_selectedContractFunction.Name} ({_selectedContractFunction.StateMutability})";
    }

    private void BuildParamInputs(AbiFunction func)
    {
        // Clear existing dynamic controls
        foreach (var (lbl, txt) in _dynamicParamControls)
        {
            panelParams.Controls.Remove(lbl);
            panelParams.Controls.Remove(txt);
            lbl.Dispose();
            txt.Dispose();
        }
        _dynamicParamControls.Clear();

        foreach (var param in func.Inputs)
        {
            var lbl = new Label
            {
                Text = $"{param.Name} ({param.Type}):",
                AutoSize = true,
                Margin = new Padding(3, 6, 3, 0)
            };

            var txt = new TextBox
            {
                Width = panelParams.ClientSize.Width - 20,
                PlaceholderText = param.Type,
                Tag = param
            };

            panelParams.Controls.Add(lbl);
            panelParams.Controls.Add(txt);
            _dynamicParamControls.Add((lbl, txt));
        }

        // Reset result display
        txtContractResult.Text = string.Empty;
    }

    private object[] CollectParamValues()
    {
        var values = new List<object>();
        foreach (var (_, txt) in _dynamicParamControls)
        {
            var param = (AbiParam)txt.Tag!;
            var rawValue = txt.Text.Trim();

            // Basic type conversion
            object converted = param.Type switch
            {
                "uint256" or "uint128" or "uint64" or "uint32" or "uint16" or "uint8"
                    => !string.IsNullOrEmpty(rawValue) ? System.Numerics.BigInteger.Parse(rawValue) : System.Numerics.BigInteger.Zero,
                "int256" or "int128" or "int64" or "int32" or "int16" or "int8"
                    => !string.IsNullOrEmpty(rawValue) ? System.Numerics.BigInteger.Parse(rawValue) : System.Numerics.BigInteger.Zero,
                "bool" => bool.TryParse(rawValue, out var b) && b,
                "address" => rawValue,
                "bytes32" or "bytes" => rawValue,
                _ => rawValue
            };
            values.Add(converted);
        }
        return values.ToArray();
    }

    private async void BtnExecuteRead_Click(object? sender, EventArgs e)
    {
        if (_selectedContractFunction is null || _currentParsedAbi is null)
        {
            MessageBox.Show("Select a function first.", "Contract Read", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var address = txtContractAddress.Text.Trim();
        if (string.IsNullOrEmpty(address))
        {
            MessageBox.Show("Enter a contract address.", "Contract Read", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (cmbContractChain.SelectedItem is not ChainItem chain)
        {
            MessageBox.Show("Select a chain.", "Contract Read", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            SetStatus($"Calling {_selectedContractFunction.Name}...");
            btnExecuteRead.Enabled = false;
            txtContractResult.Text = "Executing...";

            var args = CollectParamValues();
            var contractService = _services.GetRequiredService<IContractService>();
            var result = await contractService.CallContractAsync(
                address, _currentAbiJson, _selectedContractFunction.Name, chain.ChainId, args);

            // Format the result
            var resultText = $"Method: {result.Method}\n";
            resultText += $"Contract: {result.ContractAddress}\n";
            resultText += $"Result Type: {result.ResultType}\n";
            resultText += $"─────────────────────────────────\n";

            if (result.Result is not null)
            {
                try
                {
                    resultText += JsonSerializer.Serialize(result.Result, new JsonSerializerOptions { WriteIndented = true });
                }
                catch
                {
                    resultText += result.Result.ToString();
                }
            }
            else
            {
                resultText += "(null)";
            }

            txtContractResult.Text = resultText;
            SetStatus($"Read {_selectedContractFunction.Name} completed.");
        }
        catch (Exception ex)
        {
            txtContractResult.Text = $"ERROR:\n{ex.Message}\n\n{ex.InnerException?.Message ?? ""}";
            SetStatus("Contract read failed.");
        }
        finally
        {
            btnExecuteRead.Enabled = true;
        }
    }

    private async void BtnExecuteWrite_Click(object? sender, EventArgs e)
    {
        if (_selectedContractFunction is null || _currentParsedAbi is null)
        {
            MessageBox.Show("Select a function first.", "Contract Write", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var address = txtContractAddress.Text.Trim();
        if (string.IsNullOrEmpty(address))
        {
            MessageBox.Show("Enter a contract address.", "Contract Write", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (cmbContractChain.SelectedItem is not ChainItem chain)
        {
            MessageBox.Show("Select a chain.", "Contract Write", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // Confirm before sending a write transaction
        if (MessageBox.Show(
                $"Send transaction to {_selectedContractFunction.Name} on chain {chain.ChainId}?\n\nThis will cost gas.",
                "Confirm Transaction", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        try
        {
            SetStatus($"Sending transaction {_selectedContractFunction.Name}...");
            btnExecuteWrite.Enabled = false;
            txtContractResult.Text = "Sending transaction...";

            var args = CollectParamValues();
            decimal ethValue = 0;
            if (_selectedContractFunction.StateMutability == "payable"
                && decimal.TryParse(txtEthValue.Text, out var parsedValue))
            {
                ethValue = parsedValue;
            }

            var contractService = _services.GetRequiredService<IContractService>();
            var result = await contractService.SendContractTransactionAsync(
                address, _currentAbiJson, _selectedContractFunction.Name, chain.ChainId, ethValue, args);

            var resultText = $"Transaction Hash: {result.TransactionHash}\n";
            resultText += $"Success: {result.Success}\n";
            resultText += $"Gas Used: {result.GasUsed:N0}\n";
            resultText += $"Chain: {result.ChainId}\n";
            resultText += $"Time: {result.Timestamp:yyyy-MM-dd HH:mm:ss}\n";
            if (!string.IsNullOrEmpty(result.ContractAddress))
                resultText += $"Contract Address: {result.ContractAddress}\n";

            txtContractResult.Text = resultText;

            // Refresh transaction history for this contract
            await LoadContractTxHistoryAsync();

            SetStatus($"Transaction {_selectedContractFunction.Name} completed.");
        }
        catch (Exception ex)
        {
            txtContractResult.Text = $"TRANSACTION ERROR:\n{ex.Message}\n\n{ex.InnerException?.Message ?? ""}";
            SetStatus("Contract write failed.");
        }
        finally
        {
            btnExecuteWrite.Enabled = true;
        }
    }

    private async void BtnLoadContract_Click(object? sender, EventArgs e)
    {
        if (cmbSavedContracts.SelectedItem is SavedContractItem saved)
        {
            txtContractAddress.Text = saved.Address;
            _currentAbiJson = saved.AbiJson;
            ParseAndDisplayAbi(saved.AbiJson);
            await LoadContractTxHistoryAsync();
            SetStatus($"Loaded contract: {saved.Name}");
        }
        else
        {
            MessageBox.Show("Select a saved contract from the dropdown.", "Load Contract",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private async void BtnSaveContract_Click(object? sender, EventArgs e)
    {
        var address = txtContractAddress.Text.Trim();
        if (string.IsNullOrEmpty(address) || string.IsNullOrEmpty(_currentAbiJson))
        {
            MessageBox.Show("Enter a contract address and load an ABI first.", "Save Contract",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (cmbContractChain.SelectedItem is not ChainItem chain)
        {
            MessageBox.Show("Select a chain.", "Save Contract", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var nameInput = ShowTextInputDialog("Save Contract", "Enter a name for this contract:");
        if (string.IsNullOrWhiteSpace(nameInput)) return;

        try
        {
            var repo = _services.GetRequiredService<SavedContractRepository>();
            await repo.InsertAsync(nameInput, address, chain.ChainId, _currentAbiJson);
            await LoadSavedContractsForSelectedChainAsync();
            SetStatus($"Contract \"{nameInput}\" saved.");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error saving contract: {ex.Message}", "Save Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void BtnDeleteContract_Click(object? sender, EventArgs e)
    {
        if (cmbSavedContracts.SelectedItem is not SavedContractItem saved)
        {
            MessageBox.Show("Select a saved contract to delete.", "Delete Contract",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (MessageBox.Show($"Delete saved contract \"{saved.Name}\"?", "Confirm Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        try
        {
            var repo = _services.GetRequiredService<SavedContractRepository>();
            await repo.DeleteAsync(saved.Id);
            await LoadSavedContractsForSelectedChainAsync();

            // Clear form
            txtContractAddress.Text = string.Empty;
            lstContractFunctions.Items.Clear();
            _currentParsedAbi = null;
            _currentAbiJson = string.Empty;

            SetStatus($"Contract \"{saved.Name}\" deleted.");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error deleting contract: {ex.Message}", "Delete Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task LoadContractTxHistoryAsync()
    {
        try
        {
            var address = txtContractAddress.Text.Trim();
            if (string.IsNullOrEmpty(address) || cmbContractChain.SelectedItem is not ChainItem chain)
            {
                dgvContractTxHistory.DataSource = null;
                return;
            }

            var txRepo = _services.GetRequiredService<TransactionRepository>();
            var transactions = await txRepo.GetByContractAsync(address, chain.ChainId, 50);

            dgvContractTxHistory.DataSource = transactions.Select(t => new
            {
                Hash = t.TransactionHash.Length > 14
                    ? t.TransactionHash[..6] + "..." + t.TransactionHash[^6..]
                    : t.TransactionHash,
                t.Method,
                Value = t.Value.ToString("N8"),
                t.GasUsed,
                Success = t.Success ? "Yes" : "No",
                Time = t.Timestamp.ToString("yyyy-MM-dd HH:mm")
            }).ToList();
        }
        catch (Exception ex)
        {
            SetStatus($"Error loading contract history: {ex.Message}");
        }
    }

    private record SavedContractItem(int Id, string Name, string Address, string AbiJson)
    {
        public override string ToString() => $"{Name} ({Address[..Math.Min(10, Address.Length)]}...)";
    }

    // ════════════════════════════════════════════════════════════════════
    //  SETTINGS
    // ════════════════════════════════════════════════════════════════════

    private async void BtnSaveSettings_Click(object? sender, EventArgs e)
    {
        try
        {
            SetStatus("Saving settings...");
            var repo = _services.GetRequiredService<AppConfigRepository>();

            // Save active wallet
            if (cmbActiveWalletSetting.SelectedItem is WalletItem wi && wi.Id.HasValue)
            {
                var walletService = _services.GetRequiredService<IWalletService>();
                await walletService.SetActiveWalletAsync(wi.Id.Value);
            }

            var defaultNetwork = cmbDefaultNet.SelectedItem?.ToString() ?? "";
            await repo.SetAsync("SqlConnectionString", txtSqlConn.Text);
            await repo.SetAsync("DefaultNetwork", defaultNetwork);
            await repo.SetAsync("ProjectScanRoot", txtScanRoot.Text);

            // Update in-memory settings so dashboard reads the new values
            _settings.DefaultNetwork = defaultNetwork;
            _settings.SqlConnectionString = txtSqlConn.Text;
            _settings.ProjectScanRoot = txtScanRoot.Text;

            await LoadWalletsAsync(); // refresh Wallets grid with new active marker
            await LoadDashboardAsync();

            MessageBox.Show(
                "Settings saved. Some changes may require an application restart to take effect.",
                "Settings Saved",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            SetStatus("Settings saved.");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error saving settings: {ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Error saving settings.");
        }
    }

    private async void CmbDefaultNet_SelectedIndexChanged(object? sender, EventArgs e)
    {
        var selected = cmbDefaultNet.SelectedItem?.ToString() ?? "";
        if (!string.IsNullOrEmpty(selected) && selected != _settings.DefaultNetwork)
        {
            _settings.DefaultNetwork = selected;
            var repo = _services.GetRequiredService<AppConfigRepository>();
            await repo.SetAsync("DefaultNetwork", selected);
            await LoadDashboardAsync();
        }
    }

    private void BtnBrowseScanRoot_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select project scan root directory",
            ShowNewFolderButton = true,
            UseDescriptionForTitle = true,
            InitialDirectory = txtScanRoot.Text
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            txtScanRoot.Text = dialog.SelectedPath;
        }
    }

    // ════════════════════════════════════════════════════════════════════
    //  HELPERS
    // ════════════════════════════════════════════════════════════════════

    private void SetStatus(string message)
    {
        if (InvokeRequired)
        {
            Invoke(() => SetStatus(message));
            return;
        }
        statusLabel.Text = message;
    }

    private string? ShowTextInputDialog(string title, string prompt)
    {
        using var dlg = new Form
        {
            Text = title,
            Size = new Size(400, 160),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };

        var lbl = new Label { Text = prompt, Location = new Point(15, 15), AutoSize = true };
        var txt = new TextBox { Location = new Point(15, 40), Size = new Size(350, 25) };
        var btnOk = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(210, 80), Size = new Size(75, 30) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(290, 80), Size = new Size(75, 30) };
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancel;

        dlg.Controls.AddRange(new Control[] { lbl, txt, btnOk, btnCancel });

        return dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(txt.Text)
            ? txt.Text.Trim()
            : null;
    }

    private async void btnCreateWallet_Click(object sender, EventArgs e)
    {
        using var dlg = new Form
        {
            Text = "Create New Wallet",
            Size = new Size(420, 200),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };

        var lblName = new Label { Text = "Wallet Name:", Location = new Point(15, 20), AutoSize = true };
        var txtName = new TextBox { Location = new Point(120, 17), Size = new Size(260, 25) };
        var lblPwd = new Label { Text = "Password:", Location = new Point(15, 55), AutoSize = true };
        var txtPwd = new TextBox { Location = new Point(120, 52), Size = new Size(260, 25), UseSystemPasswordChar = true, PlaceholderText = "(optional — uses default)" };
        var btnOk = new Button { Text = "Create", DialogResult = DialogResult.OK, Location = new Point(220, 110), Size = new Size(75, 30) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(305, 110), Size = new Size(75, 30) };
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancel;
        dlg.Controls.AddRange(new Control[] { lblName, txtName, lblPwd, txtPwd, btnOk, btnCancel });

        if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(txtName.Text))
            return;

        try
        {
            SetStatus("Creating wallet...");
            var walletService = _services.GetRequiredService<IWalletService>();
            var password = string.IsNullOrWhiteSpace(txtPwd.Text) ? null : txtPwd.Text;
            var wallet = await walletService.CreateWalletAsync(txtName.Text.Trim(), password);

            await LoadWalletsAsync();
            SetStatus($"Created wallet: {wallet.Name} ({wallet.Address})");
            MessageBox.Show(
                $"Wallet created successfully!\n\nName: {wallet.Name}\nAddress: {wallet.Address}",
                "Wallet Created",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error creating wallet:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Error");
        }
    }

    private async void btnImportWallet_Click(object sender, EventArgs e)
    {
        using var dlg = new Form
        {
            Text = "Import Wallet",
            Size = new Size(500, 240),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };

        var lblName = new Label { Text = "Wallet Name:", Location = new Point(15, 20), AutoSize = true };
        var txtName = new TextBox { Location = new Point(120, 17), Size = new Size(340, 25) };
        var lblKey = new Label { Text = "Private Key:", Location = new Point(15, 55), AutoSize = true };
        var txtKey = new TextBox { Location = new Point(120, 52), Size = new Size(340, 25), UseSystemPasswordChar = true, PlaceholderText = "0x..." };
        var lblPwd = new Label { Text = "Password:", Location = new Point(15, 90), AutoSize = true };
        var txtPwd = new TextBox { Location = new Point(120, 87), Size = new Size(340, 25), UseSystemPasswordChar = true, PlaceholderText = "(optional — uses default)" };
        var btnOk = new Button { Text = "Import", DialogResult = DialogResult.OK, Location = new Point(300, 145), Size = new Size(75, 30) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(385, 145), Size = new Size(75, 30) };
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancel;
        dlg.Controls.AddRange(new Control[] { lblName, txtName, lblKey, txtKey, lblPwd, txtPwd, btnOk, btnCancel });

        if (dlg.ShowDialog(this) != DialogResult.OK
            || string.IsNullOrWhiteSpace(txtName.Text)
            || string.IsNullOrWhiteSpace(txtKey.Text))
            return;

        try
        {
            SetStatus("Importing wallet...");
            var walletService = _services.GetRequiredService<IWalletService>();
            var password = string.IsNullOrWhiteSpace(txtPwd.Text) ? null : txtPwd.Text;
            var wallet = await walletService.ImportWalletAsync(txtName.Text.Trim(), txtKey.Text.Trim(), password);

            await LoadWalletsAsync();
            SetStatus($"Imported wallet: {wallet.Name} ({wallet.Address})");
            MessageBox.Show(
                $"Wallet imported successfully!\n\nName: {wallet.Name}\nAddress: {wallet.Address}",
                "Wallet Imported",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (ArgumentException ex)
        {
            MessageBox.Show($"Invalid private key:\n\n{ex.Message}", "Import Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            SetStatus("Error");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error importing wallet:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Error");
        }
    }

    private async void btnGetBalance_Click(object sender, EventArgs e)
    {
        if (dgvWallets.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a wallet first.", "Get Balance", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var address = dgvWallets.SelectedRows[0].Cells["Address"].Value?.ToString();
        if (string.IsNullOrEmpty(address)) return;

        // Let user pick a chain
        using var dlg = new Form
        {
            Text = "Select Network",
            Size = new Size(350, 150),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };

        var lblChain = new Label { Text = "Network:", Location = new Point(15, 20), AutoSize = true };
        var cmbChain = new ComboBox { Location = new Point(100, 17), Size = new Size(220, 25), DropDownStyle = ComboBoxStyle.DropDownList };
        foreach (var net in _cachedNetworks.Where(n => n.IsEnabled))
            cmbChain.Items.Add(new ChainItem(net.Name, net.ChainId));
        if (cmbChain.Items.Count > 0) cmbChain.SelectedIndex = 0;

        var btnOk = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(160, 65), Size = new Size(75, 30) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(245, 65), Size = new Size(75, 30) };
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancel;
        dlg.Controls.AddRange(new Control[] { lblChain, cmbChain, btnOk, btnCancel });

        if (dlg.ShowDialog(this) != DialogResult.OK || cmbChain.SelectedItem is not ChainItem chain)
            return;

        try
        {
            SetStatus($"Getting balance for {address} on {chain.Name}...");
            var walletService = _services.GetRequiredService<IWalletService>();
            var balance = await walletService.GetBalanceAsync(address, chain.ChainId);

            MessageBox.Show(
                $"Balance on {chain.Name} (Chain {chain.ChainId})\n\n" +
                $"ETH:  {balance.EthBalance:N8}\n" +
                $"LINK: {balance.LinkBalance:N4}",
                $"Balance — {address[..8]}...",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            SetStatus("Ready");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error getting balance:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Error");
        }
    }

    private async void BtnSetActiveWallet_Click(object? sender, EventArgs e)
    {
        if (dgvWallets.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a wallet first.", "Set Active", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var walletId = (int)dgvWallets.SelectedRows[0].Cells["Id"].Value;
        var walletName = dgvWallets.SelectedRows[0].Cells["Name"].Value?.ToString() ?? "";

        try
        {
            var walletService = _services.GetRequiredService<IWalletService>();
            await walletService.SetActiveWalletAsync(walletId);
            await LoadWalletsAsync();
            await LoadNetworksAsync(); // refresh Settings tab wallet combo
            await LoadDashboardAsync();
            SetStatus($"Active wallet set to: {walletName}");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error setting active wallet:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void BtnDeleteWallet_Click(object? sender, EventArgs e)
    {
        if (dgvWallets.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a wallet first.", "Delete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var walletId = (int)dgvWallets.SelectedRows[0].Cells["Id"].Value;
        var walletName = dgvWallets.SelectedRows[0].Cells["Name"].Value?.ToString() ?? "";

        if (MessageBox.Show(
            $"Delete wallet \"{walletName}\"?\n\nThis will permanently remove the wallet and its encrypted private key.",
            "Confirm Delete",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            var repo = _services.GetRequiredService<WalletRepository>();
            await repo.DeleteAsync(walletId);
            await LoadWalletsAsync();
            SetStatus($"Deleted wallet: {walletName}");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error deleting wallet:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ════════════════════════════════════════════════════════════════════
    //  PROJECTS  –  Assign Wallet
    // ════════════════════════════════════════════════════════════════════

    private async void BtnAssignWallet_Click(object? sender, EventArgs e)
    {
        var projectId = GetSelectedProjectId();
        if (projectId < 0)
        {
            MessageBox.Show("Select a project first.", "Assign Wallet", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dlg = new Form
        {
            Text = "Assign Wallet to Project",
            Size = new Size(400, 160),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };

        var lblWallet = new Label { Text = "Wallet:", Location = new Point(15, 20), AutoSize = true };
        var cmbWallet = new ComboBox { Location = new Point(100, 17), Size = new Size(270, 25), DropDownStyle = ComboBoxStyle.DropDownList };

        cmbWallet.Items.Add(new WalletItem(null, "(None)"));
        var walletRepo = _services.GetRequiredService<WalletRepository>();
        var wallets = await walletRepo.GetAllAsync();
        foreach (var w in wallets)
            cmbWallet.Items.Add(new WalletItem(w.Id, $"{w.Name} ({w.Address[..8]}...)"));
        cmbWallet.SelectedIndex = 0;

        // Pre-select the current wallet if one is assigned
        var projRepo = _services.GetRequiredService<ProjectRepository>();
        var projects = await projRepo.GetAllWithIdAsync();
        var currentProject = projects.FirstOrDefault(p => p.Id == projectId);
        if (currentProject?.WalletId is int currentWalletId)
        {
            for (int i = 0; i < cmbWallet.Items.Count; i++)
            {
                if (cmbWallet.Items[i] is WalletItem wi && wi.Id == currentWalletId)
                {
                    cmbWallet.SelectedIndex = i;
                    break;
                }
            }
        }

        var btnOk = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(210, 70), Size = new Size(75, 30) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(295, 70), Size = new Size(75, 30) };
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancel;
        dlg.Controls.AddRange(new Control[] { lblWallet, cmbWallet, btnOk, btnCancel });

        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        var selectedWallet = cmbWallet.SelectedItem is WalletItem w2 ? w2.Id : null;

        try
        {
            await projRepo.SetWalletAsync(projectId, selectedWallet);
            await LoadProjectsAsync();
            SetStatus(selectedWallet.HasValue ? "Wallet assigned to project." : "Wallet unassigned from project.");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error assigning wallet:\n\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private record WalletItem(int? Id, string Display)
    {
        public override string ToString() => Display;
    }

    // ════════════════════════════════════════════════════════════════════
    //  SETUP WIZARD
    // ════════════════════════════════════════════════════════════════════

    private async void BtnSetupWizard_Click(object? sender, EventArgs e)
    {
        using var wizard = new SetupWizardForm(_services, _settings);
        if (wizard.ShowDialog(this) == DialogResult.OK)
        {
            await LoadProjectsAsync();
            await LoadVrfAsync();
            await LoadFuncSubsAsync();
            await LoadDashboardAsync();
            SetStatus("Project setup complete!");
        }
    }
}
