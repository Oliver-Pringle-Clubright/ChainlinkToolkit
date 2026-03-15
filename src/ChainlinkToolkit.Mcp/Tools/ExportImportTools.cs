using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class ExportImportTools
{
    private static readonly JsonSerializerOptions IndentedJson = new() { WriteIndented = true };

    [McpServerTool, Description("Export all VRF and Functions subscriptions to a JSON file")]
    public static async Task<string> export_subscriptions(
        IServiceProvider serviceProvider,
        [Description("Full path to the output JSON file")] string outputPath)
    {
        var vrfRepo = serviceProvider.GetRequiredService<VrfSubscriptionRepository>();
        var funcRepo = serviceProvider.GetRequiredService<SubscriptionRepository>();

        var vrfSubs = await vrfRepo.GetAllAsync();
        var funcSubs = await funcRepo.GetAllAsync();

        var export = new
        {
            exportedAt = DateTime.UtcNow.ToString("o"),
            vrfSubscriptions = vrfSubs.Select(s => new { s.SubscriptionId, s.Owner, s.LinkBalance, s.ChainId, s.Email, s.ProjectName }),
            functionsSubscriptions = funcSubs.Select(s => new { s.SubscriptionId, s.Owner, s.LinkBalance, s.ChainId, s.Email, s.ProjectName })
        };

        var json = JsonSerializer.Serialize(export, IndentedJson);
        await File.WriteAllTextAsync(outputPath, json);
        return JsonSerializer.Serialize(new { success = true, path = outputPath, vrfCount = vrfSubs.Count, functionsCount = funcSubs.Count });
    }

    [McpServerTool, Description("Import VRF and Functions subscriptions from a JSON file")]
    public static async Task<string> import_subscriptions(
        IServiceProvider serviceProvider,
        [Description("Full path to the input JSON file")] string inputPath)
    {
        if (!File.Exists(inputPath))
            return JsonSerializer.Serialize(new { success = false, error = "File not found" });

        var json = await File.ReadAllTextAsync(inputPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        int vrfImported = 0, funcImported = 0;

        if (root.TryGetProperty("vrfSubscriptions", out var vrfArray))
        {
            var vrfRepo = serviceProvider.GetRequiredService<VrfSubscriptionRepository>();
            foreach (var item in vrfArray.EnumerateArray())
            {
                await vrfRepo.UpsertAsync(
                    item.GetProperty("subscriptionId").GetString()!,
                    item.GetProperty("owner").GetString()!,
                    item.GetProperty("linkBalance").GetDecimal(),
                    item.GetProperty("chainId").GetInt32(),
                    item.TryGetProperty("email", out var e) && e.ValueKind != JsonValueKind.Null ? e.GetString() : null,
                    item.TryGetProperty("projectName", out var p) && p.ValueKind != JsonValueKind.Null ? p.GetString() : null);
                vrfImported++;
            }
        }

        if (root.TryGetProperty("functionsSubscriptions", out var funcArray))
        {
            var funcRepo = serviceProvider.GetRequiredService<SubscriptionRepository>();
            foreach (var item in funcArray.EnumerateArray())
            {
                await funcRepo.UpsertAsync(
                    item.GetProperty("subscriptionId").GetInt64(),
                    item.GetProperty("owner").GetString()!,
                    item.GetProperty("linkBalance").GetDecimal(),
                    item.GetProperty("chainId").GetInt32(),
                    item.TryGetProperty("email", out var e) && e.ValueKind != JsonValueKind.Null ? e.GetString() : null,
                    item.TryGetProperty("projectName", out var p) && p.ValueKind != JsonValueKind.Null ? p.GetString() : null);
                funcImported++;
            }
        }

        return JsonSerializer.Serialize(new { success = true, vrfImported, funcImported });
    }

    [McpServerTool, Description("Export wallet list (names and addresses only, no private keys) to a JSON file")]
    public static async Task<string> export_wallets(
        IServiceProvider serviceProvider,
        [Description("Full path to the output JSON file")] string outputPath)
    {
        var repo = serviceProvider.GetRequiredService<WalletRepository>();
        var wallets = await repo.GetAllAsync();

        var export = new
        {
            exportedAt = DateTime.UtcNow.ToString("o"),
            wallets = wallets.Select(w => new { w.Name, w.Address, w.IsActive })
        };

        var json = JsonSerializer.Serialize(export, IndentedJson);
        await File.WriteAllTextAsync(outputPath, json);
        return JsonSerializer.Serialize(new { success = true, path = outputPath, walletCount = wallets.Count });
    }

    [McpServerTool, Description("Export network configurations to a JSON file")]
    public static async Task<string> export_networks(
        IServiceProvider serviceProvider,
        [Description("Full path to the output JSON file")] string outputPath)
    {
        var repo = serviceProvider.GetRequiredService<NetworkRepository>();
        var networks = await repo.GetAllAsync();

        var export = new
        {
            exportedAt = DateTime.UtcNow.ToString("o"),
            networks = networks.Select(n => new { n.Name, n.ChainId, n.RpcUrl, n.IsEnabled, n.ConfigJson })
        };

        var json = JsonSerializer.Serialize(export, IndentedJson);
        await File.WriteAllTextAsync(outputPath, json);
        return JsonSerializer.Serialize(new { success = true, path = outputPath, networkCount = networks.Count });
    }

    [McpServerTool, Description("Import networks from a JSON file")]
    public static async Task<string> import_networks(
        IServiceProvider serviceProvider,
        [Description("Full path to the input JSON file")] string inputPath)
    {
        if (!File.Exists(inputPath))
            return JsonSerializer.Serialize(new { success = false, error = "File not found" });

        var json = await File.ReadAllTextAsync(inputPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        int imported = 0;

        if (root.TryGetProperty("networks", out var networksArray))
        {
            var repo = serviceProvider.GetRequiredService<NetworkRepository>();
            foreach (var item in networksArray.EnumerateArray())
            {
                await repo.UpsertAsync(
                    item.GetProperty("name").GetString()!,
                    item.GetProperty("chainId").GetInt32(),
                    item.GetProperty("rpcUrl").GetString()!,
                    item.TryGetProperty("configJson", out var c) && c.ValueKind != JsonValueKind.Null ? c.GetString() : null,
                    item.TryGetProperty("isEnabled", out var ie) ? ie.GetBoolean() : true);
                imported++;
            }
        }

        return JsonSerializer.Serialize(new { success = true, networksImported = imported });
    }

    [McpServerTool, Description("Export saved contracts to a JSON file")]
    public static async Task<string> export_saved_contracts(
        IServiceProvider serviceProvider,
        [Description("Full path to the output JSON file")] string outputPath)
    {
        var repo = serviceProvider.GetRequiredService<SavedContractRepository>();
        var contracts = await repo.GetAllAsync();

        var export = new
        {
            exportedAt = DateTime.UtcNow.ToString("o"),
            savedContracts = contracts.Select(c => new { c.Name, c.Address, c.ChainId, c.Abi })
        };

        var json = JsonSerializer.Serialize(export, IndentedJson);
        await File.WriteAllTextAsync(outputPath, json);
        return JsonSerializer.Serialize(new { success = true, path = outputPath, contractCount = contracts.Count });
    }

    [McpServerTool, Description("Export full toolkit configuration snapshot (subscriptions, networks, wallets, saved contracts) to a single JSON file")]
    public static async Task<string> export_toolkit_config(
        IServiceProvider serviceProvider,
        [Description("Full path to the output JSON file")] string outputPath)
    {
        var vrfRepo = serviceProvider.GetRequiredService<VrfSubscriptionRepository>();
        var funcRepo = serviceProvider.GetRequiredService<SubscriptionRepository>();
        var walletRepo = serviceProvider.GetRequiredService<WalletRepository>();
        var networkRepo = serviceProvider.GetRequiredService<NetworkRepository>();
        var contractRepo = serviceProvider.GetRequiredService<SavedContractRepository>();

        var vrfSubs = await vrfRepo.GetAllAsync();
        var funcSubs = await funcRepo.GetAllAsync();
        var wallets = await walletRepo.GetAllAsync();
        var networks = await networkRepo.GetAllAsync();
        var contracts = await contractRepo.GetAllAsync();

        var export = new
        {
            exportedAt = DateTime.UtcNow.ToString("o"),
            vrfSubscriptions = vrfSubs.Select(s => new { s.SubscriptionId, s.Owner, s.LinkBalance, s.ChainId, s.Email, s.ProjectName }),
            functionsSubscriptions = funcSubs.Select(s => new { s.SubscriptionId, s.Owner, s.LinkBalance, s.ChainId, s.Email, s.ProjectName }),
            wallets = wallets.Select(w => new { w.Name, w.Address, w.IsActive }),
            networks = networks.Select(n => new { n.Name, n.ChainId, n.RpcUrl, n.IsEnabled, n.ConfigJson }),
            savedContracts = contracts.Select(c => new { c.Name, c.Address, c.ChainId, c.Abi })
        };

        var json = JsonSerializer.Serialize(export, IndentedJson);
        await File.WriteAllTextAsync(outputPath, json);
        return JsonSerializer.Serialize(new
        {
            success = true,
            path = outputPath,
            vrfCount = vrfSubs.Count,
            functionsCount = funcSubs.Count,
            walletCount = wallets.Count,
            networkCount = networks.Count,
            contractCount = contracts.Count
        });
    }
}
