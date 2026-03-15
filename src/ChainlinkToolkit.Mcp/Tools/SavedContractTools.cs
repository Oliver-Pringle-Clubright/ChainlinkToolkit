using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class SavedContractTools
{
    [McpServerTool, Description("List all saved contracts, optionally filtered by chain ID")]
    public static async Task<string> list_saved_contracts(
        IServiceProvider serviceProvider,
        [Description("Optional chain ID to filter contracts by network")] int? chainId = null)
    {
        var repo = serviceProvider.GetRequiredService<SavedContractRepository>();
        var contracts = chainId.HasValue
            ? await repo.GetByChainIdAsync(chainId.Value)
            : await repo.GetAllAsync();
        return JsonSerializer.Serialize(contracts);
    }

    [McpServerTool, Description("Save a contract with its name, address, chain ID, and ABI for quick access later")]
    public static async Task<string> save_contract(
        IServiceProvider serviceProvider,
        [Description("Display name for the contract")] string name,
        [Description("The contract address (0x...)")] string address,
        [Description("The chain ID of the network the contract is deployed on")] int chainId,
        [Description("The contract ABI as a JSON string")] string abi)
    {
        var repo = serviceProvider.GetRequiredService<SavedContractRepository>();
        var id = await repo.InsertAsync(name, address, chainId, abi);
        return JsonSerializer.Serialize(new { id, name, address, chainId, success = true });
    }

    [McpServerTool, Description("Delete a saved contract by its database ID")]
    public static async Task<string> delete_saved_contract(
        IServiceProvider serviceProvider,
        [Description("The database ID of the saved contract to delete")] int id)
    {
        var repo = serviceProvider.GetRequiredService<SavedContractRepository>();
        await repo.DeleteAsync(id);
        return JsonSerializer.Serialize(new { id, deleted = true });
    }
}
