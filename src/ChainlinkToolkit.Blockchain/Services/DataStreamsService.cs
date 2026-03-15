using System.Numerics;
using ChainlinkToolkit.Blockchain.AbiDefinitions;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using Microsoft.Extensions.Logging;
using Nethereum.ABI;
using Nethereum.ABI.Decoders;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Interacts with Chainlink Data Streams verifier contracts for on-chain report verification.
/// </summary>
public class DataStreamsService : IDataStreamsService
{
    private readonly EthereumClientManager _clientManager;
    private readonly ILogger<DataStreamsService> _logger;

    public DataStreamsService(
        EthereumClientManager clientManager,
        ILogger<DataStreamsService> logger)
    {
        _clientManager = clientManager;
        _logger = logger;
    }

    public Task<DataStreamReport> GetReportAsync(string feedId, int chainId)
    {
        throw new NotSupportedException(
            "Data Streams REST API integration is not yet available. Use verify_data_stream_report for on-chain verification.");
    }

    public Task<IReadOnlyList<DataStreamReport>> GetBulkReportsAsync(string[] feedIds, int chainId)
    {
        throw new NotSupportedException(
            "Data Streams REST API integration is not yet available. Use verify_data_stream_report for on-chain verification.");
    }

    public async Task<DataStreamVerificationResult> VerifyReportAsync(byte[] reportData, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var verifierAddress = config.DataStreamsVerifierAddress
            ?? throw new InvalidOperationException(
                $"Data Streams Verifier address not configured for chain {chainId}.");

        var client = _clientManager.GetClient(chainId);
        var contract = client.Eth.GetContract(DataStreamsVerifierAbi.Abi, verifierAddress);
        var verifyFunction = contract.GetFunction("verify");

        _logger.LogInformation("Verifying Data Streams report on chain {ChainId}", chainId);

        try
        {
            var verifiedBytes = await verifyFunction.CallAsync<byte[]>(reportData);

            // Decode the verified report — the response typically contains:
            // feedId (bytes32), validFromTimestamp, observationsTimestamp, nativeFee, linkFee,
            // expiresAt, benchmarkPrice, bid, ask
            var (feedId, price, timestamp) = DecodeVerifiedReport(verifiedBytes);

            _logger.LogInformation(
                "Data Streams report verified: feed={FeedId}, price={Price}, timestamp={Timestamp}",
                feedId, price, timestamp);

            return new DataStreamVerificationResult(
                feedId,
                IsValid: true,
                price,
                timestamp);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Data Streams report verification failed on chain {ChainId}", chainId);

            return new DataStreamVerificationResult(
                FeedId: "unknown",
                IsValid: false,
                Price: 0,
                Timestamp: DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }
    }

    private static (string FeedId, decimal Price, long Timestamp) DecodeVerifiedReport(byte[] data)
    {
        // Simplified decoding of the verified report bytes
        // The actual format depends on the specific Data Streams schema version
        if (data.Length < 96)
        {
            return ("unknown", 0, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }

        // Extract feedId (first 32 bytes)
        var feedIdBytes = new byte[32];
        Array.Copy(data, 0, feedIdBytes, 0, 32);
        var feedId = "0x" + BitConverter.ToString(feedIdBytes).Replace("-", "").ToLowerInvariant();

        // Extract benchmark price (bytes 192-224 typically in the v3 report schema)
        var priceBytes = new byte[32];
        if (data.Length >= 224)
        {
            Array.Copy(data, 192, priceBytes, 0, 32);
        }
        var priceBigInt = new BigInteger(priceBytes, isUnsigned: true, isBigEndian: true);
        // Data Streams prices typically use 18 decimals
        var price = (decimal)priceBigInt / 1_000_000_000_000_000_000m;

        // Extract timestamp (bytes 64-96)
        var timestampBytes = new byte[32];
        Array.Copy(data, 64, timestampBytes, 0, 32);
        var timestampBigInt = new BigInteger(timestampBytes, isUnsigned: true, isBigEndian: true);
        var timestamp = (long)timestampBigInt;

        return (feedId, price, timestamp);
    }
}
