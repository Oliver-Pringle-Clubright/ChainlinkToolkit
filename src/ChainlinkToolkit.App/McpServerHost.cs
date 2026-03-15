using ChainlinkToolkit.Mcp.Tools;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.App;

/// <summary>
/// Hosts the MCP (Model Context Protocol) server over stdio transport,
/// allowing Claude Code and other MCP clients to interact with Chainlink services.
/// </summary>
public class McpServerHost
{
    private readonly IServiceProvider _appServices;

    public McpServerHost(IServiceProvider appServices)
    {
        _appServices = appServices;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        // Build a dedicated host for the MCP stdio server.
        // The tool/resource classes receive IServiceProvider via parameter injection,
        // so we register the app's IServiceProvider as a singleton in the MCP container.
        var builder = Host.CreateApplicationBuilder();

        // Remove all default logging providers so that log messages
        // don't go to stdout and corrupt the MCP JSON-RPC stdio transport.
        builder.Logging.ClearProviders();

        builder.Services.AddSingleton(_appServices);

        builder.Services.AddMcpServer(options =>
        {
            options.ServerInfo = new()
            {
                Name = "chainlink-toolkit",
                Version = "1.0.0"
            };
            options.Capabilities = new()
            {
                Tools = new() { ListChanged = true }
            };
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
        await host.RunAsync(cancellationToken);
    }
}
