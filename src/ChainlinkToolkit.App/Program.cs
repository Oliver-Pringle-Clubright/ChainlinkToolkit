using ChainlinkToolkit.App;
using ChainlinkToolkit.App.Forms;
using ChainlinkToolkit.Blockchain;
using ChainlinkToolkit.Core;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Data;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ChainlinkToolkit.App;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        var isMcpOnly = args.Contains("--mcp-only");

        if (isMcpOnly)
        {
            // Headless MCP-only mode — async is fine here, no WinForms needed
            RunMcpOnlyAsync(args).GetAwaiter().GetResult();
            return;
        }

        // WinForms mode — must stay on the STA thread
        var services = BuildServices(args);

        // Initialize database synchronously on the STA thread
        try
        {
            var dbInit = services.GetRequiredService<DatabaseInitializer>();
            dbInit.InitializeAsync().GetAwaiter().GetResult();

            var networkRepo = services.GetRequiredService<NetworkRepository>();
            ChainlinkToolkit.Data.NetworkSeeder.SeedDefaultNetworksAsync(networkRepo).GetAwaiter().GetResult();

            // Hydrate in-memory settings from the database so services can find networks
            var settings = services.GetRequiredService<ToolkitSettings>();
            ChainlinkToolkit.Data.NetworkSeeder.HydrateSettingsFromDatabaseAsync(networkRepo, settings).GetAwaiter().GetResult();

            // Load user-saved settings (DefaultNetwork, etc.) from AppConfig table
            var appConfigRepo = services.GetRequiredService<AppConfigRepository>();
            HydrateAppConfigAsync(appConfigRepo, settings).GetAwaiter().GetResult();

            var templateRepo = services.GetRequiredService<FunctionsTemplateRepository>();
            templateRepo.SeedDefaultTemplatesAsync().GetAwaiter().GetResult();

            services.GetRequiredService<ToolkitReadiness>().MarkReady();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Database initialization failed:\n\n{ex.Message}\n\n{ex.InnerException?.Message}",
                "ChainlinkToolkit - Startup Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        // Launch WinForms — no MCP stdio server in GUI mode (stdio has no console)
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.Run(new MainForm(services));
    }

    private static async Task RunMcpOnlyAsync(string[] args)
    {
        var services = BuildServices(args);

        var dbInit = services.GetRequiredService<DatabaseInitializer>();
        await dbInit.InitializeAsync();

        var networkRepo = services.GetRequiredService<NetworkRepository>();
        await ChainlinkToolkit.Data.NetworkSeeder.SeedDefaultNetworksAsync(networkRepo);

        var settings = services.GetRequiredService<ToolkitSettings>();
        await ChainlinkToolkit.Data.NetworkSeeder.HydrateSettingsFromDatabaseAsync(networkRepo, settings);

        var appConfigRepo = services.GetRequiredService<AppConfigRepository>();
        await HydrateAppConfigAsync(appConfigRepo, settings);

        services.GetRequiredService<ToolkitReadiness>().MarkReady();

        var mcpHost = new McpServerHost(services);
        await mcpHost.RunAsync(CancellationToken.None);
    }

    private static async Task HydrateAppConfigAsync(AppConfigRepository repo, ToolkitSettings settings)
    {
        var defaultNetwork = await repo.GetAsync("DefaultNetwork");
        if (!string.IsNullOrEmpty(defaultNetwork))
            settings.DefaultNetwork = defaultNetwork;

        var projectScanRoot = await repo.GetAsync("ProjectScanRoot");
        if (!string.IsNullOrEmpty(projectScanRoot))
            settings.ProjectScanRoot = projectScanRoot;
    }

    private static IServiceProvider BuildServices(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        // In MCP-only mode, suppress console logging to keep stdout clean for JSON-RPC
        if (args.Contains("--mcp-only"))
        {
            builder.Logging.ClearProviders();
        }

        builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: false);

        // Settings
        builder.Services.Configure<ToolkitSettings>(builder.Configuration.GetSection("ToolkitSettings"));
        builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<ToolkitSettings>>().Value);

        // Data layer
        builder.Services.AddSingleton<SqlConnectionFactory>();
        builder.Services.AddSingleton<DatabaseInitializer>();

        // Repositories
        builder.Services.AddSingleton<WalletRepository>();
        builder.Services.AddSingleton<NetworkRepository>();
        builder.Services.AddSingleton<TransactionRepository>();
        builder.Services.AddSingleton<PriceFeedSnapshotRepository>();
        builder.Services.AddSingleton<VrfSubscriptionRepository>();
        builder.Services.AddSingleton<AutomationUpkeepRepository>();
        builder.Services.AddSingleton<CcipMessageRepository>();
        builder.Services.AddSingleton<FunctionsRequestRepository>();
        builder.Services.AddSingleton<ProjectRepository>();
        builder.Services.AddSingleton<SubscriptionRepository>();
        builder.Services.AddSingleton<ProjectVrfSubscriptionRepository>();
        builder.Services.AddSingleton<ProjectSubscriptionRepository>();
        builder.Services.AddSingleton<SavedContractRepository>();
        builder.Services.AddSingleton<FunctionsTemplateRepository>();
        builder.Services.AddSingleton<AppConfigRepository>();
        builder.Services.AddSingleton<BlockCursorRepository>();
        builder.Services.AddSingleton<DatabaseRepository>();
        builder.Services.AddSingleton<VrfRequestRepository>();
        builder.Services.AddSingleton<UpkeepExecutionRepository>();

        // Readiness tracker
        builder.Services.AddSingleton<ToolkitReadiness>();

        // Blockchain
        builder.Services.AddSingleton(sp =>
            new RpcRateLimiter(
                sp.GetRequiredService<IOptions<ToolkitSettings>>().Value.RateLimit.MaxConcurrentPerEndpoint,
                sp.GetRequiredService<IOptions<ToolkitSettings>>().Value.RateLimit.MaxRequestsPerSecond));
        builder.Services.AddSingleton(sp =>
        {
            var rl = sp.GetRequiredService<IOptions<ToolkitSettings>>().Value.RateLimit;
            return new RpcRetryPolicy(
                rl.MaxRetries,
                rl.RetryBaseDelayMs,
                rl.CircuitBreakerThreshold,
                rl.CircuitBreakerDurationMs);
        });
        builder.Services.AddSingleton<EthereumClientManager>();
        builder.Services.AddSingleton<HttpClient>();

        // Services (Core interfaces -> Blockchain implementations)
        RegisterBlockchainServicesIfAvailable(builder.Services);

        var host = builder.Build();
        return host.Services;
    }

    private static void RegisterBlockchainServicesIfAvailable(IServiceCollection services)
    {
        var blockchainAssembly = typeof(EthereumClientManager).Assembly;

        var serviceMap = new Dictionary<Type, string>
        {
            [typeof(INetworkService)] = "ChainlinkToolkit.Blockchain.Services.NetworkService",
            [typeof(IWalletService)] = "ChainlinkToolkit.Blockchain.Services.WalletService",
            [typeof(IPriceFeedService)] = "ChainlinkToolkit.Blockchain.Services.PriceFeedService",
            [typeof(IVrfService)] = "ChainlinkToolkit.Blockchain.Services.VrfService",
            [typeof(IAutomationService)] = "ChainlinkToolkit.Blockchain.Services.AutomationService",
            [typeof(ICcipService)] = "ChainlinkToolkit.Blockchain.Services.CcipService",
            [typeof(IFunctionsService)] = "ChainlinkToolkit.Blockchain.Services.FunctionsService",
            [typeof(IContractService)] = "ChainlinkToolkit.Blockchain.Services.ContractService",
            [typeof(IProjectScannerService)] = "ChainlinkToolkit.Blockchain.ProjectScanner.ProjectScannerService",
            [typeof(IDataStreamsService)] = "ChainlinkToolkit.Blockchain.Services.DataStreamsService",
            [typeof(IGasEstimationService)] = "ChainlinkToolkit.Blockchain.Services.GasEstimationService",
            [typeof(IBlockExplorerService)] = "ChainlinkToolkit.Blockchain.Services.BlockExplorerService",
            [typeof(IEventSyncService)] = "ChainlinkToolkit.Blockchain.Services.EventSyncService",
            [typeof(IProvisionService)] = "ChainlinkToolkit.Blockchain.Services.ProvisionService",
            [typeof(ITransactionSimulationService)] = "ChainlinkToolkit.Blockchain.Services.TransactionSimulationService",
            [typeof(ISubgraphService)] = "ChainlinkToolkit.Blockchain.Services.SubgraphService",
            [typeof(IDexSwapService)] = "ChainlinkToolkit.Blockchain.Services.DexSwapService",
            [typeof(IUpkeepAnalyticsService)] = "ChainlinkToolkit.Blockchain.Services.UpkeepAnalyticsService",
            [typeof(ICcipLifecycleService)] = "ChainlinkToolkit.Blockchain.Services.CcipLifecycleService",
            [typeof(IRpcHealthService)] = "ChainlinkToolkit.Blockchain.Services.RpcHealthService",
            [typeof(ICompilationService)] = "ChainlinkToolkit.Blockchain.Services.CompilationService",
        };

        foreach (var (interfaceType, implTypeName) in serviceMap)
        {
            var implType = blockchainAssembly.GetType(implTypeName);
            if (implType is not null)
            {
                services.AddSingleton(interfaceType, implType);
            }
        }

        var walletManagerType = blockchainAssembly.GetType("ChainlinkToolkit.Blockchain.Wallet.SecureWalletManager");
        if (walletManagerType is not null)
        {
            services.AddSingleton(walletManagerType);
        }
    }
}
