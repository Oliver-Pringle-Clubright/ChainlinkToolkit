using System.Numerics;
using ChainlinkToolkit.Blockchain.AbiDefinitions;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using ChainlinkToolkit.Data;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;
using Nethereum.Hex.HexConvertors.Extensions;
using Nethereum.Util;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Interacts with Chainlink VRF Coordinator V2.5 contracts for verifiable random number generation.
/// V2.5 uses uint256 subscription IDs (represented as strings to avoid overflow).
/// </summary>
public class VrfService : IVrfService
{
    private readonly EthereumClientManager _clientManager;
    private readonly SqlConnectionFactory _dbFactory;
    private readonly BlockCursorRepository _cursorRepo;
    private readonly IWalletService _walletService;
    private readonly ILogger<VrfService> _logger;

    public VrfService(
        EthereumClientManager clientManager,
        SqlConnectionFactory dbFactory,
        BlockCursorRepository cursorRepo,
        IWalletService walletService,
        ILogger<VrfService> logger)
    {
        _clientManager = clientManager;
        _dbFactory = dbFactory;
        _cursorRepo = cursorRepo;
        _walletService = walletService;
        _logger = logger;
    }

    private static BigInteger ParseSubId(string subscriptionId) =>
        BigInteger.Parse(subscriptionId);

    public async Task<VrfSubscriptionInfo> GetSubscriptionAsync(string subscriptionId, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var vrfAddress = config.VrfCoordinatorAddress
            ?? throw new InvalidOperationException($"VRF Coordinator address not configured for chain {chainId}.");

        var client = _clientManager.GetClient(chainId);
        var contract = client.Eth.GetContract(VrfCoordinatorAbi.Abi, vrfAddress);
        var getSubFunction = contract.GetFunction("getSubscription");

        var result = await getSubFunction.CallDeserializingToObjectAsync<GetSubscriptionOutput>(
            ParseSubId(subscriptionId));

        var linkBalance = UnitConversion.Convert.FromWei(result.Balance);
        var nativeBalance = UnitConversion.Convert.FromWei(result.NativeBalance);

        _logger.LogInformation(
            "VRF subscription {SubId} on chain {ChainId}: LINK={Link}, native={Native}, consumers={Count}",
            subscriptionId, chainId, linkBalance, nativeBalance, result.Consumers?.Count ?? 0);

        return new VrfSubscriptionInfo(
            subscriptionId,
            result.SubOwner,
            linkBalance,
            nativeBalance,
            result.Consumers ?? new List<string>(),
            chainId,
            DateTime.UtcNow);
    }

    public async Task<string> CreateSubscriptionAsync(int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var vrfAddress = config.VrfCoordinatorAddress
            ?? throw new InvalidOperationException($"VRF Coordinator address not configured for chain {chainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var contract = client.Eth.GetContract(VrfCoordinatorAbi.Abi, vrfAddress);

        var createSubFunction = contract.GetFunction("createSubscription");
        var txInput = createSubFunction.CreateTransactionInput(activeWallet.Address);
        txInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(txInput);
        var receipt = await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(txInput);

        // Parse the SubscriptionCreated event to get the subscription ID
        var subscriptionCreatedEvent = contract.GetEvent("SubscriptionCreated");
        var eventLogs = subscriptionCreatedEvent.DecodeAllEventsForEvent<SubscriptionCreatedEvent>(receipt.Logs);

        var subId = eventLogs.FirstOrDefault()?.Event.SubId
            ?? throw new InvalidOperationException("Failed to parse subscription ID from transaction receipt.");

        var subscriptionId = subId.ToString();

        _logger.LogInformation("Created VRF subscription {SubId} on chain {ChainId}", subscriptionId, chainId);

        // Store in DB
        await StoreSubscriptionAsync(subscriptionId, activeWallet.Address, chainId);

        return subscriptionId;
    }

    public async Task<TransactionResult> FundSubscriptionAsync(string subscriptionId, decimal linkAmount, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var vrfAddress = config.VrfCoordinatorAddress
            ?? throw new InvalidOperationException($"VRF Coordinator address not configured for chain {chainId}.");
        var linkAddress = config.LinkTokenAddress
            ?? throw new InvalidOperationException($"LINK token address not configured for chain {chainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var amountWei = UnitConversion.Convert.ToWei(linkAmount);

        // Use LINK's transferAndCall to fund the subscription
        // The data parameter encodes the subscription ID
        var linkContract = client.Eth.GetContract(LinkTokenAbi.Abi, linkAddress);
        var transferAndCallFunction = linkContract.GetFunction("transferAndCall");

        // Encode the subscription ID as bytes (uint256)
        var subIdBigInt = ParseSubId(subscriptionId);
        var subIdBytes = subIdBigInt.ToByteArray(isUnsigned: true, isBigEndian: true);
        var paddedSubIdBytes = new byte[32];
        Buffer.BlockCopy(subIdBytes, 0, paddedSubIdBytes, 32 - subIdBytes.Length, subIdBytes.Length);

        _logger.LogInformation("Funding VRF subscription {SubId} with {Amount} LINK on chain {ChainId}",
            subscriptionId, linkAmount, chainId);

        var fundTxInput = transferAndCallFunction.CreateTransactionInput(activeWallet.Address, vrfAddress, amountWei, paddedSubIdBytes);
        fundTxInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(fundTxInput);
        var receipt = await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(fundTxInput);

        return new TransactionResult(
            receipt.TransactionHash,
            receipt.Status?.Value == 1,
            (long)(receipt.GasUsed?.Value ?? 0),
            ContractAddress: null,
            chainId,
            DateTime.UtcNow);
    }

    public async Task<TransactionResult> FundSubscriptionWithNativeAsync(string subscriptionId, decimal nativeAmount, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var vrfAddress = config.VrfCoordinatorAddress
            ?? throw new InvalidOperationException($"VRF Coordinator address not configured for chain {chainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var amountWei = UnitConversion.Convert.ToWei(nativeAmount);

        var contract = client.Eth.GetContract(VrfCoordinatorAbi.Abi, vrfAddress);
        var fundNativeFunction = contract.GetFunction("fundSubscriptionWithNative");

        _logger.LogInformation("Funding VRF subscription {SubId} with {Amount} native on chain {ChainId}",
            subscriptionId, nativeAmount, chainId);

        var txInput = fundNativeFunction.CreateTransactionInput(activeWallet.Address, ParseSubId(subscriptionId));
        txInput.Value = new Nethereum.Hex.HexTypes.HexBigInteger(amountWei);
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

    public async Task<TransactionResult> AddConsumerAsync(string subscriptionId, string consumerAddress, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var vrfAddress = config.VrfCoordinatorAddress
            ?? throw new InvalidOperationException($"VRF Coordinator address not configured for chain {chainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var contract = client.Eth.GetContract(VrfCoordinatorAbi.Abi, vrfAddress);

        var addConsumerFunction = contract.GetFunction("addConsumer");

        _logger.LogInformation("Adding consumer {Consumer} to VRF subscription {SubId} on chain {ChainId}",
            consumerAddress, subscriptionId, chainId);

        var addTxInput = addConsumerFunction.CreateTransactionInput(activeWallet.Address, ParseSubId(subscriptionId), consumerAddress);
        addTxInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(addTxInput);
        var receipt = await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(addTxInput);

        return new TransactionResult(
            receipt.TransactionHash,
            receipt.Status?.Value == 1,
            (long)(receipt.GasUsed?.Value ?? 0),
            ContractAddress: null,
            chainId,
            DateTime.UtcNow);
    }

    public async Task<TransactionResult> RemoveConsumerAsync(string subscriptionId, string consumerAddress, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var vrfAddress = config.VrfCoordinatorAddress
            ?? throw new InvalidOperationException($"VRF Coordinator address not configured for chain {chainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var contract = client.Eth.GetContract(VrfCoordinatorAbi.Abi, vrfAddress);

        var removeConsumerFunction = contract.GetFunction("removeConsumer");

        _logger.LogInformation("Removing consumer {Consumer} from VRF subscription {SubId} on chain {ChainId}",
            consumerAddress, subscriptionId, chainId);

        var removeTxInput = removeConsumerFunction.CreateTransactionInput(activeWallet.Address, ParseSubId(subscriptionId), consumerAddress);
        removeTxInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(removeTxInput);
        var receipt = await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(removeTxInput);

        return new TransactionResult(
            receipt.TransactionHash,
            receipt.Status?.Value == 1,
            (long)(receipt.GasUsed?.Value ?? 0),
            ContractAddress: null,
            chainId,
            DateTime.UtcNow);
    }

    public async Task<VrfRequestResult> RequestRandomnessAsync(
        string subscriptionId, string keyHash, uint numWords, uint callbackGasLimit, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var vrfAddress = config.VrfCoordinatorAddress
            ?? throw new InvalidOperationException($"VRF Coordinator address not configured for chain {chainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var contract = client.Eth.GetContract(VrfCoordinatorAbi.Abi, vrfAddress);

        var requestFunction = contract.GetFunction("requestRandomWords");

        // Build the VRFV2PlusClient.RandomWordsRequest struct as a tuple
        var keyHashBytes = keyHash.HexToByteArray();
        var requestParams = new object[]
        {
            new object[]
            {
                keyHashBytes,                           // keyHash
                ParseSubId(subscriptionId),             // subId
                (ushort)3,                              // requestConfirmations
                callbackGasLimit,                       // callbackGasLimit
                numWords,                               // numWords
                Array.Empty<byte>()                     // extraArgs (empty = pay with LINK)
            }
        };

        _logger.LogInformation(
            "Requesting {NumWords} random words for subscription {SubId} on chain {ChainId}",
            numWords, subscriptionId, chainId);

        var requestTxInput = requestFunction.CreateTransactionInput(activeWallet.Address, requestParams);
        requestTxInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(requestTxInput);
        var receipt = await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(requestTxInput);

        // Parse the RandomWordsRequested event to get the request ID
        var requestEvent = contract.GetEvent("RandomWordsRequested");
        var eventLogs = requestEvent.DecodeAllEventsForEvent<RandomWordsRequestedEvent>(receipt.Logs);
        var requestId = eventLogs.FirstOrDefault()?.Event.RequestId ?? BigInteger.Zero;

        var result = new VrfRequestResult(
            "0x" + requestId.ToString("x64"),
            receipt.TransactionHash,
            subscriptionId,
            numWords,
            chainId);

        _logger.LogInformation("VRF request submitted: {RequestId}", result.RequestId);

        return result;
    }

    public async Task<List<VrfSubscriptionInfo>> DiscoverSubscriptionsByOwnerAsync(string ownerAddress, int chainId)
    {
        return await DiscoverSubscriptionsForOwnersAsync(new[] { ownerAddress }, chainId);
    }

    public async Task<List<VrfSubscriptionInfo>> DiscoverSubscriptionsForOwnersAsync(IReadOnlyList<string> ownerAddresses, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var vrfAddress = config.VrfCoordinatorAddress;
        if (string.IsNullOrEmpty(vrfAddress))
            return new List<VrfSubscriptionInfo>();

        var client = _clientManager.GetClient(chainId);
        var contract = client.Eth.GetContract(VrfCoordinatorAbi.Abi, vrfAddress);
        var subscriptionCreatedEvent = contract.GetEvent("SubscriptionCreated");

        var latestBlock = await client.Eth.Blocks.GetBlockNumber.SendRequestAsync();
        var currentBlock = (long)latestBlock.Value;
        const long chunkSize = 49_999;
        const long scanWindow = 500_000;

        // Always scan the last 500k blocks to catch subscriptions from any wallet
        var startBlock = Math.Max(0, currentBlock - scanWindow);

        var ownerSet = new HashSet<string>(ownerAddresses, StringComparer.OrdinalIgnoreCase);
        var matchedLogs = new List<Nethereum.Contracts.EventLog<SubscriptionCreatedEvent>>();

        for (var from = startBlock; from <= currentBlock; from += chunkSize)
        {
            var to = Math.Min(from + chunkSize - 1, currentBlock);
            try
            {
                var filterInput = subscriptionCreatedEvent.CreateFilterInput(
                    fromBlock: new Nethereum.RPC.Eth.DTOs.BlockParameter((ulong)from),
                    toBlock: new Nethereum.RPC.Eth.DTOs.BlockParameter((ulong)to));

                var logs = await subscriptionCreatedEvent.GetAllChangesAsync<SubscriptionCreatedEvent>(filterInput);
                matchedLogs.AddRange(logs.Where(l => ownerSet.Contains(l.Event.Owner)));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error scanning blocks {From}-{To} on chain {ChainId}", from, to, chainId);
                break;
            }
        }

        _logger.LogInformation("Discovered {Count} VRF subscriptions for {OwnerCount} owners on chain {ChainId}",
            matchedLogs.Count, ownerAddresses.Count, chainId);

        var results = new List<VrfSubscriptionInfo>();
        foreach (var log in matchedLogs)
        {
            var subId = log.Event.SubId.ToString();
            try
            {
                var info = await GetSubscriptionAsync(subId, chainId);
                results.Add(info);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to query VRF subscription {SubId} on chain {ChainId}", subId, chainId);
            }
        }

        return results;
    }

    public async Task<TransactionResult> CancelSubscriptionAsync(string subscriptionId, string receivingAddress, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var vrfAddress = config.VrfCoordinatorAddress
            ?? throw new InvalidOperationException($"VRF Coordinator address not configured for chain {chainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var contract = client.Eth.GetContract(VrfCoordinatorAbi.Abi, vrfAddress);

        var cancelFunction = contract.GetFunction("cancelSubscription");

        _logger.LogInformation("Canceling VRF subscription {SubId} on chain {ChainId}, refund to {To}",
            subscriptionId, chainId, receivingAddress);

        var txInput = cancelFunction.CreateTransactionInput(activeWallet.Address, ParseSubId(subscriptionId), receivingAddress);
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

    public async Task<List<VrfConsumerDetail>> GetConsumerDetailsAsync(string subscriptionId, List<string> consumers, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var vrfAddress = config.VrfCoordinatorAddress;
        if (string.IsNullOrEmpty(vrfAddress) || consumers.Count == 0)
            return consumers.Select(c => new VrfConsumerDetail(c, null, 0, 0, 0, 0, null)).ToList();

        var client = _clientManager.GetClient(chainId);
        var contract = client.Eth.GetContract(VrfCoordinatorAbi.Abi, vrfAddress);

        var latestBlock = await client.Eth.Blocks.GetBlockNumber.SendRequestAsync();
        var currentBlock = (long)latestBlock.Value;
        const long chunkSize = 49_999;
        const long scanWindow = 500_000;
        var startBlock = Math.Max(0, currentBlock - scanWindow);

        var subIdBigInt = ParseSubId(subscriptionId);

        // Scan SubscriptionConsumerAdded events for date added
        var consumerAddedEvent = contract.GetEvent("SubscriptionConsumerAdded");
        var addedDates = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        // Scan RandomWordsRequested events for request counts per consumer
        var requestedEvent = contract.GetEvent("RandomWordsRequested");
        var requestsBySender = new Dictionary<string, List<BigInteger>>(StringComparer.OrdinalIgnoreCase);

        // Scan RandomWordsFulfilled events for fulfillment data
        var fulfilledEvent = contract.GetEvent("RandomWordsFulfilled");
        var fulfillments = new List<Nethereum.Contracts.EventLog<RandomWordsFulfilledEvent>>();

        for (var from = startBlock; from <= currentBlock; from += chunkSize)
        {
            var to = Math.Min(from + chunkSize - 1, currentBlock);
            try
            {
                // Consumer added events (filtered by subId)
                var addedFilter = consumerAddedEvent.CreateFilterInput(
                    fromBlock: new Nethereum.RPC.Eth.DTOs.BlockParameter((ulong)from),
                    toBlock: new Nethereum.RPC.Eth.DTOs.BlockParameter((ulong)to));
                var addedLogs = await consumerAddedEvent.GetAllChangesAsync<SubscriptionConsumerAddedEvent>(addedFilter);
                foreach (var log in addedLogs.Where(l => l.Event.SubId == subIdBigInt))
                {
                    if (!addedDates.ContainsKey(log.Event.Consumer))
                    {
                        // Get block timestamp
                        var block = await client.Eth.Blocks.GetBlockWithTransactionsByNumber
                            .SendRequestAsync(new Nethereum.RPC.Eth.DTOs.BlockParameter(log.Log.BlockNumber));
                        addedDates[log.Event.Consumer] = DateTimeOffset.FromUnixTimeSeconds((long)block.Timestamp.Value).UtcDateTime;
                    }
                }

                // Request events (filtered by subId via indexed param)
                var reqFilter = requestedEvent.CreateFilterInput(
                    fromBlock: new Nethereum.RPC.Eth.DTOs.BlockParameter((ulong)from),
                    toBlock: new Nethereum.RPC.Eth.DTOs.BlockParameter((ulong)to));
                var reqLogs = await requestedEvent.GetAllChangesAsync<RandomWordsRequestedEvent>(reqFilter);
                foreach (var log in reqLogs.Where(l => l.Event.SubId == subIdBigInt))
                {
                    if (!requestsBySender.ContainsKey(log.Event.Sender))
                        requestsBySender[log.Event.Sender] = new List<BigInteger>();
                    requestsBySender[log.Event.Sender].Add(log.Event.RequestId);
                }

                // Fulfillment events (filtered by subId via indexed param)
                var fulFilter = fulfilledEvent.CreateFilterInput(
                    fromBlock: new Nethereum.RPC.Eth.DTOs.BlockParameter((ulong)from),
                    toBlock: new Nethereum.RPC.Eth.DTOs.BlockParameter((ulong)to));
                var fulLogs = await fulfilledEvent.GetAllChangesAsync<RandomWordsFulfilledEvent>(fulFilter);
                fulfillments.AddRange(fulLogs.Where(l => l.Event.SubId == subIdBigInt));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error scanning consumer details blocks {From}-{To} on chain {ChainId}", from, to, chainId);
                break;
            }
        }

        // Build a lookup of fulfillments by requestId
        var fulfillmentByRequestId = fulfillments
            .GroupBy(f => f.Event.RequestId)
            .ToDictionary(g => g.Key, g => g.First());

        var results = new List<VrfConsumerDetail>();
        foreach (var consumer in consumers)
        {
            addedDates.TryGetValue(consumer, out var dateAdded);
            requestsBySender.TryGetValue(consumer, out var requestIds);

            var totalRequests = requestIds?.Count ?? 0;
            var totalFulfillments = 0;
            decimal totalSpentLink = 0;
            decimal totalSpentNative = 0;
            DateTime? lastFulfillment = null;

            if (requestIds != null)
            {
                foreach (var reqId in requestIds)
                {
                    if (fulfillmentByRequestId.TryGetValue(reqId, out var ful))
                    {
                        totalFulfillments++;
                        var payment = Nethereum.Util.UnitConversion.Convert.FromWei(ful.Event.Payment);
                        if (ful.Event.NativePayment)
                            totalSpentNative += payment;
                        else
                            totalSpentLink += payment;

                        // Get fulfillment timestamp
                        if (lastFulfillment == null)
                        {
                            try
                            {
                                var block = await client.Eth.Blocks.GetBlockWithTransactionsByNumber
                                    .SendRequestAsync(new Nethereum.RPC.Eth.DTOs.BlockParameter(ful.Log.BlockNumber));
                                lastFulfillment = DateTimeOffset.FromUnixTimeSeconds((long)block.Timestamp.Value).UtcDateTime;
                            }
                            catch (Exception ex) { _logger.LogDebug(ex, "Failed to fetch fulfillment block timestamp"); }
                        }
                    }
                }
            }

            results.Add(new VrfConsumerDetail(
                consumer,
                dateAdded == default ? null : dateAdded,
                totalRequests,
                totalFulfillments,
                totalSpentLink,
                totalSpentNative,
                lastFulfillment));
        }

        return results;
    }

    private async Task StoreSubscriptionAsync(string subscriptionId, string owner, int chainId)
    {
        try
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                INSERT INTO VrfSubscriptions (SubscriptionId, Owner, LinkBalance, ChainId, LastChecked)
                VALUES (@SubId, @Owner, 0, @ChainId, SYSUTCDATETIME())", conn);
            cmd.Parameters.AddWithValue("@SubId", subscriptionId);
            cmd.Parameters.AddWithValue("@Owner", owner);
            cmd.Parameters.AddWithValue("@ChainId", chainId);

            await cmd.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to store VRF subscription {SubId}", subscriptionId);
        }
    }

    [FunctionOutput]
    private class GetSubscriptionOutput : IFunctionOutputDTO
    {
        [Parameter("uint96", "balance", 1)]
        public BigInteger Balance { get; set; }

        [Parameter("uint96", "nativeBalance", 2)]
        public BigInteger NativeBalance { get; set; }

        [Parameter("uint64", "reqCount", 3)]
        public ulong ReqCount { get; set; }

        [Parameter("address", "subOwner", 4)]
        public string SubOwner { get; set; } = string.Empty;

        [Parameter("address[]", "consumers", 5)]
        public List<string> Consumers { get; set; } = new();
    }

    [Event("SubscriptionCreated")]
    private class SubscriptionCreatedEvent : IEventDTO
    {
        [Parameter("uint256", "subId", 1, true)]
        public BigInteger SubId { get; set; }

        [Parameter("address", "owner", 2, false)]
        public string Owner { get; set; } = string.Empty;
    }

    [Event("RandomWordsRequested")]
    private class RandomWordsRequestedEvent : IEventDTO
    {
        [Parameter("uint256", "requestId", 1, true)]
        public BigInteger RequestId { get; set; }

        [Parameter("uint256", "preSeed", 2, false)]
        public BigInteger PreSeed { get; set; }

        [Parameter("uint256", "subId", 3, true)]
        public BigInteger SubId { get; set; }

        [Parameter("uint16", "minimumRequestConfirmations", 4, false)]
        public ushort MinimumRequestConfirmations { get; set; }

        [Parameter("uint32", "callbackGasLimit", 5, false)]
        public uint CallbackGasLimit { get; set; }

        [Parameter("uint32", "numWords", 6, false)]
        public uint NumWords { get; set; }

        [Parameter("bytes", "extraArgs", 7, false)]
        public byte[] ExtraArgs { get; set; } = Array.Empty<byte>();

        [Parameter("address", "sender", 8, true)]
        public string Sender { get; set; } = string.Empty;
    }

    [Event("SubscriptionConsumerAdded")]
    private class SubscriptionConsumerAddedEvent : IEventDTO
    {
        [Parameter("uint256", "subId", 1, true)]
        public BigInteger SubId { get; set; }

        [Parameter("address", "consumer", 2, false)]
        public string Consumer { get; set; } = string.Empty;
    }

    [Event("RandomWordsFulfilled")]
    private class RandomWordsFulfilledEvent : IEventDTO
    {
        [Parameter("uint256", "requestId", 1, true)]
        public BigInteger RequestId { get; set; }

        [Parameter("uint256", "outputSeed", 2, false)]
        public BigInteger OutputSeed { get; set; }

        [Parameter("uint256", "subId", 3, true)]
        public BigInteger SubId { get; set; }

        [Parameter("uint96", "payment", 4, false)]
        public BigInteger Payment { get; set; }

        [Parameter("bool", "nativePayment", 5, false)]
        public bool NativePayment { get; set; }

        [Parameter("bool", "success", 6, false)]
        public bool Success { get; set; }

        [Parameter("bool", "onlyPremium", 7, false)]
        public bool OnlyPremium { get; set; }
    }
}
