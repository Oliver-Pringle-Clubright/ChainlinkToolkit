using System.Text.Json;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Reads a project's chainlink.json manifest and provisions all required
/// VRF/Functions subscriptions, consumers, and funding across all specified chains.
/// All operations are idempotent — existing resources are detected and skipped.
/// </summary>
public class ProvisionService : IProvisionService
{
    private readonly IVrfService _vrfService;
    private readonly IFunctionsService _functionsService;
    private readonly IWalletService _walletService;
    private readonly ToolkitSettings _settings;
    private readonly ILogger<ProvisionService> _logger;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public ProvisionService(
        IVrfService vrfService,
        IFunctionsService functionsService,
        IWalletService walletService,
        IOptions<ToolkitSettings> settings,
        ILogger<ProvisionService> logger)
    {
        _vrfService = vrfService;
        _functionsService = functionsService;
        _walletService = walletService;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<ProjectManifest?> LoadManifestAsync(string projectPath)
    {
        var manifestPath = FindManifestPath(projectPath);
        if (manifestPath is null || !File.Exists(manifestPath))
            return null;

        var json = await File.ReadAllTextAsync(manifestPath);
        var manifest = JsonSerializer.Deserialize<ProjectManifest>(json, JsonOpts);
        if (manifest is not null)
            manifest.ProjectPath = projectPath;
        return manifest;
    }

    public async Task SaveManifestAsync(string projectPath, ProjectManifest manifest)
    {
        var manifestPath = Path.Combine(projectPath, "chainlink.json");
        manifest.ProjectPath = projectPath;
        var json = JsonSerializer.Serialize(manifest, JsonOpts);
        await File.WriteAllTextAsync(manifestPath, json);
        _logger.LogInformation("Saved chainlink.json to {Path}", manifestPath);
    }

    public async Task<ProvisionResult> ProvisionAsync(ProjectManifest manifest, CancellationToken ct = default)
    {
        var result = new ProvisionResult { ProjectName = manifest.ProjectName };

        var wallet = await _walletService.GetActiveWalletKeyAsync();
        var ownerAddress = wallet.Address;

        foreach (var (chainKey, chainManifest) in manifest.Chains)
        {
            ct.ThrowIfCancellationRequested();

            var (chainId, chainName) = ResolveChain(chainKey);
            if (chainId == 0)
            {
                result.Errors.Add($"Unknown chain: {chainKey}");
                continue;
            }

            // Collect what this chain needs — skip consumers with empty addresses
            var vrfConsumers = chainManifest.Contracts
                .Where(c => c.Needs.Contains("vrf", StringComparer.OrdinalIgnoreCase)
                            && !string.IsNullOrWhiteSpace(c.Address))
                .Select(c => c.Address)
                .ToList();

            var funcConsumers = chainManifest.Contracts
                .Where(c => c.Needs.Contains("functions", StringComparer.OrdinalIgnoreCase)
                            && !string.IsNullOrWhiteSpace(c.Address))
                .Select(c => c.Address)
                .ToList();

            var needsVrf = chainManifest.Contracts.Any(c => c.Needs.Contains("vrf", StringComparer.OrdinalIgnoreCase));
            var needsFunctions = chainManifest.Contracts.Any(c => c.Needs.Contains("functions", StringComparer.OrdinalIgnoreCase));

            // ── VRF ──
            if (needsVrf)
            {
                await ProvisionVrfAsync(chainId, chainName, ownerAddress, vrfConsumers,
                    manifest.Funding.MinLinkPerVrfSubscription, result, ct);
            }

            // ── Functions ──
            if (needsFunctions)
            {
                await ProvisionFunctionsAsync(chainId, chainName, ownerAddress, funcConsumers,
                    manifest.Funding.MinLinkPerFunctionsSubscription, result, ct);
            }
        }

        _logger.LogInformation("Provision complete for {Project}: {ActionCount} actions, {ErrorCount} errors",
            manifest.ProjectName, result.Actions.Count, result.Errors.Count);

        return result;
    }

    public async Task<ProjectHealthReport> CheckHealthAsync(ProjectManifest manifest, CancellationToken ct = default)
    {
        var report = new ProjectHealthReport { ProjectName = manifest.ProjectName };

        var wallet = await _walletService.GetActiveWalletKeyAsync();
        var ownerAddress = wallet.Address;

        foreach (var (chainKey, chainManifest) in manifest.Chains)
        {
            ct.ThrowIfCancellationRequested();

            var (chainId, chainName) = ResolveChain(chainKey);
            if (chainId == 0)
            {
                report.Issues.Add($"Unknown chain: {chainKey}");
                continue;
            }

            var chainHealth = new ChainHealthStatus { ChainId = chainId, ChainName = chainName };

            // Check reachability
            try
            {
                var vrfConsumers = chainManifest.Contracts
                    .Where(c => c.Needs.Contains("vrf", StringComparer.OrdinalIgnoreCase)
                                && !string.IsNullOrWhiteSpace(c.Address))
                    .Select(c => c.Address).ToList();
                var funcConsumers = chainManifest.Contracts
                    .Where(c => c.Needs.Contains("functions", StringComparer.OrdinalIgnoreCase)
                                && !string.IsNullOrWhiteSpace(c.Address))
                    .Select(c => c.Address).ToList();

                chainHealth.Reachable = true;

                // Check VRF subscriptions
                if (vrfConsumers.Count > 0)
                {
                    var vrfSubs = await _vrfService.DiscoverSubscriptionsByOwnerAsync(ownerAddress, chainId);
                    if (vrfSubs.Count == 0)
                    {
                        report.Issues.Add($"{chainName}: No VRF subscription found — needs provisioning");
                    }
                    foreach (var sub in vrfSubs)
                    {
                        var health = new SubscriptionHealth
                        {
                            SubscriptionId = sub.SubscriptionId,
                            LinkBalance = sub.LinkBalance,
                            MinRequired = manifest.Funding.MinLinkPerVrfSubscription,
                            Consumers = sub.Consumers,
                            MissingConsumers = vrfConsumers
                                .Where(c => !sub.Consumers.Contains(c, StringComparer.OrdinalIgnoreCase))
                                .ToList()
                        };
                        chainHealth.VrfSubscriptions.Add(health);

                        if (!health.Funded)
                            report.Issues.Add($"{chainName}: VRF sub #{sub.SubscriptionId} balance {sub.LinkBalance:N4} LINK below minimum {manifest.Funding.MinLinkPerVrfSubscription:N4}");
                        if (health.MissingConsumers.Count > 0)
                            report.Issues.Add($"{chainName}: VRF sub #{sub.SubscriptionId} missing {health.MissingConsumers.Count} consumer(s)");
                    }
                }

                // Check Functions subscriptions
                if (funcConsumers.Count > 0)
                {
                    var funcSubs = await _functionsService.DiscoverSubscriptionsByOwnerAsync(ownerAddress, chainId);
                    if (funcSubs.Count == 0)
                    {
                        report.Issues.Add($"{chainName}: No Functions subscription found — needs provisioning");
                    }
                    foreach (var sub in funcSubs)
                    {
                        var health = new SubscriptionHealth
                        {
                            SubscriptionId = sub.SubscriptionId.ToString(),
                            LinkBalance = sub.LinkBalance,
                            MinRequired = manifest.Funding.MinLinkPerFunctionsSubscription,
                            Consumers = sub.Consumers,
                            MissingConsumers = funcConsumers
                                .Where(c => !sub.Consumers.Contains(c, StringComparer.OrdinalIgnoreCase))
                                .ToList()
                        };
                        chainHealth.FunctionsSubscriptions.Add(health);

                        if (!health.Funded)
                            report.Issues.Add($"{chainName}: Functions sub #{sub.SubscriptionId} balance {sub.LinkBalance:N4} LINK below minimum {manifest.Funding.MinLinkPerFunctionsSubscription:N4}");
                        if (health.MissingConsumers.Count > 0)
                            report.Issues.Add($"{chainName}: Functions sub #{sub.SubscriptionId} missing {health.MissingConsumers.Count} consumer(s)");
                    }
                }
            }
            catch (Exception ex)
            {
                chainHealth.Reachable = false;
                report.Issues.Add($"{chainName}: Unreachable — {ex.Message}");
            }

            report.Chains.Add(chainHealth);
        }

        return report;
    }

    public async Task<ProvisionResult> TopUpAsync(ProjectManifest manifest, CancellationToken ct = default)
    {
        var result = new ProvisionResult { ProjectName = manifest.ProjectName };

        var wallet = await _walletService.GetActiveWalletKeyAsync();
        var ownerAddress = wallet.Address;

        foreach (var (chainKey, chainManifest) in manifest.Chains)
        {
            ct.ThrowIfCancellationRequested();

            var (chainId, chainName) = ResolveChain(chainKey);
            if (chainId == 0) continue;

            // Top up VRF
            try
            {
                var vrfSubs = await _vrfService.DiscoverSubscriptionsByOwnerAsync(ownerAddress, chainId);
                foreach (var sub in vrfSubs)
                {
                    if (sub.LinkBalance < manifest.Funding.MinLinkPerVrfSubscription)
                    {
                        var topUpAmount = manifest.Funding.MinLinkPerVrfSubscription - sub.LinkBalance;
                        var txResult = await _vrfService.FundSubscriptionAsync(sub.SubscriptionId, topUpAmount, chainId);
                        result.Actions.Add(new ProvisionAction
                        {
                            ChainId = chainId,
                            ChainName = chainName,
                            ActionType = "FundVrfSubscription",
                            Description = $"Topped up VRF sub #{sub.SubscriptionId} with {topUpAmount:N4} LINK",
                            Success = txResult.Success,
                            TransactionHash = txResult.TransactionHash
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"{chainName}: VRF top-up failed — {ex.Message}");
            }

            // Top up Functions
            try
            {
                var funcSubs = await _functionsService.DiscoverSubscriptionsByOwnerAsync(ownerAddress, chainId);
                foreach (var sub in funcSubs)
                {
                    if (sub.LinkBalance < manifest.Funding.MinLinkPerFunctionsSubscription)
                    {
                        var topUpAmount = manifest.Funding.MinLinkPerFunctionsSubscription - sub.LinkBalance;
                        var txResult = await _functionsService.FundSubscriptionAsync(sub.SubscriptionId, topUpAmount, chainId);
                        result.Actions.Add(new ProvisionAction
                        {
                            ChainId = chainId,
                            ChainName = chainName,
                            ActionType = "FundFunctionsSubscription",
                            Description = $"Topped up Functions sub #{sub.SubscriptionId} with {topUpAmount:N4} LINK",
                            Success = txResult.Success,
                            TransactionHash = txResult.TransactionHash
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"{chainName}: Functions top-up failed — {ex.Message}");
            }
        }

        return result;
    }

    public Task<ProjectManifest> GenerateManifestAsync(string projectPath, CancellationToken ct = default)
    {
        var manifest = new ProjectManifest
        {
            ProjectName = Path.GetFileName(projectPath),
            ProjectPath = projectPath
        };

        // Scan for Solidity contracts referencing Chainlink
        ScanForContracts(projectPath, manifest);

        // Scan for deployment artifacts (broadcast/, deployments/, .env)
        ScanForDeployments(projectPath, manifest);

        return Task.FromResult(manifest);
    }

    // ── Private helpers ──────────────────────────────────────────────

    private async Task ProvisionVrfAsync(int chainId, string chainName, string ownerAddress,
        List<string> requiredConsumers, decimal minFunding, ProvisionResult result, CancellationToken ct)
    {
        try
        {
            // Find existing VRF subscriptions on this chain
            var existing = await _vrfService.DiscoverSubscriptionsByOwnerAsync(ownerAddress, chainId);
            VrfSubscriptionInfo sub;

            if (existing.Count > 0)
            {
                sub = existing[0]; // Use first existing subscription
                _logger.LogInformation("Found existing VRF sub #{SubId} on {Chain}", sub.SubscriptionId, chainName);
            }
            else
            {
                // Create new subscription
                var subId = await _vrfService.CreateSubscriptionAsync(chainId);
                result.Actions.Add(new ProvisionAction
                {
                    ChainId = chainId, ChainName = chainName,
                    ActionType = "CreateVrfSubscription",
                    Description = $"Created VRF subscription #{subId}",
                    Success = true
                });

                sub = await _vrfService.GetSubscriptionAsync(subId, chainId);
            }

            // Add missing consumers
            foreach (var consumerAddr in requiredConsumers)
            {
                ct.ThrowIfCancellationRequested();
                if (sub.Consumers.Any(c => c.Equals(consumerAddr, StringComparison.OrdinalIgnoreCase)))
                    continue;

                try
                {
                    var txResult = await _vrfService.AddConsumerAsync(sub.SubscriptionId, consumerAddr, chainId);
                    result.Actions.Add(new ProvisionAction
                    {
                        ChainId = chainId, ChainName = chainName,
                        ActionType = "AddVrfConsumer",
                        Description = $"Added consumer {consumerAddr[..10]}... to VRF sub #{sub.SubscriptionId}",
                        Success = txResult.Success,
                        TransactionHash = txResult.TransactionHash
                    });
                }
                catch (Exception ex)
                {
                    result.Actions.Add(new ProvisionAction
                    {
                        ChainId = chainId, ChainName = chainName,
                        ActionType = "AddVrfConsumer",
                        Description = $"Failed to add consumer {consumerAddr[..10]}...",
                        Success = false, Error = ex.Message
                    });
                    result.Errors.Add($"{chainName}: Failed to add VRF consumer {consumerAddr} — {ex.Message}");
                }
            }

            // Fund if below minimum
            // Re-query to get fresh balance after consumer adds
            sub = await _vrfService.GetSubscriptionAsync(sub.SubscriptionId, chainId);
            if (sub.LinkBalance < minFunding)
            {
                var fundAmount = minFunding - sub.LinkBalance;
                try
                {
                    var txResult = await _vrfService.FundSubscriptionAsync(sub.SubscriptionId, fundAmount, chainId);
                    result.Actions.Add(new ProvisionAction
                    {
                        ChainId = chainId, ChainName = chainName,
                        ActionType = "FundVrfSubscription",
                        Description = $"Funded VRF sub #{sub.SubscriptionId} with {fundAmount:N4} LINK (balance was {sub.LinkBalance:N4})",
                        Success = txResult.Success,
                        TransactionHash = txResult.TransactionHash
                    });
                }
                catch (Exception ex)
                {
                    result.Errors.Add($"{chainName}: Failed to fund VRF sub #{sub.SubscriptionId} — {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add($"{chainName}: VRF provisioning failed — {ex.Message}");
        }
    }

    private async Task ProvisionFunctionsAsync(int chainId, string chainName, string ownerAddress,
        List<string> requiredConsumers, decimal minFunding, ProvisionResult result, CancellationToken ct)
    {
        try
        {
            var existing = await _functionsService.DiscoverSubscriptionsByOwnerAsync(ownerAddress, chainId);
            FunctionsSubscriptionInfo sub;

            if (existing.Count > 0)
            {
                sub = existing[0];
                _logger.LogInformation("Found existing Functions sub #{SubId} on {Chain}", sub.SubscriptionId, chainName);
            }
            else
            {
                var subId = await _functionsService.CreateSubscriptionAsync(chainId);
                result.Actions.Add(new ProvisionAction
                {
                    ChainId = chainId, ChainName = chainName,
                    ActionType = "CreateFunctionsSubscription",
                    Description = $"Created Functions subscription #{subId}",
                    Success = true
                });

                sub = await _functionsService.GetSubscriptionAsync(subId, chainId);
            }

            // Add missing consumers
            foreach (var consumerAddr in requiredConsumers)
            {
                ct.ThrowIfCancellationRequested();
                if (sub.Consumers.Any(c => c.Equals(consumerAddr, StringComparison.OrdinalIgnoreCase)))
                    continue;

                try
                {
                    var txResult = await _functionsService.AddConsumerAsync(sub.SubscriptionId, consumerAddr, chainId);
                    result.Actions.Add(new ProvisionAction
                    {
                        ChainId = chainId, ChainName = chainName,
                        ActionType = "AddFunctionsConsumer",
                        Description = $"Added consumer {consumerAddr[..10]}... to Functions sub #{sub.SubscriptionId}",
                        Success = txResult.Success,
                        TransactionHash = txResult.TransactionHash
                    });
                }
                catch (Exception ex)
                {
                    result.Actions.Add(new ProvisionAction
                    {
                        ChainId = chainId, ChainName = chainName,
                        ActionType = "AddFunctionsConsumer",
                        Description = $"Failed to add consumer {consumerAddr[..10]}...",
                        Success = false, Error = ex.Message
                    });
                    result.Errors.Add($"{chainName}: Failed to add Functions consumer {consumerAddr} — {ex.Message}");
                }
            }

            // Fund if below minimum
            sub = await _functionsService.GetSubscriptionAsync(sub.SubscriptionId, chainId);
            if (sub.LinkBalance < minFunding)
            {
                var fundAmount = minFunding - sub.LinkBalance;
                try
                {
                    var txResult = await _functionsService.FundSubscriptionAsync(sub.SubscriptionId, fundAmount, chainId);
                    result.Actions.Add(new ProvisionAction
                    {
                        ChainId = chainId, ChainName = chainName,
                        ActionType = "FundFunctionsSubscription",
                        Description = $"Funded Functions sub #{sub.SubscriptionId} with {fundAmount:N4} LINK (balance was {sub.LinkBalance:N4})",
                        Success = txResult.Success,
                        TransactionHash = txResult.TransactionHash
                    });
                }
                catch (Exception ex)
                {
                    result.Errors.Add($"{chainName}: Failed to fund Functions sub #{sub.SubscriptionId} — {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add($"{chainName}: Functions provisioning failed — {ex.Message}");
        }
    }

    /// <summary>
    /// Resolves a chain key to (chainId, chainName). Accepts numeric IDs or network names.
    /// </summary>
    private (int ChainId, string ChainName) ResolveChain(string chainKey)
    {
        // Try numeric chain ID first
        if (int.TryParse(chainKey, out var numericId))
        {
            var cfg = _settings.Networks.Values.FirstOrDefault(n => n.ChainId == numericId);
            return (numericId, cfg?.Name ?? $"Chain {numericId}");
        }

        // Try exact match on network key (e.g. "ethereum-sepolia")
        if (_settings.Networks.TryGetValue(chainKey, out var netConfig))
            return (netConfig.ChainId, netConfig.Name);

        // Try case-insensitive match on network Name
        var byName = _settings.Networks.Values
            .FirstOrDefault(n => n.Name.Equals(chainKey, StringComparison.OrdinalIgnoreCase));
        if (byName is not null)
            return (byName.ChainId, byName.Name);

        return (0, chainKey);
    }

    private static string? FindManifestPath(string projectPath)
    {
        var direct = Path.Combine(projectPath, "chainlink.json");
        if (File.Exists(direct)) return direct;

        // Check one level up (for mono-repo structures)
        var parent = Directory.GetParent(projectPath)?.FullName;
        if (parent is not null)
        {
            var parentManifest = Path.Combine(parent, "chainlink.json");
            if (File.Exists(parentManifest)) return parentManifest;
        }

        return direct; // Return expected path even if it doesn't exist
    }

    private static void ScanForContracts(string projectPath, ProjectManifest manifest)
    {
        var solFiles = new List<string>();
        try
        {
            // Look for Solidity files
            foreach (var dir in new[] { "contracts", "src", "." })
            {
                var searchDir = Path.Combine(projectPath, dir);
                if (Directory.Exists(searchDir))
                {
                    solFiles.AddRange(Directory.GetFiles(searchDir, "*.sol", SearchOption.AllDirectories));
                }
            }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[ProvisionService] Failed to scan for Solidity contract files: {ex.Message}"); }

        foreach (var solFile in solFiles)
        {
            try
            {
                var content = File.ReadAllText(solFile);
                var fileName = Path.GetFileNameWithoutExtension(solFile);

                var needs = new List<string>();
                if (content.Contains("VRFConsumerBase", StringComparison.OrdinalIgnoreCase) ||
                    content.Contains("VRFCoordinatorV2", StringComparison.OrdinalIgnoreCase) ||
                    content.Contains("requestRandomWords", StringComparison.OrdinalIgnoreCase))
                    needs.Add("vrf");

                if (content.Contains("FunctionsClient", StringComparison.OrdinalIgnoreCase) ||
                    content.Contains("FunctionsRequest", StringComparison.OrdinalIgnoreCase) ||
                    content.Contains("sendRequest", StringComparison.OrdinalIgnoreCase) &&
                    content.Contains("Functions", StringComparison.OrdinalIgnoreCase))
                    needs.Add("functions");

                if (needs.Count > 0)
                {
                    // We found a contract that needs Chainlink services but don't know the deployed address yet
                    // The user will need to fill in the address after deployment
                    _AddContractToAllChains(manifest, fileName, needs);
                }
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[ProvisionService] Failed to parse Solidity file for Chainlink references: {ex.Message}"); }
        }
    }

    private static void _AddContractToAllChains(ProjectManifest manifest, string contractName, List<string> needs)
    {
        // If no chains defined yet, add a placeholder entry
        if (manifest.Chains.Count == 0)
        {
            manifest.Chains["0"] = new ChainManifest();
        }

        foreach (var chain in manifest.Chains.Values)
        {
            if (!chain.Contracts.Any(c => c.Name == contractName))
            {
                chain.Contracts.Add(new ContractManifest
                {
                    Name = contractName,
                    Address = "0x_DEPLOY_ADDRESS_HERE",
                    Needs = needs
                });
            }
        }
    }

    private static void ScanForDeployments(string projectPath, ProjectManifest manifest)
    {
        // Check Foundry broadcast directory for deployed addresses
        var broadcastDir = Path.Combine(projectPath, "broadcast");
        if (!Directory.Exists(broadcastDir))
            broadcastDir = Path.Combine(projectPath, "contracts", "broadcast");
        if (!Directory.Exists(broadcastDir))
            return;

        try
        {
            var runFiles = Directory.GetFiles(broadcastDir, "run-latest.json", SearchOption.AllDirectories);
            foreach (var runFile in runFiles)
            {
                try
                {
                    var json = File.ReadAllText(runFile);
                    using var doc = System.Text.Json.JsonDocument.Parse(json);
                    var root = doc.RootElement;

                    if (!root.TryGetProperty("chain", out var chainProp))
                        continue;
                    var chainId = chainProp.GetInt32().ToString();

                    if (!manifest.Chains.ContainsKey(chainId))
                        manifest.Chains[chainId] = new ChainManifest();

                    if (root.TryGetProperty("transactions", out var txs))
                    {
                        foreach (var tx in txs.EnumerateArray())
                        {
                            if (tx.TryGetProperty("transactionType", out var txType) &&
                                txType.GetString() == "CREATE" &&
                                tx.TryGetProperty("contractName", out var nameProp) &&
                                tx.TryGetProperty("contractAddress", out var addrProp))
                            {
                                var name = nameProp.GetString() ?? "";
                                var addr = addrProp.GetString() ?? "";
                                if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(addr))
                                {
                                    var existing = manifest.Chains[chainId].Contracts
                                        .FirstOrDefault(c => c.Name == name);
                                    if (existing is not null)
                                    {
                                        existing.Address = addr;
                                    }
                                    else
                                    {
                                        manifest.Chains[chainId].Contracts.Add(new ContractManifest
                                        {
                                            Name = name,
                                            Address = addr,
                                            Needs = new List<string>() // Will be filled by ScanForContracts
                                        });
                                    }
                                }
                            }
                        }
                    }
                }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[ProvisionService] Failed to parse deployment broadcast file: {ex.Message}"); }
            }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[ProvisionService] Failed to scan deployment broadcast directory: {ex.Message}"); }
    }
}
