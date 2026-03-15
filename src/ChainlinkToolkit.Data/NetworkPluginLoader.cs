using System.Text.Json;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Data.Repositories;

namespace ChainlinkToolkit.Data;

public static class NetworkPluginLoader
{
    public static async Task LoadFromDirectoryAsync(string pluginDir, NetworkRepository repo)
    {
        if (!Directory.Exists(pluginDir)) return;

        foreach (var file in Directory.GetFiles(pluginDir, "*.network.json"))
        {
            try
            {
                var json = await File.ReadAllTextAsync(file);
                var config = JsonSerializer.Deserialize<NetworkConfig>(json);
                if (config is null) continue;
                await repo.UpsertAsync(config.Name, config.ChainId, config.RpcUrl, json, true);
            }
            catch { /* skip malformed files */ }
        }
    }
}
