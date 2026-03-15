using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class DataStreamsTools
{
    [McpServerTool, Description("Get the latest report from a Chainlink Data Streams feed")]
    public static async Task<string> get_data_stream_report(
        IServiceProvider serviceProvider,
        [Description("The Data Streams feed ID")] string feedId,
        [Description("The chain ID of the network")] int chainId)
    {
        try
        {
            var service = serviceProvider.GetRequiredService<IDataStreamsService>();
            var result = await service.GetReportAsync(feedId, chainId);
            return JsonSerializer.Serialize(result);
        }
        catch (NotSupportedException ex)
        {
            return JsonSerializer.Serialize(new { error = ex.Message, suggestion = "Use verify_data_stream_report instead" });
        }
    }

    [McpServerTool, Description("Get the latest reports from multiple Chainlink Data Streams feeds in a single call")]
    public static async Task<string> get_bulk_data_stream_reports(
        IServiceProvider serviceProvider,
        [Description("Array of Data Streams feed IDs")] string[] feedIds,
        [Description("The chain ID of the network")] int chainId)
    {
        try
        {
            var service = serviceProvider.GetRequiredService<IDataStreamsService>();
            var result = await service.GetBulkReportsAsync(feedIds, chainId);
            return JsonSerializer.Serialize(result);
        }
        catch (NotSupportedException ex)
        {
            return JsonSerializer.Serialize(new { error = ex.Message, suggestion = "Use verify_data_stream_report instead" });
        }
    }

    [McpServerTool, Description("Verify a Chainlink Data Streams report for authenticity")]
    public static async Task<string> verify_data_stream_report(
        IServiceProvider serviceProvider,
        [Description("The hex-encoded report data to verify")] string reportDataHex,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IDataStreamsService>();
        var reportData = Convert.FromHexString(reportDataHex.StartsWith("0x") ? reportDataHex[2..] : reportDataHex);
        var result = await service.VerifyReportAsync(reportData, chainId);
        return JsonSerializer.Serialize(result);
    }
}
