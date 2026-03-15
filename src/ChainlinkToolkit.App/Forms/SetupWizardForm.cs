using System.Text.Json;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace ChainlinkToolkit.App.Forms;

public class SetupWizardForm : Form
{
    private readonly IServiceProvider _services;
    private readonly ToolkitSettings _settings;

    private int _currentStep = 0;
    private const int TotalSteps = 4;

    // Step panels
    private readonly Panel[] _stepPanels = new Panel[TotalSteps];

    // Navigation buttons
    private readonly Button _btnBack;
    private readonly Button _btnNext;
    private readonly Button _btnFinish;
    private readonly Button _btnCancel;
    private readonly Label _lblStepTitle;

    // Step 1: Project info
    private readonly TextBox _txtProjectName;
    private readonly TextBox _txtProjectPath;
    private readonly Button _btnBrowse;

    // Step 2: Chain selection
    private readonly CheckedListBox _checkedListNetworks;

    // Step 3: Service selection
    private readonly CheckedListBox _checkedListServices;

    // Step 4: Review
    private readonly TextBox _txtReview;

    // Data collected
    private List<NetworkConfig> _enabledNetworks = new();
    private List<(string NetworkName, int ChainId)> _selectedChains = new();

    public SetupWizardForm(IServiceProvider services, ToolkitSettings settings)
    {
        _services = services;
        _settings = settings;

        Text = "Project Setup Wizard";
        Size = new Size(600, 500);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        // Step title
        _lblStepTitle = new Label
        {
            Font = new Font("Segoe UI", 14F, FontStyle.Bold),
            Location = new Point(15, 10),
            Size = new Size(560, 30),
            Text = "Step 1: Project Information"
        };
        Controls.Add(_lblStepTitle);

        // Create step panels
        for (int i = 0; i < TotalSteps; i++)
        {
            _stepPanels[i] = new Panel
            {
                Location = new Point(15, 45),
                Size = new Size(560, 350),
                Visible = i == 0
            };
            Controls.Add(_stepPanels[i]);
        }

        // ── Step 1: Project name + path ──────────────────────────────
        var lblName = new Label { Text = "Project Name:", Location = new Point(0, 15), AutoSize = true };
        _txtProjectName = new TextBox { Location = new Point(110, 12), Size = new Size(440, 25) };

        var lblPath = new Label { Text = "Project Path:", Location = new Point(0, 55), AutoSize = true };
        _txtProjectPath = new TextBox { Location = new Point(110, 52), Size = new Size(370, 25) };
        _btnBrowse = new Button { Text = "Browse...", Location = new Point(485, 50), Size = new Size(70, 27) };
        _btnBrowse.Click += BtnBrowse_Click;

        _stepPanels[0].Controls.AddRange(new Control[] { lblName, _txtProjectName, lblPath, _txtProjectPath, _btnBrowse });

        // ── Step 2: Chain selection ──────────────────────────────────
        var lblChains = new Label { Text = "Select the chains for this project:", Location = new Point(0, 5), AutoSize = true };
        _checkedListNetworks = new CheckedListBox
        {
            Location = new Point(0, 30),
            Size = new Size(550, 310),
            CheckOnClick = true
        };
        _stepPanels[1].Controls.AddRange(new Control[] { lblChains, _checkedListNetworks });

        // ── Step 3: Service selection per chain ──────────────────────
        var lblServices = new Label { Text = "Select Chainlink services to provision:", Location = new Point(0, 5), AutoSize = true };
        _checkedListServices = new CheckedListBox
        {
            Location = new Point(0, 30),
            Size = new Size(550, 310),
            CheckOnClick = true
        };
        _stepPanels[2].Controls.AddRange(new Control[] { lblServices, _checkedListServices });

        // ── Step 4: Review ───────────────────────────────────────────
        var lblReview = new Label { Text = "Review your project setup:", Location = new Point(0, 5), AutoSize = true };
        _txtReview = new TextBox
        {
            Location = new Point(0, 30),
            Size = new Size(550, 310),
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 9F)
        };
        _stepPanels[3].Controls.AddRange(new Control[] { lblReview, _txtReview });

        // ── Navigation buttons ───────────────────────────────────────
        _btnBack = new Button { Text = "< Back", Location = new Point(280, 410), Size = new Size(80, 32), Enabled = false };
        _btnNext = new Button { Text = "Next >", Location = new Point(365, 410), Size = new Size(80, 32) };
        _btnFinish = new Button { Text = "Finish", Location = new Point(365, 410), Size = new Size(80, 32), Visible = false };
        _btnCancel = new Button { Text = "Cancel", Location = new Point(450, 410), Size = new Size(80, 32), DialogResult = DialogResult.Cancel };

        _btnBack.Click += BtnBack_Click;
        _btnNext.Click += BtnNext_Click;
        _btnFinish.Click += BtnFinish_Click;

        Controls.AddRange(new Control[] { _btnBack, _btnNext, _btnFinish, _btnCancel });
        CancelButton = _btnCancel;

        // Populate networks on load
        Load += async (_, _) => await PopulateNetworksAsync();
    }

    private async Task PopulateNetworksAsync()
    {
        try
        {
            var networkRepo = _services.GetRequiredService<NetworkRepository>();
            var networks = await networkRepo.GetAllAsync();
            _enabledNetworks.Clear();
            _checkedListNetworks.Items.Clear();

            foreach (var net in networks.Where(n => n.IsEnabled))
            {
                NetworkConfig? cfg = null;
                if (net.ConfigJson is not null)
                {
                    try { cfg = JsonSerializer.Deserialize<NetworkConfig>(net.ConfigJson); }
                    catch { /* ignore */ }
                }

                var label = cfg?.IsTestnet == true
                    ? $"{net.Name} ({net.ChainId}) [Testnet]"
                    : $"{net.Name} ({net.ChainId})";

                _checkedListNetworks.Items.Add(label);

                _enabledNetworks.Add(cfg ?? new NetworkConfig
                {
                    Name = net.Name,
                    ChainId = net.ChainId,
                    RpcUrl = net.RpcUrl
                });
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading networks: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ShowStep(int step)
    {
        _currentStep = step;

        for (int i = 0; i < TotalSteps; i++)
            _stepPanels[i].Visible = i == step;

        _btnBack.Enabled = step > 0;
        _btnNext.Visible = step < TotalSteps - 1;
        _btnFinish.Visible = step == TotalSteps - 1;

        _lblStepTitle.Text = step switch
        {
            0 => "Step 1: Project Information",
            1 => "Step 2: Select Chains",
            2 => "Step 3: Select Services",
            3 => "Step 4: Review & Create",
            _ => ""
        };

        // Populate step-specific content on entry
        if (step == 2) PopulateServicesStep();
        if (step == 3) PopulateReviewStep();
    }

    private void PopulateServicesStep()
    {
        _selectedChains.Clear();
        _checkedListServices.Items.Clear();

        for (int i = 0; i < _checkedListNetworks.Items.Count; i++)
        {
            if (_checkedListNetworks.GetItemChecked(i))
            {
                var net = _enabledNetworks[i];
                _selectedChains.Add((net.Name, net.ChainId));

                _checkedListServices.Items.Add($"{net.Name} - VRF Subscription");
                _checkedListServices.Items.Add($"{net.Name} - Functions Subscription");
            }
        }

        // Check all by default
        for (int i = 0; i < _checkedListServices.Items.Count; i++)
            _checkedListServices.SetItemChecked(i, true);
    }

    private void PopulateReviewStep()
    {
        var projectName = _txtProjectName.Text.Trim();
        var projectPath = _txtProjectPath.Text.Trim();

        var review = $"Project Name: {projectName}\n";
        review += $"Project Path: {projectPath}\n\n";
        review += "Chains & Services:\n";

        int serviceIdx = 0;
        foreach (var (networkName, chainId) in _selectedChains)
        {
            review += $"\n  {networkName} (Chain {chainId}):\n";

            if (serviceIdx < _checkedListServices.Items.Count &&
                _checkedListServices.GetItemChecked(serviceIdx))
                review += $"    - VRF Subscription\n";
            serviceIdx++;

            if (serviceIdx < _checkedListServices.Items.Count &&
                _checkedListServices.GetItemChecked(serviceIdx))
                review += $"    - Functions Subscription\n";
            serviceIdx++;
        }

        _txtReview.Text = review;
    }

    private void BtnBrowse_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select project folder",
            ShowNewFolderButton = true,
            UseDescriptionForTitle = true
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
            _txtProjectPath.Text = dialog.SelectedPath;
    }

    private void BtnBack_Click(object? sender, EventArgs e)
    {
        if (_currentStep > 0)
            ShowStep(_currentStep - 1);
    }

    private void BtnNext_Click(object? sender, EventArgs e)
    {
        // Validate current step
        if (_currentStep == 0)
        {
            if (string.IsNullOrWhiteSpace(_txtProjectName.Text))
            {
                MessageBox.Show("Enter a project name.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(_txtProjectPath.Text))
            {
                MessageBox.Show("Enter or browse for a project path.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
        }
        else if (_currentStep == 1)
        {
            if (_checkedListNetworks.CheckedItems.Count == 0)
            {
                MessageBox.Show("Select at least one chain.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
        }

        if (_currentStep < TotalSteps - 1)
            ShowStep(_currentStep + 1);
    }

    private async void BtnFinish_Click(object? sender, EventArgs e)
    {
        var projectName = _txtProjectName.Text.Trim();
        var projectPath = _txtProjectPath.Text.Trim();

        try
        {
            _btnFinish.Enabled = false;
            _btnBack.Enabled = false;
            _btnCancel.Enabled = false;

            // Save project to DB
            var projectRepo = _services.GetRequiredService<ProjectRepository>();
            var servicesUsed = new List<string>();
            int serviceIdx = 0;
            foreach (var _ in _selectedChains)
            {
                if (serviceIdx < _checkedListServices.Items.Count &&
                    _checkedListServices.GetItemChecked(serviceIdx))
                    if (!servicesUsed.Contains("VRF")) servicesUsed.Add("VRF");
                serviceIdx++;

                if (serviceIdx < _checkedListServices.Items.Count &&
                    _checkedListServices.GetItemChecked(serviceIdx))
                    if (!servicesUsed.Contains("Functions")) servicesUsed.Add("Functions");
                serviceIdx++;
            }

            var servicesStr = servicesUsed.Count > 0 ? string.Join(",", servicesUsed) : null;
            await projectRepo.UpsertAsync(projectName, projectPath, "Custom", servicesStr);

            // Provision subscriptions
            var walletService = _services.GetRequiredService<IWalletService>();
            var activeWallet = await walletService.GetActiveWalletAsync();

            if (activeWallet != null)
            {
                serviceIdx = 0;
                foreach (var (networkName, chainId) in _selectedChains)
                {
                    bool createVrf = serviceIdx < _checkedListServices.Items.Count &&
                                     _checkedListServices.GetItemChecked(serviceIdx);
                    serviceIdx++;

                    bool createFunc = serviceIdx < _checkedListServices.Items.Count &&
                                      _checkedListServices.GetItemChecked(serviceIdx);
                    serviceIdx++;

                    if (createVrf)
                    {
                        try
                        {
                            var vrfService = _services.GetRequiredService<IVrfService>();
                            var vrfRepo = _services.GetRequiredService<VrfSubscriptionRepository>();
                            var subId = await vrfService.CreateSubscriptionAsync(chainId);
                            await vrfRepo.UpsertAsync(subId, activeWallet.Address, 0, chainId, null, $"{projectName} | {networkName}");
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"[ChainlinkToolkit] VRF provisioning failed on {networkName}: {ex.Message}");
                        }
                    }

                    if (createFunc)
                    {
                        try
                        {
                            var funcService = _services.GetRequiredService<IFunctionsService>();
                            var subRepo = _services.GetRequiredService<SubscriptionRepository>();
                            var subId = await funcService.CreateSubscriptionAsync(chainId);
                            await subRepo.UpsertAsync((long)subId, activeWallet.Address, 0, chainId, null, $"{projectName} | {networkName}");
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"[ChainlinkToolkit] Functions provisioning failed on {networkName}: {ex.Message}");
                        }
                    }
                }
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error during setup: {ex.Message}", "Setup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _btnFinish.Enabled = true;
            _btnBack.Enabled = true;
            _btnCancel.Enabled = true;
        }
    }
}
