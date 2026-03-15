using System.Numerics;
using System.Text;
using ChainlinkToolkit.Blockchain.AbiDefinitions;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using ChainlinkToolkit.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;
using Nethereum.Util;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Manages Chainlink Functions — sending JavaScript requests, managing subscriptions,
/// and retrieving responses.
/// </summary>
public class FunctionsService : IFunctionsService
{
    private readonly EthereumClientManager _clientManager;
    private readonly SqlConnectionFactory _dbFactory;
    private readonly IWalletService _walletService;
    private readonly ILogger<FunctionsService> _logger;

    public FunctionsService(
        EthereumClientManager clientManager,
        SqlConnectionFactory dbFactory,
        IWalletService walletService,
        ILogger<FunctionsService> logger)
    {
        _clientManager = clientManager;
        _dbFactory = dbFactory;
        _walletService = walletService;
        _logger = logger;
    }

    public async Task<FunctionsSendResult> SendRequestAsync(
        string source, string[] args, ulong subscriptionId, uint gasLimit, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var functionsRouterAddress = config.FunctionsRouterAddress
            ?? throw new InvalidOperationException($"Functions Router address not configured for chain {chainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var contract = client.Eth.GetContract(FunctionsRouterAbi.Abi, functionsRouterAddress);

        // Encode the request data: source code + args
        // The Functions request format encodes source and args into a CBOR-like structure
        var encodedRequest = EncodeFunctionsRequest(source, args);

        var sendRequestFunction = contract.GetFunction("sendRequest");

        // DON ID — a human-readable string (e.g. "fun-ethereum-sepolia-1") right-padded with zeros to 32 bytes
        if (string.IsNullOrEmpty(config.FunctionsDonId))
            throw new InvalidOperationException("FunctionsDonId is not configured for this network. Set it in the network configuration.");

        var donIdBytes = new byte[32];
        var strBytes = System.Text.Encoding.UTF8.GetBytes(config.FunctionsDonId);
        Array.Copy(strBytes, donIdBytes, Math.Min(strBytes.Length, 32));
        var donId = donIdBytes;

        _logger.LogInformation(
            "Sending Functions request with subscription {SubId}, gasLimit {GasLimit} on chain {ChainId}",
            subscriptionId, gasLimit, chainId);

        var txInput = sendRequestFunction.CreateTransactionInput(
            activeWallet.Address,
            subscriptionId,
            encodedRequest,
            (ushort)1, // dataVersion = 1
            gasLimit,
            donId);
        txInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(txInput);
        var receipt = await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(txInput);

        // Parse RequestProcessed or similar event (we look at logs for the request ID)
        var requestIdBytes = receipt.Logs is { Length: > 0 }
            ? ExtractRequestIdFromLogs(receipt.Logs)
            : new byte[32];

        var requestId = "0x" + BitConverter.ToString(requestIdBytes).Replace("-", "").ToLowerInvariant();

        // Store in DB
        await StoreFunctionsRequestAsync(requestId, subscriptionId, source, chainId);

        var result = new FunctionsSendResult(requestId, receipt.TransactionHash, subscriptionId, chainId);
        _logger.LogInformation("Functions request sent: {RequestId}", requestId);

        return result;
    }

    public async Task<FunctionsResponse> GetResponseAsync(string requestId, int chainId)
    {
        // Check the database for stored response
        using var conn = _dbFactory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = new SqlCommand(@"
            SELECT RequestId, Status, Response
            FROM FunctionsRequests
            WHERE RequestId = @RequestId AND ChainId = @ChainId", conn);
        cmd.Parameters.AddWithValue("@RequestId", requestId);
        cmd.Parameters.AddWithValue("@ChainId", chainId);

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            var status = reader.GetString(1);
            var responseStr = reader.IsDBNull(2) ? null : reader.GetString(2);
            var isComplete = status == "Fulfilled";

            return new FunctionsResponse(
                requestId,
                isComplete && responseStr != null ? Encoding.UTF8.GetBytes(responseStr) : null,
                Error: null,
                responseStr,
                ErrorString: null,
                isComplete);
        }

        // Not found — return pending status
        return new FunctionsResponse(
            requestId,
            Response: null,
            Error: null,
            ResponseString: null,
            ErrorString: null,
            IsComplete: false);
    }

    public async Task<FunctionsSubscriptionInfo> GetSubscriptionAsync(ulong subscriptionId, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var functionsRouterAddress = config.FunctionsRouterAddress
            ?? throw new InvalidOperationException($"Functions Router address not configured for chain {chainId}.");

        var client = _clientManager.GetClient(chainId);
        var contract = client.Eth.GetContract(FunctionsRouterAbi.Abi, functionsRouterAddress);
        var getSubFunction = contract.GetFunction("getSubscription");

        var result = await getSubFunction.CallDeserializingToObjectAsync<GetFunctionsSubscriptionOutput>(
            subscriptionId);

        var sub = result.Subscription;
        var linkBalance = UnitConversion.Convert.FromWei(sub.Balance);

        _logger.LogInformation(
            "Functions subscription {SubId} on chain {ChainId}: LINK={Link}, consumers={Count}",
            subscriptionId, chainId, linkBalance, sub.Consumers?.Count ?? 0);

        return new FunctionsSubscriptionInfo(
            subscriptionId,
            sub.Owner,
            linkBalance,
            sub.Consumers ?? new List<string>(),
            chainId,
            DateTime.UtcNow);
    }

    public async Task<ulong> CreateSubscriptionAsync(int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var functionsRouterAddress = config.FunctionsRouterAddress
            ?? throw new InvalidOperationException($"Functions Router address not configured for chain {chainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var contract = client.Eth.GetContract(FunctionsRouterAbi.Abi, functionsRouterAddress);

        var createSubFunction = contract.GetFunction("createSubscription");
        var txInput = createSubFunction.CreateTransactionInput(activeWallet.Address);
        txInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(txInput);
        var receipt = await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(txInput);

        // Parse SubscriptionCreated event
        var subCreatedEvent = contract.GetEvent("SubscriptionCreated");
        var eventLogs = subCreatedEvent.DecodeAllEventsForEvent<FunctionsSubscriptionCreatedEvent>(receipt.Logs);
        var subId = eventLogs.FirstOrDefault()?.Event.SubscriptionId ?? 0;

        _logger.LogInformation("Created Functions subscription {SubId} on chain {ChainId}", subId, chainId);

        return subId;
    }

    public async Task<TransactionResult> FundSubscriptionAsync(
        ulong subscriptionId, decimal linkAmount, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var functionsRouterAddress = config.FunctionsRouterAddress
            ?? throw new InvalidOperationException($"Functions Router address not configured for chain {chainId}.");
        var linkAddress = config.LinkTokenAddress
            ?? throw new InvalidOperationException($"LINK token address not configured for chain {chainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var amountWei = UnitConversion.Convert.ToWei(linkAmount);

        // Use LINK's transferAndCall to fund the Functions subscription
        var linkContract = client.Eth.GetContract(LinkTokenAbi.Abi, linkAddress);
        var transferAndCallFunction = linkContract.GetFunction("transferAndCall");

        // Encode subscription ID as bytes
        var subIdBytes = new BigInteger(subscriptionId).ToByteArray(isUnsigned: true, isBigEndian: true);
        var paddedSubIdBytes = new byte[32];
        Buffer.BlockCopy(subIdBytes, 0, paddedSubIdBytes, 32 - subIdBytes.Length, subIdBytes.Length);

        _logger.LogInformation("Funding Functions subscription {SubId} with {Amount} LINK on chain {ChainId}",
            subscriptionId, linkAmount, chainId);

        var txInput = transferAndCallFunction.CreateTransactionInput(
            activeWallet.Address,
            functionsRouterAddress, amountWei, paddedSubIdBytes);
        txInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(txInput);
        var receipt = await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(txInput);

        return new TransactionResult(
            receipt.TransactionHash,
            receipt.Status?.Value == 1,
            (long)(receipt.GasUsed?.Value ?? 0),
            ContractAddress: null,
            chainId,
            DateTime.UtcNow);
    }

    public async Task<TransactionResult> AddConsumerAsync(
        ulong subscriptionId, string consumerAddress, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var functionsRouterAddress = config.FunctionsRouterAddress
            ?? throw new InvalidOperationException($"Functions Router address not configured for chain {chainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var contract = client.Eth.GetContract(FunctionsRouterAbi.Abi, functionsRouterAddress);
        var addConsumerFunction = contract.GetFunction("addConsumer");

        _logger.LogInformation("Adding consumer {Consumer} to Functions subscription {SubId} on chain {ChainId}",
            consumerAddress, subscriptionId, chainId);

        var txInput = addConsumerFunction.CreateTransactionInput(
            activeWallet.Address,
            subscriptionId, consumerAddress);
        txInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(txInput);
        var receipt = await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(txInput);

        return new TransactionResult(
            receipt.TransactionHash,
            receipt.Status?.Value == 1,
            (long)(receipt.GasUsed?.Value ?? 0),
            ContractAddress: null,
            chainId,
            DateTime.UtcNow);
    }

    public async Task<TransactionResult> RemoveConsumerAsync(
        ulong subscriptionId, string consumerAddress, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var functionsRouterAddress = config.FunctionsRouterAddress
            ?? throw new InvalidOperationException($"Functions Router address not configured for chain {chainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var contract = client.Eth.GetContract(FunctionsRouterAbi.Abi, functionsRouterAddress);
        var removeConsumerFunction = contract.GetFunction("removeConsumer");

        _logger.LogInformation("Removing consumer {Consumer} from Functions subscription {SubId} on chain {ChainId}",
            consumerAddress, subscriptionId, chainId);

        var txInput = removeConsumerFunction.CreateTransactionInput(
            activeWallet.Address,
            subscriptionId, consumerAddress);
        txInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(txInput);
        var receipt = await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(txInput);

        return new TransactionResult(
            receipt.TransactionHash,
            receipt.Status?.Value == 1,
            (long)(receipt.GasUsed?.Value ?? 0),
            ContractAddress: null,
            chainId,
            DateTime.UtcNow);
    }

    public async Task<TransactionResult> CancelSubscriptionAsync(
        ulong subscriptionId, string receivingAddress, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var functionsRouterAddress = config.FunctionsRouterAddress
            ?? throw new InvalidOperationException($"Functions Router address not configured for chain {chainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var contract = client.Eth.GetContract(FunctionsRouterAbi.Abi, functionsRouterAddress);
        var cancelFunction = contract.GetFunction("cancelSubscription");

        _logger.LogInformation("Canceling Functions subscription {SubId} on chain {ChainId}, refund to {To}",
            subscriptionId, chainId, receivingAddress);

        var txInput = cancelFunction.CreateTransactionInput(
            activeWallet.Address,
            subscriptionId, receivingAddress);
        txInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(txInput);
        var receipt = await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(txInput);

        return new TransactionResult(
            receipt.TransactionHash,
            receipt.Status?.Value == 1,
            (long)(receipt.GasUsed?.Value ?? 0),
            ContractAddress: null,
            chainId,
            DateTime.UtcNow);
    }

    public async Task<List<FunctionsSubscriptionInfo>> DiscoverSubscriptionsByOwnerAsync(string ownerAddress, int chainId)
    {
        return await DiscoverSubscriptionsForOwnersAsync(new[] { ownerAddress }, chainId);
    }

    public async Task<List<FunctionsSubscriptionInfo>> DiscoverSubscriptionsForOwnersAsync(IReadOnlyList<string> ownerAddresses, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var functionsRouterAddress = config.FunctionsRouterAddress;
        if (string.IsNullOrEmpty(functionsRouterAddress))
            return new List<FunctionsSubscriptionInfo>();

        var ownerSet = new HashSet<string>(ownerAddresses, StringComparer.OrdinalIgnoreCase);
        var client = _clientManager.GetClient(chainId);
        var contract = client.Eth.GetContract(FunctionsRouterAbi.Abi, functionsRouterAddress);

        // Use getSubscriptionCount + getSubscriptionsInRange for reliable discovery
        // (event scanning misses subscriptions created outside a limited block window)
        var getCountFunction = contract.GetFunction("getSubscriptionCount");
        var countBig = await getCountFunction.CallAsync<BigInteger>();
        var totalCount = (ulong)countBig;

        if (totalCount == 0)
            return new List<FunctionsSubscriptionInfo>();

        _logger.LogInformation("Functions Router on chain {ChainId} has {Count} total subscriptions", chainId, totalCount);

        var results = new List<FunctionsSubscriptionInfo>();
        const ulong batchSize = 100;

        for (ulong start = 1; start <= totalCount; start += batchSize)
        {
            var end = Math.Min(start + batchSize - 1, totalCount);
            try
            {
                var getRangeFunction = contract.GetFunction("getSubscriptionsInRange");
                var rangeResult = await getRangeFunction.CallDeserializingToObjectAsync<GetSubscriptionsInRangeOutput>(start, end);

                for (int i = 0; i < rangeResult.Subscriptions.Count; i++)
                {
                    var sub = rangeResult.Subscriptions[i];
                    var subId = start + (ulong)i;

                    if (!string.IsNullOrEmpty(sub.Owner) &&
                        sub.Owner != "0x0000000000000000000000000000000000000000" &&
                        ownerSet.Contains(sub.Owner))
                    {
                        var linkBalance = UnitConversion.Convert.FromWei(sub.Balance);
                        results.Add(new FunctionsSubscriptionInfo(
                            subId,
                            sub.Owner,
                            linkBalance,
                            sub.Consumers ?? new List<string>(),
                            chainId,
                            DateTime.UtcNow));
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error querying subscriptions {Start}-{End} on chain {ChainId}", start, end, chainId);
            }
        }

        _logger.LogInformation("Discovered {Count} Functions subscriptions for {OwnerCount} owners on chain {ChainId}",
            results.Count, ownerAddresses.Count, chainId);

        return results;
    }

    public async Task<bool> IsAllowlistedAsync(string walletAddress, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var routerAddress = config.FunctionsRouterAddress;
        if (string.IsNullOrEmpty(routerAddress))
            return true;

        var client = _clientManager.GetClient(chainId);
        var routerContract = client.Eth.GetContract(FunctionsRouterAbi.Abi, routerAddress);

        try
        {
            var getAllowListIdFn = routerContract.GetFunction("getAllowListId");
            var allowListId = await getAllowListIdFn.CallAsync<byte[]>();

            var getContractByIdFn = routerContract.GetFunction("getContractById");
            var allowListAddress = await getContractByIdFn.CallAsync<string>(allowListId);

            if (allowListAddress == "0x0000000000000000000000000000000000000000")
                return true;

            var allowListContract = client.Eth.GetContract(AccessControllerAbi.Abi, allowListAddress);
            var hasAccessFn = allowListContract.GetFunction("hasAccess");
            return await hasAccessFn.CallAsync<bool>(walletAddress, Array.Empty<byte>());
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not check allow list on chain {ChainId}, assuming allowed", chainId);
            return true;
        }
    }

    [FunctionOutput]
    private class GetSubscriptionsInRangeOutput : IFunctionOutputDTO
    {
        [Parameter("tuple[]", "subscriptions", 1)]
        public List<SubscriptionRangeItem> Subscriptions { get; set; } = new();
    }

    public class SubscriptionRangeItem
    {
        [Parameter("uint96", "balance", 1)]
        public BigInteger Balance { get; set; }

        [Parameter("address", "owner", 2)]
        public string Owner { get; set; } = string.Empty;

        [Parameter("uint96", "blockedBalance", 3)]
        public BigInteger BlockedBalance { get; set; }

        [Parameter("address", "proposedOwner", 4)]
        public string ProposedOwner { get; set; } = string.Empty;

        [Parameter("address[]", "consumers", 5)]
        public List<string> Consumers { get; set; } = new();

        [Parameter("bytes32", "flags", 6)]
        public byte[] Flags { get; set; } = new byte[32];
    }

    private static byte[] EncodeFunctionsRequest(string source, string[] args)
    {
        // Simplified CBOR-like encoding for Chainlink Functions request
        // In production, this would use the official Chainlink Functions toolkit encoding
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        // Write source code length + source
        var sourceBytes = Encoding.UTF8.GetBytes(source);
        writer.Write((uint)sourceBytes.Length);
        writer.Write(sourceBytes);

        // Write number of args
        writer.Write((uint)args.Length);

        // Write each arg
        foreach (var arg in args)
        {
            var argBytes = Encoding.UTF8.GetBytes(arg);
            writer.Write((uint)argBytes.Length);
            writer.Write(argBytes);
        }

        return ms.ToArray();
    }

    private static byte[] ExtractRequestIdFromLogs(Nethereum.RPC.Eth.DTOs.FilterLog[] logs)
    {
        // Attempt to extract the request ID from the first log topic
        if (logs.Length > 0)
        {
            var firstLog = logs[0];
            if (firstLog.Topics != null && firstLog.Topics.Length > 1)
            {
                var topicHex = firstLog.Topics[1]?.ToString() ?? "";
                if (topicHex.StartsWith("0x"))
                    topicHex = topicHex[2..];
                if (topicHex.Length == 64)
                {
                    var bytes = new byte[32];
                    for (int i = 0; i < 32; i++)
                        bytes[i] = Convert.ToByte(topicHex.Substring(i * 2, 2), 16);
                    return bytes;
                }
            }
        }
        return new byte[32];
    }

    private async Task StoreFunctionsRequestAsync(
        string requestId, ulong subscriptionId, string source, int chainId)
    {
        try
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                INSERT INTO FunctionsRequests (RequestId, SubscriptionId, Source, Status, ChainId, CreatedAt)
                VALUES (@RequestId, @SubId, @Source, 'Pending', @ChainId, SYSUTCDATETIME())", conn);
            cmd.Parameters.AddWithValue("@RequestId", requestId);
            cmd.Parameters.AddWithValue("@SubId", (long)subscriptionId);
            cmd.Parameters.AddWithValue("@Source", source);
            cmd.Parameters.AddWithValue("@ChainId", chainId);

            await cmd.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to store Functions request {RequestId}", requestId);
        }
    }

    [FunctionOutput]
    private class GetFunctionsSubscriptionOutput : IFunctionOutputDTO
    {
        [Parameter("tuple", "", 1)]
        public SubscriptionRangeItem Subscription { get; set; } = new();
    }

    [Event("SubscriptionCreated")]
    private class FunctionsSubscriptionCreatedEvent : IEventDTO
    {
        [Parameter("uint64", "subscriptionId", 1, true)]
        public ulong SubscriptionId { get; set; }

        [Parameter("address", "owner", 2, false)]
        public string Owner { get; set; } = string.Empty;
    }
}
