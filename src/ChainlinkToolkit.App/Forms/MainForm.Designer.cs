namespace ChainlinkToolkit.App.Forms;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        tabControl = new TabControl();
        tabDashboard = new TabPage();
        lblDashboardTitle = new Label();
        lblDashboardStatus = new Label();
        panelDashboardStats = new Panel();
        lblActiveNetwork = new Label();
        lblActiveWallet = new Label();
        lblMcpStatus = new Label();
        lblAllWalletsHeader = new Label();
        panelSummaryCards = new Panel();
        panelTotalLink = new Panel();
        lblTotalLinkTitle = new Label();
        lblTotalLinkValue = new Label();
        lblTotalLinkTestnet = new Label();
        panelTotalEth = new Panel();
        lblTotalEthTitle = new Label();
        lblTotalEthValue = new Label();
        lblTotalEthTestnet = new Label();
        panelActiveSubs = new Panel();
        lblActiveSubsTitle = new Label();
        lblActiveSubsValue = new Label();
        panelChainsConnected = new Panel();
        lblChainsTitle = new Label();
        lblChainsValue = new Label();
        panelRecentTx = new Panel();
        lblRecentTxTitle = new Label();
        lblRecentTxValue = new Label();
        lblActiveWalletHeader = new Label();
        panelActiveWalletCards = new Panel();
        panelAwLink = new Panel();
        lblAwLinkTitle = new Label();
        lblAwLinkValue = new Label();
        panelAwEth = new Panel();
        lblAwEthTitle = new Label();
        lblAwEthValue = new Label();
        panelAwSubs = new Panel();
        lblAwSubsTitle = new Label();
        lblAwSubsValue = new Label();
        dgvCrossChain = new DataGridView();
        splitDashboardBottom = new SplitContainer();
        lblHealthHeader = new Label();
        lstSubscriptionHealth = new ListBox();
        lblActivityHeader = new Label();
        lstRecentActivity = new ListBox();
        btnRefreshDashboard = new Button();
        btnSyncEvents = new Button();
        lblRpcHealthHeader = new Label();
        dgvRpcHealth = new DataGridView();
        btnFundAllUnderThreshold = new Button();
        numFundingThreshold = new NumericUpDown();
        tabNetworks = new TabPage();
        dgvNetworks = new DataGridView();
        btnRefreshNetworks = new Button();
        btnAddNetwork = new Button();
        tabWallets = new TabPage();
        dgvWallets = new DataGridView();
        btnRefreshWallets = new Button();
        btnCreateWallet = new Button();
        btnImportWallet = new Button();
        btnGetBalance = new Button();
        btnSetActiveWallet = new Button();
        btnDeleteWallet = new Button();
        tabVrf = new TabPage();
        panelVrfFilter = new Panel();
        lblVrfFilter = new Label();
        cmbVrfFilter = new ComboBox();
        dgvVrf = new DataGridView();
        lblVrfConsumers = new Label();
        dgvVrfConsumers = new DataGridView();
        btnRefreshVrf = new Button();
        btnCreateVrfSub = new Button();
        btnFundVrfSub = new Button();
        btnWithdrawVrfSub = new Button();
        btnDeleteVrfSub = new Button();
        btnAddVrfConsumer = new Button();
        btnDeleteVrfConsumer = new Button();
        lblVrfRequestHistory = new Label();
        dgvVrfRequestHistory = new DataGridView();
        tabFuncSubs = new TabPage();
        panelFuncFilter = new Panel();
        lblFuncFilter = new Label();
        cmbFuncFilter = new ComboBox();
        dgvFuncSubs = new DataGridView();
        lblFuncSubConsumers = new Label();
        dgvFuncSubConsumers = new DataGridView();
        btnRefreshFuncSubs = new Button();
        btnCreateFuncSub = new Button();
        btnFundFuncSub = new Button();
        btnWithdrawFuncSub = new Button();
        btnDeleteFuncSub = new Button();
        btnAddFuncConsumer = new Button();
        btnDeleteFuncConsumer = new Button();
        lblFuncRequestHistory = new Label();
        dgvFuncRequestHistory = new DataGridView();
        tabCcip = new TabPage();
        dgvCcip = new DataGridView();
        btnRefreshCcip = new Button();
        btnSendCcipMessage = new Button();
        lblCcipLifecycleHeader = new Label();
        dgvCcipLifecycle = new DataGridView();
        btnRefreshCcipLifecycle = new Button();
        tabAutomation = new TabPage();
        dgvAutomation = new DataGridView();
        btnRefreshAutomation = new Button();
        btnRegisterUpkeep = new Button();
        btnUpkeepAnalytics = new Button();
        lblUpkeepAnalyticsHeader = new Label();
        dgvUpkeepExecutions = new DataGridView();
        tabTransactions = new TabPage();
        dgvTransactions = new DataGridView();
        btnRefreshTransactions = new Button();
        tabPriceFeeds = new TabPage();
        dgvPriceFeeds = new DataGridView();
        btnRefreshPriceFeeds = new Button();
        btnSnapshotPrices = new Button();
        cmbPriceFeedNetwork = new ComboBox();
        lblPriceFeedNetwork = new Label();
        tabProjects = new TabPage();
        splitProjectSubs = new SplitContainer();
        lblVrfSubsHeader = new Label();
        dgvProjectVrfSubs = new DataGridView();
        btnAddVrfLink = new Button();
        btnEditVrfLink = new Button();
        btnDeleteVrfLink = new Button();
        lblFuncSubsHeader = new Label();
        dgvProjectFuncSubs = new DataGridView();
        btnAddFuncLink = new Button();
        btnEditFuncLink = new Button();
        btnDeleteFuncLink = new Button();
        dgvProjects = new DataGridView();
        btnRefreshProjects = new Button();
        btnScanProjects = new Button();
        btnBuildProject = new Button();
        btnAddProject = new Button();
        btnAssignWallet = new Button();
        btnSetupWizard = new Button();
        tabContracts = new TabPage();
        lblContractChain = new Label();
        cmbContractChain = new ComboBox();
        lblSavedContracts = new Label();
        cmbSavedContracts = new ComboBox();
        btnLoadContract = new Button();
        btnSaveContract = new Button();
        btnDeleteContract = new Button();
        lblContractAddress = new Label();
        txtContractAddress = new TextBox();
        lblAbiLabel = new Label();
        cmbAbiPreset = new ComboBox();
        btnPasteAbi = new Button();
        lstContractFunctions = new ListBox();
        panelContractInteraction = new Panel();
        lblSelectedFunc = new Label();
        panelParams = new FlowLayoutPanel();
        lblEthValue = new Label();
        txtEthValue = new TextBox();
        btnExecuteRead = new Button();
        btnExecuteWrite = new Button();
        txtContractResult = new TextBox();
        lblContractTxHistoryHeader = new Label();
        dgvContractTxHistory = new DataGridView();
        tabTemplates = new TabPage();
        splitFuncMain = new SplitContainer();
        lblFuncTemplatesHeader = new Label();
        lstFuncTemplates = new ListBox();
        btnAddTemplate = new Button();
        btnEditTemplate = new Button();
        btnDeleteTemplate = new Button();
        btnDuplicateTemplate = new Button();
        txtFuncSource = new TextBox();
        lblFuncTemplateName = new Label();
        lblFuncTemplateDesc = new Label();
        lblFuncChain = new Label();
        cmbFuncChain = new ComboBox();
        lblFuncSubscription = new Label();
        cmbFuncSubscription = new ComboBox();
        lblFuncGasLimit = new Label();
        txtFuncGasLimit = new TextBox();
        btnExecuteFunc = new Button();
        lblFuncArgsLabel = new Label();
        txtFuncArgs = new TextBox();
        dgvFuncRequests = new DataGridView();
        btnRefreshFuncRequests = new Button();
        btnRefreshFunctions = new Button();
        btnSendFunctionsRequest = new Button();
        tabSettings = new TabPage();
        lblSettingsTitle = new Label();
        lblActiveWalletSetting = new Label();
        cmbActiveWalletSetting = new ComboBox();
        lblSqlConn = new Label();
        txtSqlConn = new TextBox();
        lblDefaultNet = new Label();
        cmbDefaultNet = new ComboBox();
        lblScanRoot = new Label();
        txtScanRoot = new TextBox();
        btnBrowseScanRoot = new Button();
        btnSaveSettings = new Button();
        statusStrip = new StatusStrip();
        statusLabel = new ToolStripStatusLabel();
        statusMcp = new ToolStripStatusLabel();
        tabControl.SuspendLayout();
        tabDashboard.SuspendLayout();
        panelDashboardStats.SuspendLayout();
        panelSummaryCards.SuspendLayout();
        panelTotalLink.SuspendLayout();
        panelTotalEth.SuspendLayout();
        panelActiveSubs.SuspendLayout();
        panelChainsConnected.SuspendLayout();
        panelRecentTx.SuspendLayout();
        panelActiveWalletCards.SuspendLayout();
        panelAwLink.SuspendLayout();
        panelAwEth.SuspendLayout();
        panelAwSubs.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)dgvCrossChain).BeginInit();
        ((System.ComponentModel.ISupportInitialize)dgvRpcHealth).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numFundingThreshold).BeginInit();
        ((System.ComponentModel.ISupportInitialize)splitDashboardBottom).BeginInit();
        splitDashboardBottom.Panel1.SuspendLayout();
        splitDashboardBottom.Panel2.SuspendLayout();
        splitDashboardBottom.SuspendLayout();
        tabNetworks.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)dgvNetworks).BeginInit();
        tabWallets.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)dgvWallets).BeginInit();
        tabVrf.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)dgvVrf).BeginInit();
        ((System.ComponentModel.ISupportInitialize)dgvVrfConsumers).BeginInit();
        ((System.ComponentModel.ISupportInitialize)dgvVrfRequestHistory).BeginInit();
        tabFuncSubs.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)dgvFuncSubs).BeginInit();
        ((System.ComponentModel.ISupportInitialize)dgvFuncSubConsumers).BeginInit();
        ((System.ComponentModel.ISupportInitialize)dgvFuncRequestHistory).BeginInit();
        tabCcip.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)dgvCcip).BeginInit();
        ((System.ComponentModel.ISupportInitialize)dgvCcipLifecycle).BeginInit();
        tabAutomation.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)dgvAutomation).BeginInit();
        ((System.ComponentModel.ISupportInitialize)dgvUpkeepExecutions).BeginInit();
        tabTransactions.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)dgvTransactions).BeginInit();
        tabPriceFeeds.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)dgvPriceFeeds).BeginInit();
        tabProjects.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)splitProjectSubs).BeginInit();
        splitProjectSubs.Panel1.SuspendLayout();
        splitProjectSubs.Panel2.SuspendLayout();
        splitProjectSubs.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)dgvProjectVrfSubs).BeginInit();
        ((System.ComponentModel.ISupportInitialize)dgvProjectFuncSubs).BeginInit();
        ((System.ComponentModel.ISupportInitialize)dgvProjects).BeginInit();
        tabContracts.SuspendLayout();
        panelContractInteraction.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)dgvContractTxHistory).BeginInit();
        tabTemplates.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)splitFuncMain).BeginInit();
        splitFuncMain.Panel1.SuspendLayout();
        splitFuncMain.Panel2.SuspendLayout();
        splitFuncMain.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)dgvFuncRequests).BeginInit();
        tabSettings.SuspendLayout();
        statusStrip.SuspendLayout();
        SuspendLayout();
        // 
        // tabControl
        // 
        tabControl.Controls.Add(tabDashboard);
        tabControl.Controls.Add(tabNetworks);
        tabControl.Controls.Add(tabWallets);
        tabControl.Controls.Add(tabVrf);
        tabControl.Controls.Add(tabFuncSubs);
        tabControl.Controls.Add(tabAutomation);
        tabControl.Controls.Add(tabCcip);
        tabControl.Controls.Add(tabTransactions);
        tabControl.Controls.Add(tabPriceFeeds);
        tabControl.Controls.Add(tabProjects);
        tabControl.Controls.Add(tabContracts);
        tabControl.Controls.Add(tabTemplates);
        tabControl.Controls.Add(tabSettings);
        tabControl.Dock = DockStyle.Fill;
        tabControl.Location = new Point(0, 0);
        tabControl.Name = "tabControl";
        tabControl.SelectedIndex = 0;
        tabControl.Size = new Size(1700, 776);
        tabControl.TabIndex = 0;
        // 
        // tabDashboard
        // 
        tabDashboard.AutoScroll = true;
        tabDashboard.Controls.Add(lblDashboardTitle);
        tabDashboard.Controls.Add(lblDashboardStatus);
        tabDashboard.Controls.Add(panelDashboardStats);
        tabDashboard.Controls.Add(lblRpcHealthHeader);
        tabDashboard.Controls.Add(dgvRpcHealth);
        tabDashboard.Controls.Add(btnRefreshDashboard);
        tabDashboard.Controls.Add(btnSyncEvents);
        tabDashboard.Controls.Add(btnFundAllUnderThreshold);
        tabDashboard.Controls.Add(numFundingThreshold);
        tabDashboard.Location = new Point(4, 24);
        tabDashboard.Name = "tabDashboard";
        tabDashboard.Padding = new Padding(12);
        tabDashboard.Size = new Size(1692, 748);
        tabDashboard.TabIndex = 0;
        tabDashboard.Text = "Dashboard";
        // 
        // lblDashboardTitle
        // 
        lblDashboardTitle.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        lblDashboardTitle.Location = new Point(15, 15);
        lblDashboardTitle.Name = "lblDashboardTitle";
        lblDashboardTitle.Size = new Size(500, 40);
        lblDashboardTitle.TabIndex = 0;
        lblDashboardTitle.Text = "Chainlink Toolkit Dashboard";
        // 
        // lblDashboardStatus
        // 
        lblDashboardStatus.Location = new Point(15, 60);
        lblDashboardStatus.Name = "lblDashboardStatus";
        lblDashboardStatus.Size = new Size(600, 20);
        lblDashboardStatus.TabIndex = 1;
        lblDashboardStatus.Text = "Initializing...";
        // 
        // panelDashboardStats
        // 
        panelDashboardStats.BorderStyle = BorderStyle.FixedSingle;
        panelDashboardStats.Controls.Add(lblActiveNetwork);
        panelDashboardStats.Controls.Add(lblActiveWallet);
        panelDashboardStats.Controls.Add(lblMcpStatus);
        panelDashboardStats.Controls.Add(lblAllWalletsHeader);
        panelDashboardStats.Controls.Add(panelSummaryCards);
        panelDashboardStats.Controls.Add(lblActiveWalletHeader);
        panelDashboardStats.Controls.Add(panelActiveWalletCards);
        panelDashboardStats.Controls.Add(dgvCrossChain);
        panelDashboardStats.Controls.Add(splitDashboardBottom);
        panelDashboardStats.Location = new Point(15, 90);
        panelDashboardStats.Name = "panelDashboardStats";
        panelDashboardStats.Size = new Size(1640, 580);
        panelDashboardStats.TabIndex = 2;
        // 
        // lblActiveNetwork
        // 
        lblActiveNetwork.Font = new Font("Segoe UI", 11F);
        lblActiveNetwork.Location = new Point(20, 10);
        lblActiveNetwork.Name = "lblActiveNetwork";
        lblActiveNetwork.Size = new Size(500, 25);
        lblActiveNetwork.TabIndex = 0;
        lblActiveNetwork.Text = "Active Network: (none)";
        // 
        // lblActiveWallet
        // 
        lblActiveWallet.Font = new Font("Segoe UI", 11F);
        lblActiveWallet.Location = new Point(20, 30);
        lblActiveWallet.Name = "lblActiveWallet";
        lblActiveWallet.Size = new Size(500, 25);
        lblActiveWallet.TabIndex = 1;
        lblActiveWallet.Text = "Active Wallet: (none)";
        // 
        // lblMcpStatus
        // 
        lblMcpStatus.Font = new Font("Segoe UI", 11F);
        lblMcpStatus.Location = new Point(20, 50);
        lblMcpStatus.Name = "lblMcpStatus";
        lblMcpStatus.Size = new Size(500, 25);
        lblMcpStatus.TabIndex = 2;
        lblMcpStatus.Text = "MCP Server: Running on stdio";
        // 
        // lblAllWalletsHeader
        // 
        lblAllWalletsHeader.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblAllWalletsHeader.ForeColor = SystemColors.GrayText;
        lblAllWalletsHeader.Location = new Point(12, 75);
        lblAllWalletsHeader.Name = "lblAllWalletsHeader";
        lblAllWalletsHeader.Size = new Size(200, 18);
        lblAllWalletsHeader.TabIndex = 3;
        lblAllWalletsHeader.Text = "All Wallets";
        // 
        // panelSummaryCards
        // 
        panelSummaryCards.Controls.Add(panelTotalLink);
        panelSummaryCards.Controls.Add(panelTotalEth);
        panelSummaryCards.Controls.Add(panelActiveSubs);
        panelSummaryCards.Controls.Add(panelChainsConnected);
        panelSummaryCards.Controls.Add(panelRecentTx);
        panelSummaryCards.Location = new Point(10, 93);
        panelSummaryCards.Name = "panelSummaryCards";
        panelSummaryCards.Size = new Size(1620, 80);
        panelSummaryCards.TabIndex = 3;
        // 
        // panelTotalLink
        // 
        panelTotalLink.BorderStyle = BorderStyle.FixedSingle;
        panelTotalLink.Controls.Add(lblTotalLinkTitle);
        panelTotalLink.Controls.Add(lblTotalLinkValue);
        panelTotalLink.Controls.Add(lblTotalLinkTestnet);
        panelTotalLink.Location = new Point(0, 5);
        panelTotalLink.Name = "panelTotalLink";
        panelTotalLink.Size = new Size(370, 72);
        panelTotalLink.TabIndex = 0;
        // 
        // lblTotalLinkTitle
        // 
        lblTotalLinkTitle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        lblTotalLinkTitle.ForeColor = SystemColors.GrayText;
        lblTotalLinkTitle.Location = new Point(10, 5);
        lblTotalLinkTitle.Name = "lblTotalLinkTitle";
        lblTotalLinkTitle.Size = new Size(350, 16);
        lblTotalLinkTitle.TabIndex = 0;
        lblTotalLinkTitle.Text = "TOTAL LINK";
        // 
        // lblTotalLinkValue
        // 
        lblTotalLinkValue.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        lblTotalLinkValue.Location = new Point(10, 22);
        lblTotalLinkValue.Name = "lblTotalLinkValue";
        lblTotalLinkValue.Size = new Size(350, 22);
        lblTotalLinkValue.TabIndex = 1;
        lblTotalLinkValue.Text = "Mainnet: 0.0000";
        // 
        // lblTotalLinkTestnet
        // 
        lblTotalLinkTestnet.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        lblTotalLinkTestnet.Location = new Point(10, 46);
        lblTotalLinkTestnet.Name = "lblTotalLinkTestnet";
        lblTotalLinkTestnet.Size = new Size(350, 22);
        lblTotalLinkTestnet.TabIndex = 2;
        lblTotalLinkTestnet.Text = "Testnet: 0.0000";
        // 
        // panelTotalEth
        // 
        panelTotalEth.BorderStyle = BorderStyle.FixedSingle;
        panelTotalEth.Controls.Add(lblTotalEthTitle);
        panelTotalEth.Controls.Add(lblTotalEthValue);
        panelTotalEth.Controls.Add(lblTotalEthTestnet);
        panelTotalEth.Location = new Point(380, 5);
        panelTotalEth.Name = "panelTotalEth";
        panelTotalEth.Size = new Size(370, 72);
        panelTotalEth.TabIndex = 1;
        // 
        // lblTotalEthTitle
        // 
        lblTotalEthTitle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        lblTotalEthTitle.ForeColor = SystemColors.GrayText;
        lblTotalEthTitle.Location = new Point(10, 5);
        lblTotalEthTitle.Name = "lblTotalEthTitle";
        lblTotalEthTitle.Size = new Size(350, 16);
        lblTotalEthTitle.TabIndex = 0;
        lblTotalEthTitle.Text = "TOTAL ETH";
        // 
        // lblTotalEthValue
        // 
        lblTotalEthValue.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        lblTotalEthValue.Location = new Point(10, 22);
        lblTotalEthValue.Name = "lblTotalEthValue";
        lblTotalEthValue.Size = new Size(350, 22);
        lblTotalEthValue.TabIndex = 1;
        lblTotalEthValue.Text = "Mainnet: 0.000000";
        // 
        // lblTotalEthTestnet
        // 
        lblTotalEthTestnet.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        lblTotalEthTestnet.Location = new Point(10, 46);
        lblTotalEthTestnet.Name = "lblTotalEthTestnet";
        lblTotalEthTestnet.Size = new Size(350, 22);
        lblTotalEthTestnet.TabIndex = 2;
        lblTotalEthTestnet.Text = "Testnet: 0.000000";
        // 
        // panelActiveSubs
        // 
        panelActiveSubs.BorderStyle = BorderStyle.FixedSingle;
        panelActiveSubs.Controls.Add(lblActiveSubsTitle);
        panelActiveSubs.Controls.Add(lblActiveSubsValue);
        panelActiveSubs.Location = new Point(760, 5);
        panelActiveSubs.Name = "panelActiveSubs";
        panelActiveSubs.Size = new Size(270, 72);
        panelActiveSubs.TabIndex = 2;
        // 
        // lblActiveSubsTitle
        // 
        lblActiveSubsTitle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        lblActiveSubsTitle.ForeColor = SystemColors.GrayText;
        lblActiveSubsTitle.Location = new Point(10, 5);
        lblActiveSubsTitle.Name = "lblActiveSubsTitle";
        lblActiveSubsTitle.Size = new Size(250, 16);
        lblActiveSubsTitle.TabIndex = 0;
        lblActiveSubsTitle.Text = "ACTIVE SUBS";
        // 
        // lblActiveSubsValue
        // 
        lblActiveSubsValue.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
        lblActiveSubsValue.Location = new Point(10, 28);
        lblActiveSubsValue.Name = "lblActiveSubsValue";
        lblActiveSubsValue.Size = new Size(250, 34);
        lblActiveSubsValue.TabIndex = 1;
        lblActiveSubsValue.Text = "0";
        // 
        // panelChainsConnected
        // 
        panelChainsConnected.BorderStyle = BorderStyle.FixedSingle;
        panelChainsConnected.Controls.Add(lblChainsTitle);
        panelChainsConnected.Controls.Add(lblChainsValue);
        panelChainsConnected.Location = new Point(1040, 5);
        panelChainsConnected.Name = "panelChainsConnected";
        panelChainsConnected.Size = new Size(270, 72);
        panelChainsConnected.TabIndex = 3;
        // 
        // lblChainsTitle
        // 
        lblChainsTitle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        lblChainsTitle.ForeColor = SystemColors.GrayText;
        lblChainsTitle.Location = new Point(10, 5);
        lblChainsTitle.Name = "lblChainsTitle";
        lblChainsTitle.Size = new Size(250, 16);
        lblChainsTitle.TabIndex = 0;
        lblChainsTitle.Text = "CHAINS";
        // 
        // lblChainsValue
        // 
        lblChainsValue.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
        lblChainsValue.Location = new Point(10, 28);
        lblChainsValue.Name = "lblChainsValue";
        lblChainsValue.Size = new Size(250, 34);
        lblChainsValue.TabIndex = 1;
        lblChainsValue.Text = "0 / 0";
        // 
        // panelRecentTx
        // 
        panelRecentTx.BorderStyle = BorderStyle.FixedSingle;
        panelRecentTx.Controls.Add(lblRecentTxTitle);
        panelRecentTx.Controls.Add(lblRecentTxValue);
        panelRecentTx.Location = new Point(1320, 5);
        panelRecentTx.Name = "panelRecentTx";
        panelRecentTx.Size = new Size(280, 72);
        panelRecentTx.TabIndex = 4;
        // 
        // lblRecentTxTitle
        // 
        lblRecentTxTitle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        lblRecentTxTitle.ForeColor = SystemColors.GrayText;
        lblRecentTxTitle.Location = new Point(10, 5);
        lblRecentTxTitle.Name = "lblRecentTxTitle";
        lblRecentTxTitle.Size = new Size(260, 16);
        lblRecentTxTitle.TabIndex = 0;
        lblRecentTxTitle.Text = "TX (24H)";
        // 
        // lblRecentTxValue
        // 
        lblRecentTxValue.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
        lblRecentTxValue.Location = new Point(10, 28);
        lblRecentTxValue.Name = "lblRecentTxValue";
        lblRecentTxValue.Size = new Size(260, 34);
        lblRecentTxValue.TabIndex = 1;
        lblRecentTxValue.Text = "0";
        // 
        // lblActiveWalletHeader
        // 
        lblActiveWalletHeader.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblActiveWalletHeader.ForeColor = SystemColors.GrayText;
        lblActiveWalletHeader.Location = new Point(12, 176);
        lblActiveWalletHeader.Name = "lblActiveWalletHeader";
        lblActiveWalletHeader.Size = new Size(400, 18);
        lblActiveWalletHeader.TabIndex = 4;
        lblActiveWalletHeader.Text = "Active Wallet";
        // 
        // panelActiveWalletCards
        // 
        panelActiveWalletCards.Controls.Add(panelAwLink);
        panelActiveWalletCards.Controls.Add(panelAwEth);
        panelActiveWalletCards.Controls.Add(panelAwSubs);
        panelActiveWalletCards.Location = new Point(10, 194);
        panelActiveWalletCards.Name = "panelActiveWalletCards";
        panelActiveWalletCards.Size = new Size(1620, 80);
        panelActiveWalletCards.TabIndex = 10;
        // 
        // panelAwLink
        // 
        panelAwLink.BorderStyle = BorderStyle.FixedSingle;
        panelAwLink.Controls.Add(lblAwLinkTitle);
        panelAwLink.Controls.Add(lblAwLinkValue);
        panelAwLink.Location = new Point(0, 5);
        panelAwLink.Name = "panelAwLink";
        panelAwLink.Size = new Size(380, 58);
        panelAwLink.TabIndex = 0;
        // 
        // lblAwLinkTitle
        // 
        lblAwLinkTitle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        lblAwLinkTitle.ForeColor = SystemColors.GrayText;
        lblAwLinkTitle.Location = new Point(10, 5);
        lblAwLinkTitle.Name = "lblAwLinkTitle";
        lblAwLinkTitle.Size = new Size(360, 16);
        lblAwLinkTitle.TabIndex = 0;
        lblAwLinkTitle.Text = "LINK BALANCE";
        // 
        // lblAwLinkValue
        // 
        lblAwLinkValue.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        lblAwLinkValue.Location = new Point(10, 24);
        lblAwLinkValue.Name = "lblAwLinkValue";
        lblAwLinkValue.Size = new Size(360, 28);
        lblAwLinkValue.TabIndex = 1;
        lblAwLinkValue.Text = "0.0000";
        // 
        // panelAwEth
        // 
        panelAwEth.BorderStyle = BorderStyle.FixedSingle;
        panelAwEth.Controls.Add(lblAwEthTitle);
        panelAwEth.Controls.Add(lblAwEthValue);
        panelAwEth.Location = new Point(400, 5);
        panelAwEth.Name = "panelAwEth";
        panelAwEth.Size = new Size(380, 58);
        panelAwEth.TabIndex = 1;
        // 
        // lblAwEthTitle
        // 
        lblAwEthTitle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        lblAwEthTitle.ForeColor = SystemColors.GrayText;
        lblAwEthTitle.Location = new Point(10, 5);
        lblAwEthTitle.Name = "lblAwEthTitle";
        lblAwEthTitle.Size = new Size(360, 16);
        lblAwEthTitle.TabIndex = 0;
        lblAwEthTitle.Text = "ETH BALANCE";
        // 
        // lblAwEthValue
        // 
        lblAwEthValue.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        lblAwEthValue.Location = new Point(10, 24);
        lblAwEthValue.Name = "lblAwEthValue";
        lblAwEthValue.Size = new Size(360, 28);
        lblAwEthValue.TabIndex = 1;
        lblAwEthValue.Text = "0.000000";
        // 
        // panelAwSubs
        // 
        panelAwSubs.BorderStyle = BorderStyle.FixedSingle;
        panelAwSubs.Controls.Add(lblAwSubsTitle);
        panelAwSubs.Controls.Add(lblAwSubsValue);
        panelAwSubs.Location = new Point(800, 5);
        panelAwSubs.Name = "panelAwSubs";
        panelAwSubs.Size = new Size(380, 58);
        panelAwSubs.TabIndex = 2;
        // 
        // lblAwSubsTitle
        // 
        lblAwSubsTitle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        lblAwSubsTitle.ForeColor = SystemColors.GrayText;
        lblAwSubsTitle.Location = new Point(10, 8);
        lblAwSubsTitle.Name = "lblAwSubsTitle";
        lblAwSubsTitle.Size = new Size(360, 18);
        lblAwSubsTitle.TabIndex = 0;
        lblAwSubsTitle.Text = "OWNED SUBS";
        // 
        // lblAwSubsValue
        // 
        lblAwSubsValue.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        lblAwSubsValue.Location = new Point(10, 26);
        lblAwSubsValue.Name = "lblAwSubsValue";
        lblAwSubsValue.Size = new Size(360, 28);
        lblAwSubsValue.TabIndex = 1;
        lblAwSubsValue.Text = "0";
        // 
        // dgvCrossChain
        // 
        dgvCrossChain.AllowUserToAddRows = false;
        dgvCrossChain.AllowUserToDeleteRows = false;
        dgvCrossChain.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvCrossChain.Location = new Point(10, 280);
        dgvCrossChain.Name = "dgvCrossChain";
        dgvCrossChain.ReadOnly = true;
        dgvCrossChain.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvCrossChain.Size = new Size(1620, 140);
        dgvCrossChain.TabIndex = 4;
        // 
        // splitDashboardBottom
        // 
        splitDashboardBottom.Location = new Point(10, 425);
        splitDashboardBottom.Name = "splitDashboardBottom";
        splitDashboardBottom.Orientation = Orientation.Horizontal;
        // 
        // splitDashboardBottom.Panel1
        // 
        splitDashboardBottom.Panel1.Controls.Add(lblHealthHeader);
        splitDashboardBottom.Panel1.Controls.Add(lstSubscriptionHealth);
        // 
        // splitDashboardBottom.Panel2
        // 
        splitDashboardBottom.Panel2.Controls.Add(lblActivityHeader);
        splitDashboardBottom.Panel2.Controls.Add(lstRecentActivity);
        splitDashboardBottom.Size = new Size(1620, 180);
        splitDashboardBottom.SplitterDistance = 100;
        splitDashboardBottom.TabIndex = 5;
        // 
        // lblHealthHeader
        // 
        lblHealthHeader.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblHealthHeader.Location = new Point(4, 4);
        lblHealthHeader.Name = "lblHealthHeader";
        lblHealthHeader.Size = new Size(200, 18);
        lblHealthHeader.TabIndex = 0;
        lblHealthHeader.Text = "Subscription Health";
        // 
        // lstSubscriptionHealth
        // 
        lstSubscriptionHealth.Dock = DockStyle.Bottom;
        lstSubscriptionHealth.FormattingEnabled = true;
        lstSubscriptionHealth.ItemHeight = 15;
        lstSubscriptionHealth.Location = new Point(0, 36);
        lstSubscriptionHealth.Name = "lstSubscriptionHealth";
        lstSubscriptionHealth.Size = new Size(1120, 64);
        lstSubscriptionHealth.TabIndex = 1;
        // 
        // lblActivityHeader
        // 
        lblActivityHeader.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblActivityHeader.Location = new Point(4, 4);
        lblActivityHeader.Name = "lblActivityHeader";
        lblActivityHeader.Size = new Size(200, 18);
        lblActivityHeader.TabIndex = 0;
        lblActivityHeader.Text = "Recent Activity";
        // 
        // lstRecentActivity
        // 
        lstRecentActivity.Dock = DockStyle.Bottom;
        lstRecentActivity.FormattingEnabled = true;
        lstRecentActivity.ItemHeight = 15;
        lstRecentActivity.Location = new Point(0, -3);
        lstRecentActivity.Name = "lstRecentActivity";
        lstRecentActivity.Size = new Size(1120, 79);
        lstRecentActivity.TabIndex = 1;
        // 
        // btnRefreshDashboard
        // 
        btnRefreshDashboard.Location = new Point(15, 855);
        btnRefreshDashboard.Name = "btnRefreshDashboard";
        btnRefreshDashboard.Size = new Size(100, 32);
        btnRefreshDashboard.TabIndex = 3;
        btnRefreshDashboard.Text = "Refresh";
        btnRefreshDashboard.Click += BtnRefreshDashboard_Click;
        //
        // btnSyncEvents
        //
        btnSyncEvents.Location = new Point(125, 855);
        btnSyncEvents.Name = "btnSyncEvents";
        btnSyncEvents.Size = new Size(120, 32);
        btnSyncEvents.TabIndex = 4;
        btnSyncEvents.Text = "Sync Events";
        btnSyncEvents.Click += BtnSyncEvents_Click;
        //
        // btnFundAllUnderThreshold
        //
        btnFundAllUnderThreshold.Location = new Point(255, 855);
        btnFundAllUnderThreshold.Name = "btnFundAllUnderThreshold";
        btnFundAllUnderThreshold.Size = new Size(160, 32);
        btnFundAllUnderThreshold.TabIndex = 5;
        btnFundAllUnderThreshold.Text = "Fund Under-Threshold";
        btnFundAllUnderThreshold.Click += BtnFundAllUnderThreshold_Click;
        //
        // numFundingThreshold
        //
        numFundingThreshold.DecimalPlaces = 2;
        numFundingThreshold.Location = new Point(425, 859);
        numFundingThreshold.Minimum = 0.1M;
        numFundingThreshold.Maximum = 100M;
        numFundingThreshold.Name = "numFundingThreshold";
        numFundingThreshold.Size = new Size(80, 23);
        numFundingThreshold.TabIndex = 6;
        numFundingThreshold.Value = 2.0M;
        //
        // lblRpcHealthHeader
        //
        lblRpcHealthHeader.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblRpcHealthHeader.Location = new Point(15, 675);
        lblRpcHealthHeader.Name = "lblRpcHealthHeader";
        lblRpcHealthHeader.Size = new Size(300, 18);
        lblRpcHealthHeader.TabIndex = 7;
        lblRpcHealthHeader.Text = "RPC Endpoint Health:";
        //
        // dgvRpcHealth
        //
        dgvRpcHealth.AllowUserToAddRows = false;
        dgvRpcHealth.AllowUserToDeleteRows = false;
        dgvRpcHealth.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvRpcHealth.Location = new Point(15, 695);
        dgvRpcHealth.Name = "dgvRpcHealth";
        dgvRpcHealth.ReadOnly = true;
        dgvRpcHealth.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvRpcHealth.Size = new Size(1640, 150);
        dgvRpcHealth.TabIndex = 8;
        //
        // tabNetworks
        // 
        tabNetworks.Controls.Add(dgvNetworks);
        tabNetworks.Controls.Add(btnRefreshNetworks);
        tabNetworks.Controls.Add(btnAddNetwork);
        tabNetworks.Location = new Point(4, 24);
        tabNetworks.Name = "tabNetworks";
        tabNetworks.Padding = new Padding(8);
        tabNetworks.Size = new Size(1692, 748);
        tabNetworks.TabIndex = 1;
        tabNetworks.Text = "Networks";
        // 
        // dgvNetworks
        // 
        dgvNetworks.AllowUserToAddRows = false;
        dgvNetworks.AllowUserToDeleteRows = false;
        dgvNetworks.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvNetworks.Dock = DockStyle.Top;
        dgvNetworks.Location = new Point(8, 8);
        dgvNetworks.Name = "dgvNetworks";
        dgvNetworks.ReadOnly = true;
        dgvNetworks.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvNetworks.Size = new Size(1676, 660);
        dgvNetworks.TabIndex = 0;
        dgvNetworks.CellClick += DgvNetworks_CellClick;
        // 
        // btnRefreshNetworks
        // 
        btnRefreshNetworks.Location = new Point(11, 680);
        btnRefreshNetworks.Name = "btnRefreshNetworks";
        btnRefreshNetworks.Size = new Size(100, 32);
        btnRefreshNetworks.TabIndex = 1;
        btnRefreshNetworks.Text = "Refresh";
        btnRefreshNetworks.Click += BtnRefreshNetworks_Click;
        // 
        // btnAddNetwork
        // 
        btnAddNetwork.Location = new Point(120, 680);
        btnAddNetwork.Name = "btnAddNetwork";
        btnAddNetwork.Size = new Size(120, 32);
        btnAddNetwork.TabIndex = 2;
        btnAddNetwork.Text = "Add Network";
        btnAddNetwork.Click += BtnAddNetwork_Click;
        // 
        // tabWallets
        // 
        tabWallets.Controls.Add(dgvWallets);
        tabWallets.Controls.Add(btnRefreshWallets);
        tabWallets.Controls.Add(btnCreateWallet);
        tabWallets.Controls.Add(btnImportWallet);
        tabWallets.Controls.Add(btnGetBalance);
        tabWallets.Controls.Add(btnSetActiveWallet);
        tabWallets.Controls.Add(btnDeleteWallet);
        tabWallets.Location = new Point(4, 24);
        tabWallets.Name = "tabWallets";
        tabWallets.Padding = new Padding(8);
        tabWallets.Size = new Size(1692, 748);
        tabWallets.TabIndex = 2;
        tabWallets.Text = "Wallets";
        // 
        // dgvWallets
        // 
        dgvWallets.AllowUserToAddRows = false;
        dgvWallets.AllowUserToDeleteRows = false;
        dgvWallets.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvWallets.Dock = DockStyle.Top;
        dgvWallets.Location = new Point(8, 8);
        dgvWallets.Name = "dgvWallets";
        dgvWallets.ReadOnly = true;
        dgvWallets.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvWallets.Size = new Size(1676, 660);
        dgvWallets.TabIndex = 0;
        // 
        // btnRefreshWallets
        // 
        btnRefreshWallets.Location = new Point(11, 680);
        btnRefreshWallets.Name = "btnRefreshWallets";
        btnRefreshWallets.Size = new Size(100, 32);
        btnRefreshWallets.TabIndex = 3;
        btnRefreshWallets.Text = "Refresh";
        btnRefreshWallets.Click += BtnRefreshWallets_Click;
        // 
        // btnCreateWallet
        // 
        btnCreateWallet.Location = new Point(120, 680);
        btnCreateWallet.Name = "btnCreateWallet";
        btnCreateWallet.Size = new Size(120, 32);
        btnCreateWallet.TabIndex = 1;
        btnCreateWallet.Text = "Create Wallet";
        btnCreateWallet.Click += btnCreateWallet_Click;
        // 
        // btnImportWallet
        // 
        btnImportWallet.Location = new Point(250, 680);
        btnImportWallet.Name = "btnImportWallet";
        btnImportWallet.Size = new Size(120, 32);
        btnImportWallet.TabIndex = 2;
        btnImportWallet.Text = "Import Wallet";
        btnImportWallet.Click += btnImportWallet_Click;
        // 
        // btnGetBalance
        // 
        btnGetBalance.Location = new Point(380, 680);
        btnGetBalance.Name = "btnGetBalance";
        btnGetBalance.Size = new Size(120, 32);
        btnGetBalance.TabIndex = 4;
        btnGetBalance.Text = "Get Balance";
        btnGetBalance.Click += btnGetBalance_Click;
        // 
        // btnSetActiveWallet
        // 
        btnSetActiveWallet.Location = new Point(510, 680);
        btnSetActiveWallet.Name = "btnSetActiveWallet";
        btnSetActiveWallet.Size = new Size(120, 32);
        btnSetActiveWallet.TabIndex = 5;
        btnSetActiveWallet.Text = "Set Active";
        btnSetActiveWallet.Click += BtnSetActiveWallet_Click;
        // 
        // btnDeleteWallet
        // 
        btnDeleteWallet.Location = new Point(640, 680);
        btnDeleteWallet.Name = "btnDeleteWallet";
        btnDeleteWallet.Size = new Size(120, 32);
        btnDeleteWallet.TabIndex = 6;
        btnDeleteWallet.Text = "Delete";
        btnDeleteWallet.Click += BtnDeleteWallet_Click;
        // 
        // tabVrf
        //
        tabVrf.Controls.Add(panelVrfFilter);
        tabVrf.Controls.Add(dgvVrf);
        tabVrf.Controls.Add(lblVrfConsumers);
        tabVrf.Controls.Add(dgvVrfConsumers);
        tabVrf.Controls.Add(lblVrfRequestHistory);
        tabVrf.Controls.Add(dgvVrfRequestHistory);
        tabVrf.Controls.Add(btnRefreshVrf);
        tabVrf.Controls.Add(btnCreateVrfSub);
        tabVrf.Controls.Add(btnFundVrfSub);
        tabVrf.Controls.Add(btnWithdrawVrfSub);
        tabVrf.Controls.Add(btnDeleteVrfSub);
        tabVrf.Controls.Add(btnAddVrfConsumer);
        tabVrf.Controls.Add(btnDeleteVrfConsumer);
        tabVrf.Location = new Point(4, 24);
        tabVrf.Name = "tabVrf";
        tabVrf.Padding = new Padding(8);
        tabVrf.Size = new Size(1692, 748);
        tabVrf.TabIndex = 4;
        tabVrf.Text = "VRF";
        //
        // panelVrfFilter
        //
        panelVrfFilter.Controls.Add(lblVrfFilter);
        panelVrfFilter.Controls.Add(cmbVrfFilter);
        panelVrfFilter.Location = new Point(8, 4);
        panelVrfFilter.Name = "panelVrfFilter";
        panelVrfFilter.Size = new Size(1676, 32);
        panelVrfFilter.TabIndex = 20;
        //
        // lblVrfFilter
        //
        lblVrfFilter.AutoSize = true;
        lblVrfFilter.Location = new Point(4, 7);
        lblVrfFilter.Name = "lblVrfFilter";
        lblVrfFilter.Text = "Filter:";
        //
        // cmbVrfFilter
        //
        cmbVrfFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbVrfFilter.Location = new Point(45, 4);
        cmbVrfFilter.Name = "cmbVrfFilter";
        cmbVrfFilter.Size = new Size(250, 23);
        cmbVrfFilter.TabIndex = 0;
        cmbVrfFilter.SelectedIndexChanged += CmbVrfFilter_SelectedIndexChanged;
        //
        // dgvVrf
        //
        dgvVrf.AllowUserToAddRows = false;
        dgvVrf.AllowUserToDeleteRows = false;
        dgvVrf.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvVrf.Location = new Point(8, 40);
        dgvVrf.Name = "dgvVrf";
        dgvVrf.ReadOnly = true;
        dgvVrf.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvVrf.Size = new Size(1676, 340);
        dgvVrf.TabIndex = 0;
        dgvVrf.SelectionChanged += DgvVrf_SelectionChanged;
        dgvVrf.ColumnHeaderMouseClick += DgvVrf_ColumnHeaderMouseClick;
        //
        // lblVrfConsumers
        //
        lblVrfConsumers.AutoSize = true;
        lblVrfConsumers.Location = new Point(11, 385);
        lblVrfConsumers.Name = "lblVrfConsumers";
        lblVrfConsumers.Size = new Size(70, 15);
        lblVrfConsumers.TabIndex = 1;
        lblVrfConsumers.Text = "Consumers:";
        //
        // dgvVrfConsumers
        //
        dgvVrfConsumers.AllowUserToAddRows = false;
        dgvVrfConsumers.AllowUserToDeleteRows = false;
        dgvVrfConsumers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvVrfConsumers.Location = new Point(8, 405);
        dgvVrfConsumers.Name = "dgvVrfConsumers";
        dgvVrfConsumers.ReadOnly = true;
        dgvVrfConsumers.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvVrfConsumers.Size = new Size(1676, 130);
        dgvVrfConsumers.TabIndex = 4;
        dgvVrfConsumers.ColumnHeaderMouseClick += DgvVrfConsumers_ColumnHeaderMouseClick;
        //
        // btnRefreshVrf
        //
        btnRefreshVrf.Location = new Point(11, 655);
        btnRefreshVrf.Name = "btnRefreshVrf";
        btnRefreshVrf.Size = new Size(85, 32);
        btnRefreshVrf.TabIndex = 5;
        btnRefreshVrf.Text = "Refresh";
        btnRefreshVrf.Click += BtnRefreshVrf_Click;
        //
        // btnCreateVrfSub
        //
        btnCreateVrfSub.Location = new Point(101, 655);
        btnCreateVrfSub.Name = "btnCreateVrfSub";
        btnCreateVrfSub.Size = new Size(130, 32);
        btnCreateVrfSub.TabIndex = 6;
        btnCreateVrfSub.Text = "Create Subscription";
        btnCreateVrfSub.Click += BtnCreateVrfSub_Click;
        //
        // btnFundVrfSub
        //
        btnFundVrfSub.Location = new Point(236, 655);
        btnFundVrfSub.Name = "btnFundVrfSub";
        btnFundVrfSub.Size = new Size(115, 32);
        btnFundVrfSub.TabIndex = 7;
        btnFundVrfSub.Text = "Fund";
        btnFundVrfSub.Click += BtnFundVrfSub_Click;
        //
        // btnWithdrawVrfSub
        //
        btnWithdrawVrfSub.Location = new Point(356, 655);
        btnWithdrawVrfSub.Name = "btnWithdrawVrfSub";
        btnWithdrawVrfSub.Size = new Size(115, 32);
        btnWithdrawVrfSub.TabIndex = 10;
        btnWithdrawVrfSub.Text = "Withdraw";
        btnWithdrawVrfSub.Click += BtnWithdrawVrfSub_Click;
        //
        // btnDeleteVrfSub
        //
        btnDeleteVrfSub.Location = new Point(476, 655);
        btnDeleteVrfSub.Name = "btnDeleteVrfSub";
        btnDeleteVrfSub.Size = new Size(130, 32);
        btnDeleteVrfSub.TabIndex = 8;
        btnDeleteVrfSub.Text = "Cancel Subscription";
        btnDeleteVrfSub.Click += BtnDeleteVrfSub_Click;
        //
        // btnAddVrfConsumer
        //
        btnAddVrfConsumer.Location = new Point(611, 655);
        btnAddVrfConsumer.Name = "btnAddVrfConsumer";
        btnAddVrfConsumer.Size = new Size(120, 32);
        btnAddVrfConsumer.TabIndex = 11;
        btnAddVrfConsumer.Text = "Add Consumer";
        btnAddVrfConsumer.Click += BtnAddVrfConsumer_Click;
        // 
        // btnDeleteVrfConsumer
        // 
        btnDeleteVrfConsumer.Location = new Point(736, 655);
        btnDeleteVrfConsumer.Name = "btnDeleteVrfConsumer";
        btnDeleteVrfConsumer.Size = new Size(135, 32);
        btnDeleteVrfConsumer.TabIndex = 9;
        btnDeleteVrfConsumer.Text = "Remove Consumer";
        btnDeleteVrfConsumer.Click += BtnDeleteVrfConsumer_Click;
        //
        // lblVrfRequestHistory
        //
        lblVrfRequestHistory.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblVrfRequestHistory.Location = new Point(11, 540);
        lblVrfRequestHistory.Name = "lblVrfRequestHistory";
        lblVrfRequestHistory.Size = new Size(300, 18);
        lblVrfRequestHistory.TabIndex = 21;
        lblVrfRequestHistory.Text = "VRF Request History:";
        //
        // dgvVrfRequestHistory
        //
        dgvVrfRequestHistory.AllowUserToAddRows = false;
        dgvVrfRequestHistory.AllowUserToDeleteRows = false;
        dgvVrfRequestHistory.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvVrfRequestHistory.Location = new Point(8, 560);
        dgvVrfRequestHistory.Name = "dgvVrfRequestHistory";
        dgvVrfRequestHistory.ReadOnly = true;
        dgvVrfRequestHistory.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvVrfRequestHistory.Size = new Size(1676, 90);
        dgvVrfRequestHistory.TabIndex = 22;
        //
        // tabFuncSubs
        //
        tabFuncSubs.Controls.Add(panelFuncFilter);
        tabFuncSubs.Controls.Add(dgvFuncSubs);
        tabFuncSubs.Controls.Add(lblFuncSubConsumers);
        tabFuncSubs.Controls.Add(dgvFuncSubConsumers);
        tabFuncSubs.Controls.Add(lblFuncRequestHistory);
        tabFuncSubs.Controls.Add(dgvFuncRequestHistory);
        tabFuncSubs.Controls.Add(btnRefreshFuncSubs);
        tabFuncSubs.Controls.Add(btnCreateFuncSub);
        tabFuncSubs.Controls.Add(btnFundFuncSub);
        tabFuncSubs.Controls.Add(btnWithdrawFuncSub);
        tabFuncSubs.Controls.Add(btnDeleteFuncSub);
        tabFuncSubs.Controls.Add(btnAddFuncConsumer);
        tabFuncSubs.Controls.Add(btnDeleteFuncConsumer);
        tabFuncSubs.Location = new Point(4, 24);
        tabFuncSubs.Name = "tabFuncSubs";
        tabFuncSubs.Padding = new Padding(8);
        tabFuncSubs.Size = new Size(1692, 748);
        tabFuncSubs.TabIndex = 14;
        tabFuncSubs.Text = "Functions";
        //
        // panelFuncFilter
        //
        panelFuncFilter.Controls.Add(lblFuncFilter);
        panelFuncFilter.Controls.Add(cmbFuncFilter);
        panelFuncFilter.Location = new Point(8, 4);
        panelFuncFilter.Name = "panelFuncFilter";
        panelFuncFilter.Size = new Size(1676, 32);
        panelFuncFilter.TabIndex = 20;
        //
        // lblFuncFilter
        //
        lblFuncFilter.AutoSize = true;
        lblFuncFilter.Location = new Point(4, 7);
        lblFuncFilter.Name = "lblFuncFilter";
        lblFuncFilter.Text = "Filter:";
        //
        // cmbFuncFilter
        //
        cmbFuncFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbFuncFilter.Location = new Point(45, 4);
        cmbFuncFilter.Name = "cmbFuncFilter";
        cmbFuncFilter.Size = new Size(250, 23);
        cmbFuncFilter.TabIndex = 0;
        cmbFuncFilter.SelectedIndexChanged += CmbFuncFilter_SelectedIndexChanged;
        //
        // dgvFuncSubs
        //
        dgvFuncSubs.AllowUserToAddRows = false;
        dgvFuncSubs.AllowUserToDeleteRows = false;
        dgvFuncSubs.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvFuncSubs.Location = new Point(8, 40);
        dgvFuncSubs.Name = "dgvFuncSubs";
        dgvFuncSubs.ReadOnly = true;
        dgvFuncSubs.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvFuncSubs.Size = new Size(1676, 340);
        dgvFuncSubs.TabIndex = 0;
        dgvFuncSubs.SelectionChanged += DgvFuncSubs_SelectionChanged;
        dgvFuncSubs.ColumnHeaderMouseClick += DgvFuncSubs_ColumnHeaderMouseClick;
        //
        // lblFuncSubConsumers
        //
        lblFuncSubConsumers.AutoSize = true;
        lblFuncSubConsumers.Location = new Point(11, 385);
        lblFuncSubConsumers.Name = "lblFuncSubConsumers";
        lblFuncSubConsumers.Size = new Size(70, 15);
        lblFuncSubConsumers.TabIndex = 1;
        lblFuncSubConsumers.Text = "Consumers:";
        //
        // dgvFuncSubConsumers
        //
        dgvFuncSubConsumers.AllowUserToAddRows = false;
        dgvFuncSubConsumers.AllowUserToDeleteRows = false;
        dgvFuncSubConsumers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvFuncSubConsumers.Location = new Point(8, 405);
        dgvFuncSubConsumers.Name = "dgvFuncSubConsumers";
        dgvFuncSubConsumers.ReadOnly = true;
        dgvFuncSubConsumers.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvFuncSubConsumers.Size = new Size(1676, 130);
        dgvFuncSubConsumers.TabIndex = 4;
        dgvFuncSubConsumers.ColumnHeaderMouseClick += DgvFuncSubConsumers_ColumnHeaderMouseClick;
        //
        // btnRefreshFuncSubs
        //
        btnRefreshFuncSubs.Location = new Point(11, 655);
        btnRefreshFuncSubs.Name = "btnRefreshFuncSubs";
        btnRefreshFuncSubs.Size = new Size(85, 32);
        btnRefreshFuncSubs.TabIndex = 5;
        btnRefreshFuncSubs.Text = "Refresh";
        btnRefreshFuncSubs.Click += BtnRefreshFuncSubs_Click;
        //
        // btnCreateFuncSub
        //
        btnCreateFuncSub.Location = new Point(101, 655);
        btnCreateFuncSub.Name = "btnCreateFuncSub";
        btnCreateFuncSub.Size = new Size(130, 32);
        btnCreateFuncSub.TabIndex = 6;
        btnCreateFuncSub.Text = "Create Subscription";
        btnCreateFuncSub.Click += BtnCreateFuncSub_Click;
        //
        // btnFundFuncSub
        //
        btnFundFuncSub.Location = new Point(236, 655);
        btnFundFuncSub.Name = "btnFundFuncSub";
        btnFundFuncSub.Size = new Size(115, 32);
        btnFundFuncSub.TabIndex = 7;
        btnFundFuncSub.Text = "Fund";
        btnFundFuncSub.Click += BtnFundFuncSub_Click;
        //
        // btnWithdrawFuncSub
        //
        btnWithdrawFuncSub.Location = new Point(356, 655);
        btnWithdrawFuncSub.Name = "btnWithdrawFuncSub";
        btnWithdrawFuncSub.Size = new Size(115, 32);
        btnWithdrawFuncSub.TabIndex = 10;
        btnWithdrawFuncSub.Text = "Withdraw";
        btnWithdrawFuncSub.Click += BtnWithdrawFuncSub_Click;
        //
        // btnDeleteFuncSub
        //
        btnDeleteFuncSub.Location = new Point(476, 655);
        btnDeleteFuncSub.Name = "btnDeleteFuncSub";
        btnDeleteFuncSub.Size = new Size(130, 32);
        btnDeleteFuncSub.TabIndex = 8;
        btnDeleteFuncSub.Text = "Cancel Subscription";
        btnDeleteFuncSub.Click += BtnDeleteFuncSub_Click;
        //
        // btnAddFuncConsumer
        //
        btnAddFuncConsumer.Location = new Point(611, 655);
        btnAddFuncConsumer.Name = "btnAddFuncConsumer";
        btnAddFuncConsumer.Size = new Size(120, 32);
        btnAddFuncConsumer.TabIndex = 11;
        btnAddFuncConsumer.Text = "Add Consumer";
        btnAddFuncConsumer.Click += BtnAddFuncConsumer_Click;
        //
        // btnDeleteFuncConsumer
        //
        btnDeleteFuncConsumer.Location = new Point(736, 655);
        btnDeleteFuncConsumer.Name = "btnDeleteFuncConsumer";
        btnDeleteFuncConsumer.Size = new Size(135, 32);
        btnDeleteFuncConsumer.TabIndex = 9;
        btnDeleteFuncConsumer.Text = "Remove Consumer";
        btnDeleteFuncConsumer.Click += BtnDeleteFuncConsumer_Click;
        //
        // lblFuncRequestHistory
        //
        lblFuncRequestHistory.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblFuncRequestHistory.Location = new Point(11, 540);
        lblFuncRequestHistory.Name = "lblFuncRequestHistory";
        lblFuncRequestHistory.Size = new Size(300, 18);
        lblFuncRequestHistory.TabIndex = 21;
        lblFuncRequestHistory.Text = "Functions Request History:";
        //
        // dgvFuncRequestHistory
        //
        dgvFuncRequestHistory.AllowUserToAddRows = false;
        dgvFuncRequestHistory.AllowUserToDeleteRows = false;
        dgvFuncRequestHistory.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvFuncRequestHistory.Location = new Point(8, 560);
        dgvFuncRequestHistory.Name = "dgvFuncRequestHistory";
        dgvFuncRequestHistory.ReadOnly = true;
        dgvFuncRequestHistory.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvFuncRequestHistory.Size = new Size(1676, 90);
        dgvFuncRequestHistory.TabIndex = 22;
        //
        // tabCcip
        // 
        tabCcip.Controls.Add(dgvCcip);
        tabCcip.Controls.Add(lblCcipLifecycleHeader);
        tabCcip.Controls.Add(dgvCcipLifecycle);
        tabCcip.Controls.Add(btnRefreshCcip);
        tabCcip.Controls.Add(btnSendCcipMessage);
        tabCcip.Controls.Add(btnRefreshCcipLifecycle);
        tabCcip.Location = new Point(4, 24);
        tabCcip.Name = "tabCcip";
        tabCcip.Padding = new Padding(8);
        tabCcip.Size = new Size(1692, 748);
        tabCcip.TabIndex = 6;
        tabCcip.Text = "CCIP";
        // 
        // dgvCcip
        // 
        dgvCcip.AllowUserToAddRows = false;
        dgvCcip.AllowUserToDeleteRows = false;
        dgvCcip.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvCcip.Location = new Point(8, 8);
        dgvCcip.Name = "dgvCcip";
        dgvCcip.ReadOnly = true;
        dgvCcip.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvCcip.Size = new Size(1676, 380);
        dgvCcip.TabIndex = 0;
        dgvCcip.ColumnHeaderMouseClick += DgvCcip_ColumnHeaderMouseClick;
        // 
        // btnRefreshCcip
        // 
        btnRefreshCcip.Location = new Point(11, 680);
        btnRefreshCcip.Name = "btnRefreshCcip";
        btnRefreshCcip.Size = new Size(100, 32);
        btnRefreshCcip.TabIndex = 1;
        btnRefreshCcip.Text = "Refresh";
        btnRefreshCcip.Click += BtnRefreshCcip_Click;
        // 
        // btnSendCcipMessage
        // 
        btnSendCcipMessage.Location = new Point(120, 680);
        btnSendCcipMessage.Name = "btnSendCcipMessage";
        btnSendCcipMessage.Size = new Size(160, 32);
        btnSendCcipMessage.TabIndex = 2;
        btnSendCcipMessage.Text = "Send CCIP Message";
        //
        // lblCcipLifecycleHeader
        //
        lblCcipLifecycleHeader.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblCcipLifecycleHeader.Location = new Point(11, 395);
        lblCcipLifecycleHeader.Name = "lblCcipLifecycleHeader";
        lblCcipLifecycleHeader.Size = new Size(1650, 18);
        lblCcipLifecycleHeader.TabIndex = 3;
        lblCcipLifecycleHeader.Text = "Message Lifecycle:";
        //
        // dgvCcipLifecycle
        //
        dgvCcipLifecycle.AllowUserToAddRows = false;
        dgvCcipLifecycle.AllowUserToDeleteRows = false;
        dgvCcipLifecycle.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvCcipLifecycle.Location = new Point(8, 415);
        dgvCcipLifecycle.Name = "dgvCcipLifecycle";
        dgvCcipLifecycle.ReadOnly = true;
        dgvCcipLifecycle.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvCcipLifecycle.Size = new Size(1676, 250);
        dgvCcipLifecycle.TabIndex = 4;
        //
        // btnRefreshCcipLifecycle
        //
        btnRefreshCcipLifecycle.Location = new Point(290, 680);
        btnRefreshCcipLifecycle.Name = "btnRefreshCcipLifecycle";
        btnRefreshCcipLifecycle.Size = new Size(140, 32);
        btnRefreshCcipLifecycle.TabIndex = 5;
        btnRefreshCcipLifecycle.Text = "Refresh Lifecycle";
        btnRefreshCcipLifecycle.Click += BtnRefreshCcipLifecycle_Click;
        //
        // tabAutomation
        // 
        tabAutomation.Controls.Add(dgvAutomation);
        tabAutomation.Controls.Add(lblUpkeepAnalyticsHeader);
        tabAutomation.Controls.Add(dgvUpkeepExecutions);
        tabAutomation.Controls.Add(btnRefreshAutomation);
        tabAutomation.Controls.Add(btnRegisterUpkeep);
        tabAutomation.Controls.Add(btnUpkeepAnalytics);
        tabAutomation.Location = new Point(4, 24);
        tabAutomation.Name = "tabAutomation";
        tabAutomation.Padding = new Padding(8);
        tabAutomation.Size = new Size(1692, 748);
        tabAutomation.TabIndex = 5;
        tabAutomation.Text = "Automation";
        // 
        // dgvAutomation
        // 
        dgvAutomation.AllowUserToAddRows = false;
        dgvAutomation.AllowUserToDeleteRows = false;
        dgvAutomation.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvAutomation.Location = new Point(8, 8);
        dgvAutomation.Name = "dgvAutomation";
        dgvAutomation.ReadOnly = true;
        dgvAutomation.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvAutomation.Size = new Size(1676, 400);
        dgvAutomation.TabIndex = 0;
        dgvAutomation.ColumnHeaderMouseClick += DgvAutomation_ColumnHeaderMouseClick;
        // 
        // btnRefreshAutomation
        // 
        btnRefreshAutomation.Location = new Point(11, 680);
        btnRefreshAutomation.Name = "btnRefreshAutomation";
        btnRefreshAutomation.Size = new Size(100, 32);
        btnRefreshAutomation.TabIndex = 1;
        btnRefreshAutomation.Text = "Refresh";
        btnRefreshAutomation.Click += BtnRefreshAutomation_Click;
        // 
        // btnRegisterUpkeep
        // 
        btnRegisterUpkeep.Location = new Point(120, 680);
        btnRegisterUpkeep.Name = "btnRegisterUpkeep";
        btnRegisterUpkeep.Size = new Size(140, 32);
        btnRegisterUpkeep.TabIndex = 2;
        btnRegisterUpkeep.Text = "Register Upkeep";
        //
        // btnUpkeepAnalytics
        //
        btnUpkeepAnalytics.Location = new Point(270, 680);
        btnUpkeepAnalytics.Name = "btnUpkeepAnalytics";
        btnUpkeepAnalytics.Size = new Size(120, 32);
        btnUpkeepAnalytics.TabIndex = 3;
        btnUpkeepAnalytics.Text = "View Analytics";
        btnUpkeepAnalytics.Click += BtnUpkeepAnalytics_Click;
        //
        // lblUpkeepAnalyticsHeader
        //
        lblUpkeepAnalyticsHeader.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblUpkeepAnalyticsHeader.Location = new Point(11, 415);
        lblUpkeepAnalyticsHeader.Name = "lblUpkeepAnalyticsHeader";
        lblUpkeepAnalyticsHeader.Size = new Size(1650, 18);
        lblUpkeepAnalyticsHeader.TabIndex = 4;
        lblUpkeepAnalyticsHeader.Text = "Upkeep Execution History:";
        //
        // dgvUpkeepExecutions
        //
        dgvUpkeepExecutions.AllowUserToAddRows = false;
        dgvUpkeepExecutions.AllowUserToDeleteRows = false;
        dgvUpkeepExecutions.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvUpkeepExecutions.Location = new Point(8, 435);
        dgvUpkeepExecutions.Name = "dgvUpkeepExecutions";
        dgvUpkeepExecutions.ReadOnly = true;
        dgvUpkeepExecutions.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvUpkeepExecutions.Size = new Size(1676, 230);
        dgvUpkeepExecutions.TabIndex = 5;
        //
        // tabTransactions
        // 
        tabTransactions.Controls.Add(dgvTransactions);
        tabTransactions.Controls.Add(btnRefreshTransactions);
        tabTransactions.Location = new Point(4, 24);
        tabTransactions.Name = "tabTransactions";
        tabTransactions.Padding = new Padding(8);
        tabTransactions.Size = new Size(1692, 748);
        tabTransactions.TabIndex = 10;
        tabTransactions.Text = "Transactions";
        // 
        // dgvTransactions
        // 
        dgvTransactions.AllowUserToAddRows = false;
        dgvTransactions.AllowUserToDeleteRows = false;
        dgvTransactions.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvTransactions.Dock = DockStyle.Top;
        dgvTransactions.Location = new Point(8, 8);
        dgvTransactions.Name = "dgvTransactions";
        dgvTransactions.ReadOnly = true;
        dgvTransactions.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvTransactions.Size = new Size(1676, 660);
        dgvTransactions.TabIndex = 0;
        dgvTransactions.ColumnHeaderMouseClick += DgvTransactions_ColumnHeaderMouseClick;
        // 
        // btnRefreshTransactions
        // 
        btnRefreshTransactions.Location = new Point(11, 680);
        btnRefreshTransactions.Name = "btnRefreshTransactions";
        btnRefreshTransactions.Size = new Size(100, 32);
        btnRefreshTransactions.TabIndex = 1;
        btnRefreshTransactions.Text = "Refresh";
        btnRefreshTransactions.Click += BtnRefreshTransactions_Click;
        // 
        // tabPriceFeeds
        // 
        tabPriceFeeds.Controls.Add(dgvPriceFeeds);
        tabPriceFeeds.Controls.Add(btnRefreshPriceFeeds);
        tabPriceFeeds.Controls.Add(btnSnapshotPrices);
        tabPriceFeeds.Controls.Add(cmbPriceFeedNetwork);
        tabPriceFeeds.Controls.Add(lblPriceFeedNetwork);
        tabPriceFeeds.Location = new Point(4, 24);
        tabPriceFeeds.Name = "tabPriceFeeds";
        tabPriceFeeds.Padding = new Padding(8);
        tabPriceFeeds.Size = new Size(1692, 748);
        tabPriceFeeds.TabIndex = 3;
        tabPriceFeeds.Text = "Price Feeds";
        // 
        // dgvPriceFeeds
        // 
        dgvPriceFeeds.AllowUserToAddRows = false;
        dgvPriceFeeds.AllowUserToDeleteRows = false;
        dgvPriceFeeds.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvPriceFeeds.Location = new Point(8, 42);
        dgvPriceFeeds.Name = "dgvPriceFeeds";
        dgvPriceFeeds.ReadOnly = true;
        dgvPriceFeeds.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvPriceFeeds.Size = new Size(1676, 628);
        dgvPriceFeeds.TabIndex = 0;
        // 
        // btnRefreshPriceFeeds
        // 
        btnRefreshPriceFeeds.Location = new Point(11, 680);
        btnRefreshPriceFeeds.Name = "btnRefreshPriceFeeds";
        btnRefreshPriceFeeds.Size = new Size(100, 32);
        btnRefreshPriceFeeds.TabIndex = 1;
        btnRefreshPriceFeeds.Text = "Refresh";
        btnRefreshPriceFeeds.Click += BtnRefreshPriceFeeds_Click;
        // 
        // btnSnapshotPrices
        // 
        btnSnapshotPrices.Location = new Point(120, 680);
        btnSnapshotPrices.Name = "btnSnapshotPrices";
        btnSnapshotPrices.Size = new Size(130, 32);
        btnSnapshotPrices.TabIndex = 2;
        btnSnapshotPrices.Text = "Snapshot Prices";
        // 
        // cmbPriceFeedNetwork
        // 
        cmbPriceFeedNetwork.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbPriceFeedNetwork.Location = new Point(80, 9);
        cmbPriceFeedNetwork.Name = "cmbPriceFeedNetwork";
        cmbPriceFeedNetwork.Size = new Size(250, 23);
        cmbPriceFeedNetwork.TabIndex = 3;
        // 
        // lblPriceFeedNetwork
        // 
        lblPriceFeedNetwork.Location = new Point(11, 12);
        lblPriceFeedNetwork.Name = "lblPriceFeedNetwork";
        lblPriceFeedNetwork.Size = new Size(65, 23);
        lblPriceFeedNetwork.TabIndex = 4;
        lblPriceFeedNetwork.Text = "Network:";
        // 
        // tabProjects
        // 
        tabProjects.Controls.Add(splitProjectSubs);
        tabProjects.Controls.Add(dgvProjects);
        tabProjects.Controls.Add(btnRefreshProjects);
        tabProjects.Controls.Add(btnScanProjects);
        tabProjects.Controls.Add(btnBuildProject);
        tabProjects.Controls.Add(btnAddProject);
        tabProjects.Controls.Add(btnAssignWallet);
        tabProjects.Controls.Add(btnSetupWizard);
        tabProjects.Location = new Point(4, 24);
        tabProjects.Name = "tabProjects";
        tabProjects.Padding = new Padding(8);
        tabProjects.Size = new Size(1692, 748);
        tabProjects.TabIndex = 8;
        tabProjects.Text = "Projects";
        // 
        // splitProjectSubs
        // 
        splitProjectSubs.Location = new Point(8, 332);
        splitProjectSubs.Name = "splitProjectSubs";
        // 
        // splitProjectSubs.Panel1
        // 
        splitProjectSubs.Panel1.Controls.Add(lblVrfSubsHeader);
        splitProjectSubs.Panel1.Controls.Add(dgvProjectVrfSubs);
        splitProjectSubs.Panel1.Controls.Add(btnAddVrfLink);
        splitProjectSubs.Panel1.Controls.Add(btnEditVrfLink);
        splitProjectSubs.Panel1.Controls.Add(btnDeleteVrfLink);
        // 
        // splitProjectSubs.Panel2
        // 
        splitProjectSubs.Panel2.Controls.Add(lblFuncSubsHeader);
        splitProjectSubs.Panel2.Controls.Add(dgvProjectFuncSubs);
        splitProjectSubs.Panel2.Controls.Add(btnAddFuncLink);
        splitProjectSubs.Panel2.Controls.Add(btnEditFuncLink);
        splitProjectSubs.Panel2.Controls.Add(btnDeleteFuncLink);
        splitProjectSubs.Size = new Size(1676, 335);
        splitProjectSubs.SplitterDistance = 580;
        splitProjectSubs.TabIndex = 0;
        // 
        // lblVrfSubsHeader
        // 
        lblVrfSubsHeader.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblVrfSubsHeader.Location = new Point(4, 4);
        lblVrfSubsHeader.Name = "lblVrfSubsHeader";
        lblVrfSubsHeader.Size = new Size(200, 20);
        lblVrfSubsHeader.TabIndex = 0;
        lblVrfSubsHeader.Text = "VRF Subscription Links";
        // 
        // dgvProjectVrfSubs
        // 
        dgvProjectVrfSubs.AllowUserToAddRows = false;
        dgvProjectVrfSubs.AllowUserToDeleteRows = false;
        dgvProjectVrfSubs.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvProjectVrfSubs.Location = new Point(4, 26);
        dgvProjectVrfSubs.Name = "dgvProjectVrfSubs";
        dgvProjectVrfSubs.ReadOnly = true;
        dgvProjectVrfSubs.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvProjectVrfSubs.Size = new Size(568, 265);
        dgvProjectVrfSubs.TabIndex = 1;
        // 
        // btnAddVrfLink
        // 
        btnAddVrfLink.Location = new Point(4, 295);
        btnAddVrfLink.Name = "btnAddVrfLink";
        btnAddVrfLink.Size = new Size(70, 28);
        btnAddVrfLink.TabIndex = 2;
        btnAddVrfLink.Text = "Add";
        btnAddVrfLink.Click += BtnAddVrfLink_Click;
        // 
        // btnEditVrfLink
        // 
        btnEditVrfLink.Location = new Point(80, 295);
        btnEditVrfLink.Name = "btnEditVrfLink";
        btnEditVrfLink.Size = new Size(70, 28);
        btnEditVrfLink.TabIndex = 3;
        btnEditVrfLink.Text = "Edit";
        btnEditVrfLink.Click += BtnEditVrfLink_Click;
        // 
        // btnDeleteVrfLink
        // 
        btnDeleteVrfLink.Location = new Point(156, 295);
        btnDeleteVrfLink.Name = "btnDeleteVrfLink";
        btnDeleteVrfLink.Size = new Size(70, 28);
        btnDeleteVrfLink.TabIndex = 4;
        btnDeleteVrfLink.Text = "Delete";
        btnDeleteVrfLink.Click += BtnDeleteVrfLink_Click;
        // 
        // lblFuncSubsHeader
        // 
        lblFuncSubsHeader.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblFuncSubsHeader.Location = new Point(4, 4);
        lblFuncSubsHeader.Name = "lblFuncSubsHeader";
        lblFuncSubsHeader.Size = new Size(230, 20);
        lblFuncSubsHeader.TabIndex = 0;
        lblFuncSubsHeader.Text = "Functions Subscription Links";
        // 
        // dgvProjectFuncSubs
        // 
        dgvProjectFuncSubs.AllowUserToAddRows = false;
        dgvProjectFuncSubs.AllowUserToDeleteRows = false;
        dgvProjectFuncSubs.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvProjectFuncSubs.Location = new Point(4, 26);
        dgvProjectFuncSubs.Name = "dgvProjectFuncSubs";
        dgvProjectFuncSubs.ReadOnly = true;
        dgvProjectFuncSubs.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvProjectFuncSubs.Size = new Size(568, 265);
        dgvProjectFuncSubs.TabIndex = 1;
        // 
        // btnAddFuncLink
        // 
        btnAddFuncLink.Location = new Point(4, 295);
        btnAddFuncLink.Name = "btnAddFuncLink";
        btnAddFuncLink.Size = new Size(70, 28);
        btnAddFuncLink.TabIndex = 2;
        btnAddFuncLink.Text = "Add";
        btnAddFuncLink.Click += BtnAddFuncLink_Click;
        // 
        // btnEditFuncLink
        // 
        btnEditFuncLink.Location = new Point(80, 295);
        btnEditFuncLink.Name = "btnEditFuncLink";
        btnEditFuncLink.Size = new Size(70, 28);
        btnEditFuncLink.TabIndex = 3;
        btnEditFuncLink.Text = "Edit";
        btnEditFuncLink.Click += BtnEditFuncLink_Click;
        // 
        // btnDeleteFuncLink
        // 
        btnDeleteFuncLink.Location = new Point(156, 295);
        btnDeleteFuncLink.Name = "btnDeleteFuncLink";
        btnDeleteFuncLink.Size = new Size(70, 28);
        btnDeleteFuncLink.TabIndex = 4;
        btnDeleteFuncLink.Text = "Delete";
        btnDeleteFuncLink.Click += BtnDeleteFuncLink_Click;
        // 
        // dgvProjects
        // 
        dgvProjects.AllowUserToAddRows = false;
        dgvProjects.AllowUserToDeleteRows = false;
        dgvProjects.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvProjects.Dock = DockStyle.Top;
        dgvProjects.Location = new Point(8, 8);
        dgvProjects.Name = "dgvProjects";
        dgvProjects.ReadOnly = true;
        dgvProjects.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvProjects.Size = new Size(1676, 320);
        dgvProjects.TabIndex = 1;
        dgvProjects.SelectionChanged += DgvProjects_SelectionChanged;
        // 
        // btnRefreshProjects
        // 
        btnRefreshProjects.Location = new Point(11, 680);
        btnRefreshProjects.Name = "btnRefreshProjects";
        btnRefreshProjects.Size = new Size(100, 32);
        btnRefreshProjects.TabIndex = 3;
        btnRefreshProjects.Text = "Refresh";
        btnRefreshProjects.Click += BtnRefreshProjects_Click;
        // 
        // btnScanProjects
        // 
        btnScanProjects.Location = new Point(120, 680);
        btnScanProjects.Name = "btnScanProjects";
        btnScanProjects.Size = new Size(120, 32);
        btnScanProjects.TabIndex = 2;
        btnScanProjects.Text = "Scan Projects";
        // 
        // btnBuildProject
        // 
        btnBuildProject.Location = new Point(250, 680);
        btnBuildProject.Name = "btnBuildProject";
        btnBuildProject.Size = new Size(120, 32);
        btnBuildProject.TabIndex = 4;
        btnBuildProject.Text = "Build Selected";
        // 
        // btnAddProject
        // 
        btnAddProject.Location = new Point(380, 680);
        btnAddProject.Name = "btnAddProject";
        btnAddProject.Size = new Size(120, 32);
        btnAddProject.TabIndex = 5;
        btnAddProject.Text = "Add Project";
        btnAddProject.Click += BtnAddProject_Click;
        // 
        // btnAssignWallet
        // 
        btnAssignWallet.Location = new Point(510, 680);
        btnAssignWallet.Name = "btnAssignWallet";
        btnAssignWallet.Size = new Size(120, 32);
        btnAssignWallet.TabIndex = 6;
        btnAssignWallet.Text = "Assign Wallet";
        btnAssignWallet.Click += BtnAssignWallet_Click;
        //
        // btnSetupWizard
        //
        btnSetupWizard.Location = new Point(640, 680);
        btnSetupWizard.Name = "btnSetupWizard";
        btnSetupWizard.Size = new Size(120, 32);
        btnSetupWizard.TabIndex = 7;
        btnSetupWizard.Text = "Setup Wizard";
        btnSetupWizard.Click += BtnSetupWizard_Click;
        //
        // tabContracts
        // 
        tabContracts.Controls.Add(lblContractChain);
        tabContracts.Controls.Add(cmbContractChain);
        tabContracts.Controls.Add(lblSavedContracts);
        tabContracts.Controls.Add(cmbSavedContracts);
        tabContracts.Controls.Add(btnLoadContract);
        tabContracts.Controls.Add(btnSaveContract);
        tabContracts.Controls.Add(btnDeleteContract);
        tabContracts.Controls.Add(lblContractAddress);
        tabContracts.Controls.Add(txtContractAddress);
        tabContracts.Controls.Add(lblAbiLabel);
        tabContracts.Controls.Add(cmbAbiPreset);
        tabContracts.Controls.Add(btnPasteAbi);
        tabContracts.Controls.Add(lstContractFunctions);
        tabContracts.Controls.Add(panelContractInteraction);
        tabContracts.Controls.Add(lblContractTxHistoryHeader);
        tabContracts.Controls.Add(dgvContractTxHistory);
        tabContracts.Location = new Point(4, 24);
        tabContracts.Name = "tabContracts";
        tabContracts.Padding = new Padding(8);
        tabContracts.Size = new Size(1692, 748);
        tabContracts.TabIndex = 9;
        tabContracts.Text = "Contracts";
        // 
        // lblContractChain
        // 
        lblContractChain.Location = new Point(11, 12);
        lblContractChain.Name = "lblContractChain";
        lblContractChain.Size = new Size(42, 18);
        lblContractChain.TabIndex = 0;
        lblContractChain.Text = "Chain:";
        // 
        // cmbContractChain
        // 
        cmbContractChain.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbContractChain.Location = new Point(55, 9);
        cmbContractChain.Name = "cmbContractChain";
        cmbContractChain.Size = new Size(180, 23);
        cmbContractChain.TabIndex = 1;
        cmbContractChain.SelectedIndexChanged += CmbContractChain_SelectedIndexChanged;
        // 
        // lblSavedContracts
        // 
        lblSavedContracts.Location = new Point(250, 12);
        lblSavedContracts.Name = "lblSavedContracts";
        lblSavedContracts.Size = new Size(42, 18);
        lblSavedContracts.TabIndex = 2;
        lblSavedContracts.Text = "Saved:";
        // 
        // cmbSavedContracts
        // 
        cmbSavedContracts.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbSavedContracts.Location = new Point(295, 9);
        cmbSavedContracts.Name = "cmbSavedContracts";
        cmbSavedContracts.Size = new Size(200, 23);
        cmbSavedContracts.TabIndex = 3;
        cmbSavedContracts.SelectedIndexChanged += CmbSavedContracts_SelectedIndexChanged;
        // 
        // btnLoadContract
        // 
        btnLoadContract.Location = new Point(505, 8);
        btnLoadContract.Name = "btnLoadContract";
        btnLoadContract.Size = new Size(55, 25);
        btnLoadContract.TabIndex = 4;
        btnLoadContract.Text = "Load";
        btnLoadContract.Click += BtnLoadContract_Click;
        // 
        // btnSaveContract
        // 
        btnSaveContract.Location = new Point(565, 8);
        btnSaveContract.Name = "btnSaveContract";
        btnSaveContract.Size = new Size(55, 25);
        btnSaveContract.TabIndex = 5;
        btnSaveContract.Text = "Save";
        btnSaveContract.Click += BtnSaveContract_Click;
        // 
        // btnDeleteContract
        // 
        btnDeleteContract.Location = new Point(625, 8);
        btnDeleteContract.Name = "btnDeleteContract";
        btnDeleteContract.Size = new Size(60, 25);
        btnDeleteContract.TabIndex = 6;
        btnDeleteContract.Text = "Delete";
        btnDeleteContract.Click += BtnDeleteContract_Click;
        // 
        // lblContractAddress
        // 
        lblContractAddress.Location = new Point(11, 42);
        lblContractAddress.Name = "lblContractAddress";
        lblContractAddress.Size = new Size(55, 18);
        lblContractAddress.TabIndex = 7;
        lblContractAddress.Text = "Address:";
        // 
        // txtContractAddress
        // 
        txtContractAddress.Location = new Point(70, 39);
        txtContractAddress.Name = "txtContractAddress";
        txtContractAddress.Size = new Size(450, 23);
        txtContractAddress.TabIndex = 8;
        // 
        // lblAbiLabel
        // 
        lblAbiLabel.Location = new Point(535, 42);
        lblAbiLabel.Name = "lblAbiLabel";
        lblAbiLabel.Size = new Size(28, 18);
        lblAbiLabel.TabIndex = 9;
        lblAbiLabel.Text = "ABI:";
        // 
        // cmbAbiPreset
        // 
        cmbAbiPreset.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbAbiPreset.Location = new Point(565, 39);
        cmbAbiPreset.Name = "cmbAbiPreset";
        cmbAbiPreset.Size = new Size(220, 23);
        cmbAbiPreset.TabIndex = 10;
        cmbAbiPreset.SelectedIndexChanged += CmbAbiPreset_SelectedIndexChanged;
        // 
        // btnPasteAbi
        // 
        btnPasteAbi.Location = new Point(795, 38);
        btnPasteAbi.Name = "btnPasteAbi";
        btnPasteAbi.Size = new Size(90, 25);
        btnPasteAbi.TabIndex = 11;
        btnPasteAbi.Text = "Paste ABI...";
        btnPasteAbi.Click += BtnPasteAbi_Click;
        // 
        // lstContractFunctions
        // 
        lstContractFunctions.Font = new Font("Consolas", 9F);
        lstContractFunctions.FormattingEnabled = true;
        lstContractFunctions.ItemHeight = 14;
        lstContractFunctions.Location = new Point(8, 70);
        lstContractFunctions.Name = "lstContractFunctions";
        lstContractFunctions.Size = new Size(300, 382);
        lstContractFunctions.TabIndex = 12;
        lstContractFunctions.SelectedIndexChanged += LstContractFunctions_SelectedIndexChanged;
        // 
        // panelContractInteraction
        // 
        panelContractInteraction.Controls.Add(lblSelectedFunc);
        panelContractInteraction.Controls.Add(panelParams);
        panelContractInteraction.Controls.Add(lblEthValue);
        panelContractInteraction.Controls.Add(txtEthValue);
        panelContractInteraction.Controls.Add(btnExecuteRead);
        panelContractInteraction.Controls.Add(btnExecuteWrite);
        panelContractInteraction.Controls.Add(txtContractResult);
        panelContractInteraction.Location = new Point(315, 70);
        panelContractInteraction.Name = "panelContractInteraction";
        panelContractInteraction.Size = new Size(1369, 390);
        panelContractInteraction.TabIndex = 13;
        // 
        // lblSelectedFunc
        // 
        lblSelectedFunc.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblSelectedFunc.Location = new Point(5, 5);
        lblSelectedFunc.Name = "lblSelectedFunc";
        lblSelectedFunc.Size = new Size(1350, 20);
        lblSelectedFunc.TabIndex = 0;
        // 
        // panelParams
        // 
        panelParams.AutoScroll = true;
        panelParams.FlowDirection = FlowDirection.TopDown;
        panelParams.Location = new Point(5, 30);
        panelParams.Name = "panelParams";
        panelParams.Size = new Size(1350, 200);
        panelParams.TabIndex = 1;
        panelParams.WrapContents = false;
        // 
        // lblEthValue
        // 
        lblEthValue.Location = new Point(5, 235);
        lblEthValue.Name = "lblEthValue";
        lblEthValue.Size = new Size(70, 18);
        lblEthValue.TabIndex = 2;
        lblEthValue.Text = "ETH Value:";
        lblEthValue.Visible = false;
        // 
        // txtEthValue
        // 
        txtEthValue.Location = new Point(80, 232);
        txtEthValue.Name = "txtEthValue";
        txtEthValue.Size = new Size(150, 23);
        txtEthValue.TabIndex = 3;
        txtEthValue.Visible = false;
        // 
        // btnExecuteRead
        // 
        btnExecuteRead.Location = new Point(5, 265);
        btnExecuteRead.Name = "btnExecuteRead";
        btnExecuteRead.Size = new Size(100, 28);
        btnExecuteRead.TabIndex = 4;
        btnExecuteRead.Text = "Execute Read";
        btnExecuteRead.Click += BtnExecuteRead_Click;
        // 
        // btnExecuteWrite
        // 
        btnExecuteWrite.Location = new Point(115, 265);
        btnExecuteWrite.Name = "btnExecuteWrite";
        btnExecuteWrite.Size = new Size(120, 28);
        btnExecuteWrite.TabIndex = 5;
        btnExecuteWrite.Text = "Send Transaction";
        btnExecuteWrite.Click += BtnExecuteWrite_Click;
        // 
        // txtContractResult
        // 
        txtContractResult.Location = new Point(5, 300);
        txtContractResult.Multiline = true;
        txtContractResult.Name = "txtContractResult";
        txtContractResult.ReadOnly = true;
        txtContractResult.ScrollBars = ScrollBars.Vertical;
        txtContractResult.Size = new Size(1350, 85);
        txtContractResult.TabIndex = 6;
        // 
        // lblContractTxHistoryHeader
        // 
        lblContractTxHistoryHeader.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblContractTxHistoryHeader.Location = new Point(11, 453);
        lblContractTxHistoryHeader.Name = "lblContractTxHistoryHeader";
        lblContractTxHistoryHeader.Size = new Size(250, 18);
        lblContractTxHistoryHeader.TabIndex = 14;
        lblContractTxHistoryHeader.Text = "Contract Transaction History";
        // 
        // dgvContractTxHistory
        // 
        dgvContractTxHistory.AllowUserToAddRows = false;
        dgvContractTxHistory.AllowUserToDeleteRows = false;
        dgvContractTxHistory.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvContractTxHistory.Location = new Point(8, 470);
        dgvContractTxHistory.Name = "dgvContractTxHistory";
        dgvContractTxHistory.ReadOnly = true;
        dgvContractTxHistory.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvContractTxHistory.Size = new Size(1676, 195);
        dgvContractTxHistory.TabIndex = 15;
        // 
        // tabTemplates
        // 
        tabTemplates.Controls.Add(splitFuncMain);
        tabTemplates.Controls.Add(lblFuncChain);
        tabTemplates.Controls.Add(cmbFuncChain);
        tabTemplates.Controls.Add(lblFuncSubscription);
        tabTemplates.Controls.Add(cmbFuncSubscription);
        tabTemplates.Controls.Add(lblFuncGasLimit);
        tabTemplates.Controls.Add(txtFuncGasLimit);
        tabTemplates.Controls.Add(btnExecuteFunc);
        tabTemplates.Controls.Add(lblFuncArgsLabel);
        tabTemplates.Controls.Add(txtFuncArgs);
        tabTemplates.Controls.Add(dgvFuncRequests);
        tabTemplates.Controls.Add(btnRefreshFuncRequests);
        tabTemplates.Controls.Add(btnRefreshFunctions);
        tabTemplates.Controls.Add(btnSendFunctionsRequest);
        tabTemplates.Location = new Point(4, 24);
        tabTemplates.Name = "tabTemplates";
        tabTemplates.Padding = new Padding(8);
        tabTemplates.Size = new Size(1692, 748);
        tabTemplates.TabIndex = 7;
        tabTemplates.Text = "Templates";
        // 
        // splitFuncMain
        // 
        splitFuncMain.Location = new Point(8, 8);
        splitFuncMain.Name = "splitFuncMain";
        // 
        // splitFuncMain.Panel1
        // 
        splitFuncMain.Panel1.Controls.Add(lblFuncTemplatesHeader);
        splitFuncMain.Panel1.Controls.Add(lstFuncTemplates);
        splitFuncMain.Panel1.Controls.Add(btnAddTemplate);
        splitFuncMain.Panel1.Controls.Add(btnEditTemplate);
        splitFuncMain.Panel1.Controls.Add(btnDeleteTemplate);
        splitFuncMain.Panel1.Controls.Add(btnDuplicateTemplate);
        // 
        // splitFuncMain.Panel2
        // 
        splitFuncMain.Panel2.Controls.Add(txtFuncSource);
        splitFuncMain.Panel2.Controls.Add(lblFuncTemplateName);
        splitFuncMain.Panel2.Controls.Add(lblFuncTemplateDesc);
        splitFuncMain.Size = new Size(1676, 380);
        splitFuncMain.SplitterDistance = 200;
        splitFuncMain.TabIndex = 0;
        // 
        // lblFuncTemplatesHeader
        // 
        lblFuncTemplatesHeader.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblFuncTemplatesHeader.Location = new Point(4, 4);
        lblFuncTemplatesHeader.Name = "lblFuncTemplatesHeader";
        lblFuncTemplatesHeader.Size = new Size(190, 18);
        lblFuncTemplatesHeader.TabIndex = 0;
        lblFuncTemplatesHeader.Text = "Templates";
        // 
        // lstFuncTemplates
        // 
        lstFuncTemplates.FormattingEnabled = true;
        lstFuncTemplates.ItemHeight = 15;
        lstFuncTemplates.Location = new Point(4, 24);
        lstFuncTemplates.Name = "lstFuncTemplates";
        lstFuncTemplates.Size = new Size(190, 304);
        lstFuncTemplates.TabIndex = 1;
        lstFuncTemplates.SelectedIndexChanged += LstFuncTemplates_SelectedIndexChanged;
        // 
        // btnAddTemplate
        // 
        btnAddTemplate.Location = new Point(4, 340);
        btnAddTemplate.Name = "btnAddTemplate";
        btnAddTemplate.Size = new Size(45, 24);
        btnAddTemplate.TabIndex = 2;
        btnAddTemplate.Text = "Add";
        btnAddTemplate.Click += BtnAddTemplate_Click;
        // 
        // btnEditTemplate
        // 
        btnEditTemplate.Location = new Point(52, 340);
        btnEditTemplate.Name = "btnEditTemplate";
        btnEditTemplate.Size = new Size(45, 24);
        btnEditTemplate.TabIndex = 3;
        btnEditTemplate.Text = "Edit";
        btnEditTemplate.Click += BtnEditTemplate_Click;
        // 
        // btnDeleteTemplate
        // 
        btnDeleteTemplate.Location = new Point(100, 340);
        btnDeleteTemplate.Name = "btnDeleteTemplate";
        btnDeleteTemplate.Size = new Size(50, 24);
        btnDeleteTemplate.TabIndex = 4;
        btnDeleteTemplate.Text = "Delete";
        btnDeleteTemplate.Click += BtnDeleteTemplate_Click;
        // 
        // btnDuplicateTemplate
        // 
        btnDuplicateTemplate.Location = new Point(153, 340);
        btnDuplicateTemplate.Name = "btnDuplicateTemplate";
        btnDuplicateTemplate.Size = new Size(45, 24);
        btnDuplicateTemplate.TabIndex = 5;
        btnDuplicateTemplate.Text = "Dup";
        btnDuplicateTemplate.Click += BtnDuplicateTemplate_Click;
        // 
        // txtFuncSource
        // 
        txtFuncSource.Font = new Font("Consolas", 10F);
        txtFuncSource.Location = new Point(4, 4);
        txtFuncSource.Multiline = true;
        txtFuncSource.Name = "txtFuncSource";
        txtFuncSource.ScrollBars = ScrollBars.Both;
        txtFuncSource.Size = new Size(960, 310);
        txtFuncSource.TabIndex = 0;
        // 
        // lblFuncTemplateName
        // 
        lblFuncTemplateName.Location = new Point(4, 318);
        lblFuncTemplateName.Name = "lblFuncTemplateName";
        lblFuncTemplateName.Size = new Size(960, 18);
        lblFuncTemplateName.TabIndex = 1;
        // 
        // lblFuncTemplateDesc
        // 
        lblFuncTemplateDesc.Location = new Point(4, 338);
        lblFuncTemplateDesc.Name = "lblFuncTemplateDesc";
        lblFuncTemplateDesc.Size = new Size(960, 18);
        lblFuncTemplateDesc.TabIndex = 2;
        // 
        // lblFuncChain
        // 
        lblFuncChain.Location = new Point(11, 395);
        lblFuncChain.Name = "lblFuncChain";
        lblFuncChain.Size = new Size(45, 18);
        lblFuncChain.TabIndex = 1;
        lblFuncChain.Text = "Chain:";
        // 
        // cmbFuncChain
        // 
        cmbFuncChain.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbFuncChain.Location = new Point(60, 392);
        cmbFuncChain.Name = "cmbFuncChain";
        cmbFuncChain.Size = new Size(200, 23);
        cmbFuncChain.TabIndex = 2;
        cmbFuncChain.SelectedIndexChanged += CmbFuncChain_SelectedIndexChanged;
        // 
        // lblFuncSubscription
        // 
        lblFuncSubscription.Location = new Point(275, 395);
        lblFuncSubscription.Name = "lblFuncSubscription";
        lblFuncSubscription.Size = new Size(90, 18);
        lblFuncSubscription.TabIndex = 3;
        lblFuncSubscription.Text = "Subscription:";
        // 
        // cmbFuncSubscription
        // 
        cmbFuncSubscription.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbFuncSubscription.Location = new Point(370, 392);
        cmbFuncSubscription.Name = "cmbFuncSubscription";
        cmbFuncSubscription.Size = new Size(200, 23);
        cmbFuncSubscription.TabIndex = 4;
        // 
        // lblFuncGasLimit
        // 
        lblFuncGasLimit.Location = new Point(585, 395);
        lblFuncGasLimit.Name = "lblFuncGasLimit";
        lblFuncGasLimit.Size = new Size(65, 18);
        lblFuncGasLimit.TabIndex = 5;
        lblFuncGasLimit.Text = "Gas Limit:";
        // 
        // txtFuncGasLimit
        // 
        txtFuncGasLimit.Location = new Point(650, 392);
        txtFuncGasLimit.Name = "txtFuncGasLimit";
        txtFuncGasLimit.Size = new Size(100, 23);
        txtFuncGasLimit.TabIndex = 6;
        txtFuncGasLimit.Text = "300000";
        // 
        // btnExecuteFunc
        // 
        btnExecuteFunc.Location = new Point(770, 389);
        btnExecuteFunc.Name = "btnExecuteFunc";
        btnExecuteFunc.Size = new Size(120, 28);
        btnExecuteFunc.TabIndex = 7;
        btnExecuteFunc.Text = "Execute Request";
        btnExecuteFunc.Click += BtnExecuteFunc_Click;
        // 
        // lblFuncArgsLabel
        // 
        lblFuncArgsLabel.Location = new Point(11, 425);
        lblFuncArgsLabel.Name = "lblFuncArgsLabel";
        lblFuncArgsLabel.Size = new Size(200, 18);
        lblFuncArgsLabel.TabIndex = 8;
        lblFuncArgsLabel.Text = "Arguments (JSON array):";
        // 
        // txtFuncArgs
        // 
        txtFuncArgs.Location = new Point(11, 445);
        txtFuncArgs.Multiline = true;
        txtFuncArgs.Name = "txtFuncArgs";
        txtFuncArgs.Size = new Size(880, 50);
        txtFuncArgs.TabIndex = 9;
        // 
        // dgvFuncRequests
        // 
        dgvFuncRequests.AllowUserToAddRows = false;
        dgvFuncRequests.AllowUserToDeleteRows = false;
        dgvFuncRequests.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvFuncRequests.Location = new Point(8, 505);
        dgvFuncRequests.Name = "dgvFuncRequests";
        dgvFuncRequests.ReadOnly = true;
        dgvFuncRequests.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvFuncRequests.Size = new Size(1676, 140);
        dgvFuncRequests.TabIndex = 10;
        // 
        // btnRefreshFuncRequests
        // 
        btnRefreshFuncRequests.Location = new Point(11, 650);
        btnRefreshFuncRequests.Name = "btnRefreshFuncRequests";
        btnRefreshFuncRequests.Size = new Size(130, 28);
        btnRefreshFuncRequests.TabIndex = 11;
        btnRefreshFuncRequests.Text = "Refresh Requests";
        btnRefreshFuncRequests.Click += BtnRefreshFuncRequests_Click;
        // 
        // btnRefreshFunctions
        // 
        btnRefreshFunctions.Location = new Point(150, 650);
        btnRefreshFunctions.Name = "btnRefreshFunctions";
        btnRefreshFunctions.Size = new Size(100, 28);
        btnRefreshFunctions.TabIndex = 12;
        btnRefreshFunctions.Text = "Refresh";
        btnRefreshFunctions.Visible = false;
        btnRefreshFunctions.Click += BtnRefreshFunctions_Click;
        // 
        // btnSendFunctionsRequest
        // 
        btnSendFunctionsRequest.Location = new Point(260, 650);
        btnSendFunctionsRequest.Name = "btnSendFunctionsRequest";
        btnSendFunctionsRequest.Size = new Size(130, 28);
        btnSendFunctionsRequest.TabIndex = 13;
        btnSendFunctionsRequest.Text = "Send Request";
        btnSendFunctionsRequest.Visible = false;
        // 
        // tabSettings
        // 
        tabSettings.Controls.Add(lblSettingsTitle);
        tabSettings.Controls.Add(lblActiveWalletSetting);
        tabSettings.Controls.Add(cmbActiveWalletSetting);
        tabSettings.Controls.Add(lblSqlConn);
        tabSettings.Controls.Add(txtSqlConn);
        tabSettings.Controls.Add(lblDefaultNet);
        tabSettings.Controls.Add(cmbDefaultNet);
        tabSettings.Controls.Add(lblScanRoot);
        tabSettings.Controls.Add(txtScanRoot);
        tabSettings.Controls.Add(btnBrowseScanRoot);
        tabSettings.Controls.Add(btnSaveSettings);
        tabSettings.Location = new Point(4, 24);
        tabSettings.Name = "tabSettings";
        tabSettings.Padding = new Padding(12);
        tabSettings.Size = new Size(1692, 748);
        tabSettings.TabIndex = 11;
        tabSettings.Text = "Settings";
        // 
        // lblSettingsTitle
        // 
        lblSettingsTitle.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        lblSettingsTitle.Location = new Point(15, 15);
        lblSettingsTitle.Name = "lblSettingsTitle";
        lblSettingsTitle.Size = new Size(300, 30);
        lblSettingsTitle.TabIndex = 0;
        lblSettingsTitle.Text = "Application Settings";
        // 
        // lblActiveWalletSetting
        // 
        lblActiveWalletSetting.Location = new Point(15, 65);
        lblActiveWalletSetting.Name = "lblActiveWalletSetting";
        lblActiveWalletSetting.Size = new Size(160, 20);
        lblActiveWalletSetting.TabIndex = 1;
        lblActiveWalletSetting.Text = "Active Wallet:";
        // 
        // cmbActiveWalletSetting
        // 
        cmbActiveWalletSetting.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbActiveWalletSetting.Location = new Point(180, 62);
        cmbActiveWalletSetting.Name = "cmbActiveWalletSetting";
        cmbActiveWalletSetting.Size = new Size(400, 23);
        cmbActiveWalletSetting.TabIndex = 2;
        // 
        // lblSqlConn
        // 
        lblSqlConn.Location = new Point(15, 105);
        lblSqlConn.Name = "lblSqlConn";
        lblSqlConn.Size = new Size(160, 20);
        lblSqlConn.TabIndex = 3;
        lblSqlConn.Text = "DB Connection String:";
        // 
        // txtSqlConn
        // 
        txtSqlConn.Location = new Point(180, 102);
        txtSqlConn.Name = "txtSqlConn";
        txtSqlConn.Size = new Size(900, 23);
        txtSqlConn.TabIndex = 4;
        // 
        // lblDefaultNet
        // 
        lblDefaultNet.Location = new Point(15, 145);
        lblDefaultNet.Name = "lblDefaultNet";
        lblDefaultNet.Size = new Size(160, 20);
        lblDefaultNet.TabIndex = 5;
        lblDefaultNet.Text = "Default Network:";
        // 
        // cmbDefaultNet
        // 
        cmbDefaultNet.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbDefaultNet.Location = new Point(180, 142);
        cmbDefaultNet.Name = "cmbDefaultNet";
        cmbDefaultNet.Size = new Size(400, 23);
        cmbDefaultNet.TabIndex = 6;
        cmbDefaultNet.SelectedIndexChanged += CmbDefaultNet_SelectedIndexChanged;
        // 
        // lblScanRoot
        // 
        lblScanRoot.Location = new Point(15, 185);
        lblScanRoot.Name = "lblScanRoot";
        lblScanRoot.Size = new Size(160, 20);
        lblScanRoot.TabIndex = 7;
        lblScanRoot.Text = "Project Scan Root:";
        // 
        // txtScanRoot
        // 
        txtScanRoot.Location = new Point(180, 182);
        txtScanRoot.Name = "txtScanRoot";
        txtScanRoot.Size = new Size(560, 23);
        txtScanRoot.TabIndex = 8;
        // 
        // btnBrowseScanRoot
        // 
        btnBrowseScanRoot.Location = new Point(750, 180);
        btnBrowseScanRoot.Name = "btnBrowseScanRoot";
        btnBrowseScanRoot.Size = new Size(80, 27);
        btnBrowseScanRoot.TabIndex = 9;
        btnBrowseScanRoot.Text = "Browse...";
        btnBrowseScanRoot.Click += BtnBrowseScanRoot_Click;
        // 
        // btnSaveSettings
        // 
        btnSaveSettings.Location = new Point(15, 235);
        btnSaveSettings.Name = "btnSaveSettings";
        btnSaveSettings.Size = new Size(120, 32);
        btnSaveSettings.TabIndex = 8;
        btnSaveSettings.Text = "Save Settings";
        btnSaveSettings.Click += BtnSaveSettings_Click;
        // 
        // statusStrip
        // 
        statusStrip.Items.AddRange(new ToolStripItem[] { statusLabel, statusMcp });
        statusStrip.Location = new Point(0, 776);
        statusStrip.Name = "statusStrip";
        statusStrip.Size = new Size(1700, 24);
        statusStrip.TabIndex = 1;
        // 
        // statusLabel
        // 
        statusLabel.Name = "statusLabel";
        statusLabel.Size = new Size(1609, 19);
        statusLabel.Spring = true;
        statusLabel.Text = "Ready";
        statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // statusMcp
        // 
        statusMcp.BorderSides = ToolStripStatusLabelBorderSides.Left;
        statusMcp.Name = "statusMcp";
        statusMcp.Size = new Size(76, 19);
        statusMcp.Text = "MCP: Active";
        // 
        // MainForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1700, 800);
        Controls.Add(tabControl);
        Controls.Add(statusStrip);
        MinimumSize = new Size(1400, 600);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Chainlink Toolkit";
        tabControl.ResumeLayout(false);
        tabDashboard.ResumeLayout(false);
        panelDashboardStats.ResumeLayout(false);
        panelSummaryCards.ResumeLayout(false);
        panelTotalLink.ResumeLayout(false);
        panelTotalEth.ResumeLayout(false);
        panelActiveSubs.ResumeLayout(false);
        panelChainsConnected.ResumeLayout(false);
        panelRecentTx.ResumeLayout(false);
        panelActiveWalletCards.ResumeLayout(false);
        panelAwLink.ResumeLayout(false);
        panelAwEth.ResumeLayout(false);
        panelAwSubs.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)dgvCrossChain).EndInit();
        ((System.ComponentModel.ISupportInitialize)dgvRpcHealth).EndInit();
        ((System.ComponentModel.ISupportInitialize)numFundingThreshold).EndInit();
        splitDashboardBottom.Panel1.ResumeLayout(false);
        splitDashboardBottom.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)splitDashboardBottom).EndInit();
        splitDashboardBottom.ResumeLayout(false);
        tabNetworks.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)dgvNetworks).EndInit();
        tabWallets.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)dgvWallets).EndInit();
        tabVrf.ResumeLayout(false);
        tabVrf.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)dgvVrf).EndInit();
        ((System.ComponentModel.ISupportInitialize)dgvVrfConsumers).EndInit();
        ((System.ComponentModel.ISupportInitialize)dgvVrfRequestHistory).EndInit();
        tabFuncSubs.ResumeLayout(false);
        tabFuncSubs.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)dgvFuncSubs).EndInit();
        ((System.ComponentModel.ISupportInitialize)dgvFuncSubConsumers).EndInit();
        ((System.ComponentModel.ISupportInitialize)dgvFuncRequestHistory).EndInit();
        tabCcip.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)dgvCcip).EndInit();
        ((System.ComponentModel.ISupportInitialize)dgvCcipLifecycle).EndInit();
        tabAutomation.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)dgvAutomation).EndInit();
        ((System.ComponentModel.ISupportInitialize)dgvUpkeepExecutions).EndInit();
        tabTransactions.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)dgvTransactions).EndInit();
        tabPriceFeeds.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)dgvPriceFeeds).EndInit();
        tabProjects.ResumeLayout(false);
        splitProjectSubs.Panel1.ResumeLayout(false);
        splitProjectSubs.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)splitProjectSubs).EndInit();
        splitProjectSubs.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)dgvProjectVrfSubs).EndInit();
        ((System.ComponentModel.ISupportInitialize)dgvProjectFuncSubs).EndInit();
        ((System.ComponentModel.ISupportInitialize)dgvProjects).EndInit();
        tabContracts.ResumeLayout(false);
        tabContracts.PerformLayout();
        panelContractInteraction.ResumeLayout(false);
        panelContractInteraction.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)dgvContractTxHistory).EndInit();
        tabTemplates.ResumeLayout(false);
        tabTemplates.PerformLayout();
        splitFuncMain.Panel1.ResumeLayout(false);
        splitFuncMain.Panel2.ResumeLayout(false);
        splitFuncMain.Panel2.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)splitFuncMain).EndInit();
        splitFuncMain.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)dgvFuncRequests).EndInit();
        tabSettings.ResumeLayout(false);
        tabSettings.PerformLayout();
        statusStrip.ResumeLayout(false);
        statusStrip.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    // Main layout
    private TabControl tabControl;
    private StatusStrip statusStrip;
    private ToolStripStatusLabel statusLabel;
    private ToolStripStatusLabel statusMcp;

    // Tab pages
    private TabPage tabDashboard;
    private TabPage tabNetworks;
    private TabPage tabWallets;
    private TabPage tabPriceFeeds;
    private TabPage tabVrf;
    private TabPage tabFuncSubs;
    private TabPage tabAutomation;
    private TabPage tabCcip;
    private TabPage tabTemplates;
    private TabPage tabProjects;
    private TabPage tabContracts;
    private TabPage tabTransactions;
    private TabPage tabSettings;

    // Dashboard
    private Label lblDashboardTitle;
    private Label lblDashboardStatus;
    private Panel panelDashboardStats;
    private Label lblRpcHealthHeader;
    private DataGridView dgvRpcHealth;
    private Button btnFundAllUnderThreshold;
    private NumericUpDown numFundingThreshold;
    private Label lblActiveNetwork;
    private Label lblActiveWallet;
    private Label lblMcpStatus;
    private Panel panelSummaryCards;
    private Panel panelTotalLink;
    private Label lblTotalLinkTitle;
    private Label lblTotalLinkValue;
    private Label lblTotalLinkTestnet;
    private Panel panelTotalEth;
    private Label lblTotalEthTitle;
    private Label lblTotalEthValue;
    private Label lblTotalEthTestnet;
    private Panel panelActiveSubs;
    private Label lblActiveSubsTitle;
    private Label lblActiveSubsValue;
    private Panel panelChainsConnected;
    private Label lblChainsTitle;
    private Label lblChainsValue;
    private Panel panelRecentTx;
    private Label lblRecentTxTitle;
    private Label lblRecentTxValue;
    private Label lblAllWalletsHeader;
    private Label lblActiveWalletHeader;
    private Panel panelActiveWalletCards;
    private Panel panelAwLink;
    private Label lblAwLinkTitle;
    private Label lblAwLinkValue;
    private Panel panelAwEth;
    private Label lblAwEthTitle;
    private Label lblAwEthValue;
    private Panel panelAwSubs;
    private Label lblAwSubsTitle;
    private Label lblAwSubsValue;
    private DataGridView dgvCrossChain;
    private SplitContainer splitDashboardBottom;
    private Label lblHealthHeader;
    private ListBox lstSubscriptionHealth;
    private Label lblActivityHeader;
    private ListBox lstRecentActivity;
    private Button btnRefreshDashboard;
    private Button btnSyncEvents;

    // Networks
    private DataGridView dgvNetworks;
    private Button btnRefreshNetworks;
    private Button btnAddNetwork;

    // Wallets
    private DataGridView dgvWallets;
    private Button btnCreateWallet;
    private Button btnImportWallet;
    private Button btnRefreshWallets;
    private Button btnGetBalance;
    private Button btnSetActiveWallet;
    private Button btnDeleteWallet;

    // Price Feeds
    private DataGridView dgvPriceFeeds;
    private Button btnRefreshPriceFeeds;
    private Button btnSnapshotPrices;
    private ComboBox cmbPriceFeedNetwork;
    private Label lblPriceFeedNetwork;

    // VRF
    private Panel panelVrfFilter;
    private Label lblVrfFilter;
    private ComboBox cmbVrfFilter;
    private DataGridView dgvVrf;
    private Label lblVrfConsumers;
    private DataGridView dgvVrfConsumers;
    private Button btnRefreshVrf;
    private Button btnCreateVrfSub;
    private Button btnFundVrfSub;
    private Button btnWithdrawVrfSub;
    private Button btnDeleteVrfSub;
    private Button btnAddVrfConsumer;
    private Button btnDeleteVrfConsumer;
    private Label lblVrfRequestHistory;
    private DataGridView dgvVrfRequestHistory;

    // Functions (Subscriptions)
    private Panel panelFuncFilter;
    private Label lblFuncFilter;
    private ComboBox cmbFuncFilter;
    private DataGridView dgvFuncSubs;
    private Label lblFuncSubConsumers;
    private DataGridView dgvFuncSubConsumers;
    private Button btnRefreshFuncSubs;
    private Button btnCreateFuncSub;
    private Button btnFundFuncSub;
    private Button btnWithdrawFuncSub;
    private Button btnDeleteFuncSub;
    private Button btnAddFuncConsumer;
    private Button btnDeleteFuncConsumer;
    private Label lblFuncRequestHistory;
    private DataGridView dgvFuncRequestHistory;

    // Automation
    private DataGridView dgvAutomation;
    private Button btnRefreshAutomation;
    private Button btnRegisterUpkeep;
    private Button btnUpkeepAnalytics;
    private Label lblUpkeepAnalyticsHeader;
    private DataGridView dgvUpkeepExecutions;

    // CCIP
    private DataGridView dgvCcip;
    private Button btnRefreshCcip;
    private Button btnSendCcipMessage;
    private Label lblCcipLifecycleHeader;
    private DataGridView dgvCcipLifecycle;
    private Button btnRefreshCcipLifecycle;

    // Functions
    private SplitContainer splitFuncMain;
    private Label lblFuncTemplatesHeader;
    private ListBox lstFuncTemplates;
    private Button btnAddTemplate;
    private Button btnEditTemplate;
    private Button btnDeleteTemplate;
    private Button btnDuplicateTemplate;
    private TextBox txtFuncSource;
    private Label lblFuncTemplateName;
    private Label lblFuncTemplateDesc;
    private Label lblFuncChain;
    private ComboBox cmbFuncChain;
    private Label lblFuncSubscription;
    private ComboBox cmbFuncSubscription;
    private Label lblFuncGasLimit;
    private TextBox txtFuncGasLimit;
    private Button btnExecuteFunc;
    private Label lblFuncArgsLabel;
    private TextBox txtFuncArgs;
    private DataGridView dgvFuncRequests;
    private Button btnRefreshFuncRequests;
    private Button btnRefreshFunctions;
    private Button btnSendFunctionsRequest;

    // Projects
    private DataGridView dgvProjects;
    private Button btnAddProject;
    private Button btnScanProjects;
    private Button btnRefreshProjects;
    private Button btnBuildProject;
    private Button btnAssignWallet;
    private Button btnSetupWizard;
    private SplitContainer splitProjectSubs;
    private DataGridView dgvProjectVrfSubs;
    private DataGridView dgvProjectFuncSubs;
    private Button btnAddVrfLink;
    private Button btnEditVrfLink;
    private Button btnDeleteVrfLink;
    private Button btnAddFuncLink;
    private Button btnEditFuncLink;
    private Button btnDeleteFuncLink;
    private Label lblVrfSubsHeader;
    private Label lblFuncSubsHeader;

    // Contracts
    private Label lblContractChain;
    private ComboBox cmbContractChain;
    private Label lblSavedContracts;
    private ComboBox cmbSavedContracts;
    private Button btnLoadContract;
    private Button btnSaveContract;
    private Button btnDeleteContract;
    private Label lblContractAddress;
    private TextBox txtContractAddress;
    private Label lblAbiLabel;
    private ComboBox cmbAbiPreset;
    private Button btnPasteAbi;
    private ListBox lstContractFunctions;
    private Panel panelContractInteraction;
    private Label lblSelectedFunc;
    private FlowLayoutPanel panelParams;
    private Label lblEthValue;
    private TextBox txtEthValue;
    private Button btnExecuteRead;
    private Button btnExecuteWrite;
    private TextBox txtContractResult;
    private Label lblContractTxHistoryHeader;
    private DataGridView dgvContractTxHistory;

    // Transactions
    private DataGridView dgvTransactions;
    private Button btnRefreshTransactions;

    // Settings
    private Label lblSettingsTitle;
    private Label lblSqlConn;
    private TextBox txtSqlConn;
    private Label lblActiveWalletSetting;
    private ComboBox cmbActiveWalletSetting;
    private Label lblDefaultNet;
    private ComboBox cmbDefaultNet;
    private Label lblScanRoot;
    private TextBox txtScanRoot;
    private Button btnBrowseScanRoot;
    private Button btnSaveSettings;
}
