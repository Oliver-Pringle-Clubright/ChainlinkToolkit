using System.Numerics;
using ChainlinkToolkit.Blockchain.AbiDefinitions;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using ChainlinkToolkit.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Reads Chainlink price feed data from AggregatorV3Interface contracts on-chain.
/// </summary>
public class PriceFeedService : IPriceFeedService
{
    private readonly EthereumClientManager _clientManager;
    private readonly SqlConnectionFactory _dbFactory;
    private readonly ILogger<PriceFeedService> _logger;

    public PriceFeedService(
        EthereumClientManager clientManager,
        SqlConnectionFactory dbFactory,
        ILogger<PriceFeedService> logger)
    {
        _clientManager = clientManager;
        _dbFactory = dbFactory;
        _logger = logger;
    }

    public async Task<PriceFeedResult> GetPriceAsync(string pair, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var feedAddress = config.GetPriceFeedAddress(pair.ToUpperInvariant())
            ?? throw new InvalidOperationException(
                $"No price feed configured for pair '{pair}' on chain {chainId}. " +
                $"Available feeds: {string.Join(", ", config.PriceFeeds.Keys)}");

        return await GetPriceByAddressAsync(feedAddress, chainId, pair);
    }

    public async Task<PriceFeedResult> GetPriceByAddressAsync(string feedAddress, int chainId)
    {
        return await GetPriceByAddressAsync(feedAddress, chainId, pairHint: null);
    }

    public async Task<IReadOnlyList<PriceFeedInfo>> ListPriceFeedsAsync(int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var client = _clientManager.GetClient(chainId);
        var feeds = new List<PriceFeedInfo>();

        foreach (var (pair, address) in config.PriceFeeds)
        {
            try
            {
                var contract = client.Eth.GetContract(PriceFeedAbi.Abi, address);
                var decimalsFunction = contract.GetFunction("decimals");
                var descriptionFunction = contract.GetFunction("description");

                var decimalsTask = decimalsFunction.CallAsync<int>();
                var descriptionTask = descriptionFunction.CallAsync<string>();

                await Task.WhenAll(decimalsTask, descriptionTask);

                feeds.Add(new PriceFeedInfo(
                    pair,
                    address,
                    await decimalsTask,
                    await descriptionTask));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to get info for feed {Pair} at {Address}", pair, address);
                feeds.Add(new PriceFeedInfo(pair, address, Decimals: 8, Description: pair));
            }
        }

        return feeds.AsReadOnly();
    }

    public async Task<IReadOnlyList<PriceFeedSnapshot>> GetPriceHistoryAsync(string pair, int chainId, int limit = 50)
    {
        using var conn = _dbFactory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = new SqlCommand(@"
            SELECT TOP (@Limit) Id, Pair, FeedAddress, Price, RoundId, ChainId, CapturedAt
            FROM PriceFeedSnapshots
            WHERE Pair = @Pair AND ChainId = @ChainId
            ORDER BY CapturedAt DESC", conn);
        cmd.Parameters.AddWithValue("@Limit", limit);
        cmd.Parameters.AddWithValue("@Pair", pair.ToUpperInvariant());
        cmd.Parameters.AddWithValue("@ChainId", chainId);

        using var reader = await cmd.ExecuteReaderAsync();
        var snapshots = new List<PriceFeedSnapshot>();

        while (await reader.ReadAsync())
        {
            snapshots.Add(new PriceFeedSnapshot(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetDecimal(3),
                reader.GetInt64(4),
                reader.GetInt32(5),
                reader.GetDateTime(6)));
        }

        return snapshots.AsReadOnly();
    }

    public async Task<PriceFeedResult> MonitorPriceFeedAsync(string pair, int chainId)
    {
        // Get fresh price and store a snapshot
        var result = await GetPriceAsync(pair, chainId);
        await StorePriceSnapshotAsync(result);
        return result;
    }

    private async Task<PriceFeedResult> GetPriceByAddressAsync(string feedAddress, int chainId, string? pairHint)
    {
        var client = _clientManager.GetClient(chainId);
        var contract = client.Eth.GetContract(PriceFeedAbi.Abi, feedAddress);

        var latestRoundDataFunction = contract.GetFunction("latestRoundData");
        var decimalsFunction = contract.GetFunction("decimals");
        var descriptionFunction = contract.GetFunction("description");

        // Call all three in parallel
        var roundDataTask = latestRoundDataFunction.CallDeserializingToObjectAsync<LatestRoundDataOutput>();
        var decimalsTask = decimalsFunction.CallAsync<int>();
        var descriptionTask = descriptionFunction.CallAsync<string>();

        await Task.WhenAll(roundDataTask, decimalsTask, descriptionTask);

        var roundData = await roundDataTask;
        var decimals = await decimalsTask;
        var description = await descriptionTask;

        var price = (decimal)roundData.Answer / (decimal)Math.Pow(10, decimals);
        long updatedAtUnix;
        try { updatedAtUnix = (long)roundData.UpdatedAt; }
        catch (OverflowException) { updatedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); }
        var updatedAt = DateTimeOffset.FromUnixTimeSeconds(updatedAtUnix).UtcDateTime;

        var pair = pairHint ?? description;

        _logger.LogInformation("Price feed {Pair} on chain {ChainId}: {Price} (round {RoundId})",
            pair, chainId, price, roundData.RoundId);

        // RoundId is uint80 — safe-cast to long (mask to lower 64 bits if overflow)
        long roundId;
        try { roundId = (long)roundData.RoundId; }
        catch (OverflowException) { roundId = (long)(roundData.RoundId & long.MaxValue); }

        return new PriceFeedResult(
            pair,
            feedAddress,
            price,
            decimals,
            roundId,
            updatedAt,
            chainId);
    }

    private async Task StorePriceSnapshotAsync(PriceFeedResult result)
    {
        try
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                INSERT INTO PriceFeedSnapshots (Pair, FeedAddress, Price, RoundId, ChainId, CapturedAt)
                VALUES (@Pair, @FeedAddress, @Price, @RoundId, @ChainId, SYSUTCDATETIME())", conn);
            cmd.Parameters.AddWithValue("@Pair", result.Pair);
            cmd.Parameters.AddWithValue("@FeedAddress", result.FeedAddress);
            cmd.Parameters.AddWithValue("@Price", result.Price);
            cmd.Parameters.AddWithValue("@RoundId", result.RoundId);
            cmd.Parameters.AddWithValue("@ChainId", result.ChainId);

            await cmd.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to store price snapshot for {Pair}", result.Pair);
        }
    }

    /// <summary>
    /// DTO for decoding latestRoundData() output using Nethereum's FunctionOutput.
    /// </summary>
    [FunctionOutput]
    private class LatestRoundDataOutput : IFunctionOutputDTO
    {
        [Nethereum.ABI.FunctionEncoding.Attributes.Parameter("uint80", "roundId", 1)]
        public BigInteger RoundId { get; set; }

        [Nethereum.ABI.FunctionEncoding.Attributes.Parameter("int256", "answer", 2)]
        public BigInteger Answer { get; set; }

        [Nethereum.ABI.FunctionEncoding.Attributes.Parameter("uint256", "startedAt", 3)]
        public BigInteger StartedAt { get; set; }

        [Nethereum.ABI.FunctionEncoding.Attributes.Parameter("uint256", "updatedAt", 4)]
        public BigInteger UpdatedAt { get; set; }

        [Nethereum.ABI.FunctionEncoding.Attributes.Parameter("uint80", "answeredInRound", 5)]
        public BigInteger AnsweredInRound { get; set; }
    }
}
