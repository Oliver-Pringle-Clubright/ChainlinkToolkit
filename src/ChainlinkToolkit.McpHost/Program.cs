using ChainlinkToolkit.Blockchain;
using ChainlinkToolkit.Core;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Data;
using ChainlinkToolkit.Data.Repositories;
using ChainlinkToolkit.Mcp.Tools;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;

// Build services
var builder = Host.CreateApplicationBuilder(args);

// Suppress all logging to keep stdout clean for MCP JSON-RPC
// Only log warnings/errors, and send them to stderr (does not interfere with JSON-RPC on stdout)
builder.Logging.ClearProviders();
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);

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
        builder.Services.AddSingleton(interfaceType, implType);
}

var walletManagerType = blockchainAssembly.GetType("ChainlinkToolkit.Blockchain.Wallet.SecureWalletManager");
if (walletManagerType is not null)
    builder.Services.AddSingleton(walletManagerType);

// MCP Server
builder.Services.AddMcpServer(options =>
{
    options.ServerInfo = new() { Name = "chainlink-toolkit", Version = "1.0.0" };
    options.Capabilities = new() { Tools = new() { ListChanged = true } };
})
.WithStdioServerTransport()
.WithTools<NetworkTools>()
.WithTools<WalletTools>()
.WithTools<PriceFeedTools>()
.WithTools<VrfTools>()
.WithTools<AutomationTools>()
.WithTools<CcipTools>()
.WithTools<FunctionsTools>()
.WithTools<ContractTools>()
.WithTools<ProjectTools>()
.WithTools<DataStreamsTools>()
.WithTools<ConfigTools>()
.WithTools<DashboardTools>()
.WithTools<SavedContractTools>()
.WithTools<FunctionsTemplateTools>()
.WithTools<ProjectLinkTools>()
.WithTools<ProvisionTools>()
.WithTools<BulkOperationTools>()
.WithTools<ExportImportTools>()
.WithTools<TransactionSimulationTools>()
.WithTools<DatabaseTools>()
.WithTools<SubgraphTools>()
.WithTools<DexSwapTools>()
.WithTools<RequestHistoryTools>()
.WithTools<UpkeepAnalyticsTools>()
.WithTools<CcipLifecycleTools>()
.WithTools<RpcHealthTools>()
.WithTools<CompilationTools>();

var host = builder.Build();

// Initialize database and seed networks if needed
var dbInit = host.Services.GetRequiredService<DatabaseInitializer>();
await dbInit.InitializeAsync();

var networkRepo = host.Services.GetRequiredService<NetworkRepository>();
await ChainlinkToolkit.Data.NetworkSeeder.SeedDefaultNetworksAsync(networkRepo);

// Hydrate in-memory settings from the database so services can find networks
var settings = host.Services.GetRequiredService<ToolkitSettings>();
await ChainlinkToolkit.Data.NetworkSeeder.HydrateSettingsFromDatabaseAsync(networkRepo, settings);

// Hydrate app config (DefaultNetwork, ProjectScanRoot) from the database
var appConfigRepo = host.Services.GetRequiredService<AppConfigRepository>();
var defaultNetwork = await appConfigRepo.GetAsync("DefaultNetwork");
if (!string.IsNullOrEmpty(defaultNetwork))
    settings.DefaultNetwork = defaultNetwork;
var projectScanRoot = await appConfigRepo.GetAsync("ProjectScanRoot");
if (!string.IsNullOrEmpty(projectScanRoot))
    settings.ProjectScanRoot = projectScanRoot;

host.Services.GetRequiredService<ToolkitReadiness>().MarkReady();

await host.RunAsync();
