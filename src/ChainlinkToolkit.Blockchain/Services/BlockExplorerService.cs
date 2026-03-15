using System.Collections.Concurrent;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using Microsoft.Extensions.Logging;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Interacts with block explorer APIs (Etherscan-compatible) to fetch contract ABIs
/// and submit/check contract verification requests.
/// </summary>
public class BlockExplorerService : IBlockExplorerService
{
    private readonly EthereumClientManager _clientManager;
    private readonly ILogger<BlockExplorerService> _logger;
    private readonly HttpClient _httpClient;
    private readonly ConcurrentDictionary<(string, int), string> _abiCache = new();

    public BlockExplorerService(
        EthereumClientManager clientManager,
        ILogger<BlockExplorerService> logger,
        HttpClient httpClient)
    {
        _clientManager = clientManager;
        _logger = logger;
        _httpClient = httpClient;
    }

    public async Task<string?> GetContractAbiAsync(string contractAddress, int chainId)
    {
        var cacheKey = (contractAddress.ToLowerInvariant(), chainId);
        if (_abiCache.TryGetValue(cacheKey, out var cached))
            return cached;

        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        if (string.IsNullOrEmpty(config.BlockExplorerApiUrl))
        {
            _logger.LogWarning("No block explorer API URL configured for chain {ChainId}", chainId);
            return null;
        }

        var url = $"{config.BlockExplorerApiUrl}?module=contract&action=getabi&address={contractAddress}";
        if (!string.IsNullOrEmpty(config.BlockExplorerApiKey))
            url += $"&apikey={config.BlockExplorerApiKey}";

        try
        {
            _logger.LogInformation("Fetching ABI for {Address} on chain {ChainId} from {Url}",
                contractAddress, chainId, config.BlockExplorerApiUrl);

            var response = await _httpClient.GetStringAsync(url);
            using var doc = JsonDocument.Parse(response);
            var root = doc.RootElement;

            var status = root.GetProperty("status").GetString();
            if (status != "1")
            {
                var message = root.TryGetProperty("result", out var resultProp)
                    ? resultProp.GetString()
                    : "Unknown error";
                _logger.LogWarning("Block explorer returned status {Status} for {Address}: {Message}",
                    status, contractAddress, message);
                return null;
            }

            var abi = root.GetProperty("result").GetString();
            if (!string.IsNullOrEmpty(abi))
            {
                _abiCache[cacheKey] = abi;
            }

            return abi;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch ABI for {Address} on chain {ChainId}",
                contractAddress, chainId);
            return null;
        }
    }

    public async Task<string?> SubmitVerificationAsync(VerifyContractRequest request, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        if (string.IsNullOrEmpty(config.BlockExplorerApiUrl))
        {
            _logger.LogWarning("No block explorer API URL configured for chain {ChainId}", chainId);
            return null;
        }

        try
        {
            _logger.LogInformation("Submitting verification for {Address} on chain {ChainId}",
                request.ContractAddress, chainId);

            var formData = new Dictionary<string, string>
            {
                ["module"] = "contract",
                ["action"] = "verifysourcecode",
                ["contractaddress"] = request.ContractAddress,
                ["sourceCode"] = request.SourceCode,
                ["contractname"] = request.ContractName,
                ["compilerversion"] = request.CompilerVersion,
                ["optimizationUsed"] = request.OptimizationUsed ? "1" : "0",
                ["runs"] = request.OptimizationRuns.ToString(),
            };

            if (!string.IsNullOrEmpty(config.BlockExplorerApiKey))
                formData["apikey"] = config.BlockExplorerApiKey;

            if (!string.IsNullOrEmpty(request.ConstructorArguments))
                formData["constructorArguements"] = request.ConstructorArguments;

            var content = new FormUrlEncodedContent(formData);
            var response = await _httpClient.PostAsync(config.BlockExplorerApiUrl, content);
            var responseBody = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(responseBody);
            var root = doc.RootElement;

            var status = root.GetProperty("status").GetString();
            var result = root.GetProperty("result").GetString();

            if (status != "1")
            {
                _logger.LogWarning("Verification submission failed for {Address}: {Result}",
                    request.ContractAddress, result);
                return null;
            }

            _logger.LogInformation("Verification submitted for {Address}, GUID: {Guid}",
                request.ContractAddress, result);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to submit verification for {Address} on chain {ChainId}",
                request.ContractAddress, chainId);
            return null;
        }
    }

    public async Task<string?> CheckVerificationStatusAsync(string guid, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        if (string.IsNullOrEmpty(config.BlockExplorerApiUrl))
        {
            _logger.LogWarning("No block explorer API URL configured for chain {ChainId}", chainId);
            return null;
        }

        var url = $"{config.BlockExplorerApiUrl}?module=contract&action=checkverifystatus&guid={guid}";
        if (!string.IsNullOrEmpty(config.BlockExplorerApiKey))
            url += $"&apikey={config.BlockExplorerApiKey}";

        try
        {
            var response = await _httpClient.GetStringAsync(url);
            using var doc = JsonDocument.Parse(response);
            var root = doc.RootElement;

            var result = root.GetProperty("result").GetString();
            _logger.LogInformation("Verification status for GUID {Guid}: {Status}", guid, result);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check verification status for GUID {Guid} on chain {ChainId}",
                guid, chainId);
            return null;
        }
    }
}
