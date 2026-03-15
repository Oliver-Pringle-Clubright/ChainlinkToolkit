using System.Numerics;
using ChainlinkToolkit.Blockchain.AbiDefinitions;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using ChainlinkToolkit.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;
using Nethereum.Hex.HexTypes;
using Nethereum.Util;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Manages cross-chain messaging via Chainlink CCIP — fee estimation, message sending,
/// token transfers, and lane availability checking.
/// </summary>
public class CcipService : ICcipService
{
    private readonly EthereumClientManager _clientManager;
    private readonly ToolkitSettings _settings;
    private readonly SqlConnectionFactory _dbFactory;
    private readonly IWalletService _walletService;
    private readonly ILogger<CcipService> _logger;

    public CcipService(
        EthereumClientManager clientManager,
        IOptions<ToolkitSettings> settings,
        SqlConnectionFactory dbFactory,
        IWalletService walletService,
        ILogger<CcipService> logger)
    {
        _clientManager = clientManager;
        _settings = settings.Value;
        _dbFactory = dbFactory;
        _walletService = walletService;
        _logger = logger;
    }

    public async Task<CcipFeeEstimate> EstimateFeeAsync(
        int sourceChainId, int destChainId, string receiver, byte[]? data = null)
    {
        var sourceConfig = _clientManager.GetNetworkConfigOrThrow(sourceChainId);
        var destConfig = _clientManager.GetNetworkConfigOrThrow(destChainId);
        var routerAddress = sourceConfig.CcipRouterAddress
            ?? throw new InvalidOperationException($"CCIP Router address not configured for chain {sourceChainId}.");

        var client = _clientManager.GetClient(sourceChainId);
        var contract = client.Eth.GetContract(CcipRouterAbi.Abi, routerAddress);
        var getFeeFunction = contract.GetFunction("getFee");

        // Build EVM2AnyMessage struct
        var message = BuildCcipMessage(receiver, data ?? Array.Empty<byte>(),
            Array.Empty<object>(), payInLink: false);

        // Get fee paying in native token
        var nativeFeeWei = await getFeeFunction.CallAsync<BigInteger>(
            destConfig.CcipChainSelector, message);
        var nativeFee = UnitConversion.Convert.FromWei(nativeFeeWei);

        // Get fee paying in LINK
        var linkMessage = BuildCcipMessage(receiver, data ?? Array.Empty<byte>(),
            Array.Empty<object>(), payInLink: true, linkTokenAddress: sourceConfig.LinkTokenAddress);
        var linkFeeWei = await getFeeFunction.CallAsync<BigInteger>(
            destConfig.CcipChainSelector, linkMessage);
        var linkFee = UnitConversion.Convert.FromWei(linkFeeWei);

        _logger.LogInformation(
            "CCIP fee estimate {Source}->{Dest}: {NativeFee} native, {LinkFee} LINK",
            sourceConfig.Name, destConfig.Name, nativeFee, linkFee);

        return new CcipFeeEstimate(linkFee, nativeFee, sourceConfig.Name, destConfig.Name);
    }

    public async Task<CcipSendResult> SendMessageAsync(
        int sourceChainId, int destChainId, string receiver, byte[] data, bool payInLink = false)
    {
        return await SendCcipMessageInternalAsync(
            sourceChainId, destChainId, receiver, data,
            tokenAddress: null, tokenAmount: 0, payInLink);
    }

    public async Task<CcipSendResult> SendMessageWithTokensAsync(
        int sourceChainId, int destChainId, string receiver, byte[] data,
        string tokenAddress, decimal amount, bool payInLink = false)
    {
        return await SendCcipMessageInternalAsync(
            sourceChainId, destChainId, receiver, data,
            tokenAddress, amount, payInLink);
    }

    public async Task<CcipMessageStatus> GetMessageStatusAsync(
        string messageId, int sourceChainId, int destChainId)
    {
        // Check the database for stored message status
        using var conn = _dbFactory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = new SqlCommand(@"
            SELECT MessageId, SourceChainId, DestChainId, Status, TransactionHash, SentAt, CompletedAt
            FROM CcipMessages
            WHERE MessageId = @MessageId", conn);
        cmd.Parameters.AddWithValue("@MessageId", messageId);

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            var sourceConfig = _clientManager.GetNetworkConfig(reader.GetInt32(1));
            var destConfig = _clientManager.GetNetworkConfig(reader.GetInt32(2));

            return new CcipMessageStatus(
                reader.GetString(0),
                sourceConfig?.Name ?? reader.GetInt32(1).ToString(),
                destConfig?.Name ?? reader.GetInt32(2).ToString(),
                reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetDateTime(5),
                reader.IsDBNull(6) ? null : reader.GetDateTime(6));
        }

        // If not found in DB, return an unknown status
        var srcConfig = _clientManager.GetNetworkConfig(sourceChainId);
        var dstConfig = _clientManager.GetNetworkConfig(destChainId);

        return new CcipMessageStatus(
            messageId,
            srcConfig?.Name ?? sourceChainId.ToString(),
            dstConfig?.Name ?? destChainId.ToString(),
            "Unknown",
            TransactionHash: null,
            DateTime.UtcNow,
            CompletedAt: null);
    }

    public async Task<bool> CheckLaneAsync(int sourceChainId, int destChainId)
    {
        var sourceConfig = _clientManager.GetNetworkConfigOrThrow(sourceChainId);
        var destConfig = _clientManager.GetNetworkConfigOrThrow(destChainId);

        var routerAddress = sourceConfig.CcipRouterAddress;
        if (string.IsNullOrEmpty(routerAddress))
            return false;

        var client = _clientManager.GetClient(sourceChainId);
        var contract = client.Eth.GetContract(CcipRouterAbi.Abi, routerAddress);
        var isChainSupportedFunction = contract.GetFunction("isChainSupported");

        try
        {
            var isSupported = await isChainSupportedFunction.CallAsync<bool>(destConfig.CcipChainSelector);
            _logger.LogDebug("CCIP lane {Source}->{Dest}: {Supported}",
                sourceConfig.Name, destConfig.Name, isSupported);
            return isSupported;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to check CCIP lane {Source}->{Dest}",
                sourceConfig.Name, destConfig.Name);
            return false;
        }
    }

    public Task<IReadOnlyList<CcipLane>> ListLanesAsync()
    {
        // Build lane list from configured networks that have CCIP routers
        var lanes = new List<CcipLane>();
        var ccipNetworks = _settings.Networks.Values
            .Where(n => !string.IsNullOrEmpty(n.CcipRouterAddress) && n.CcipChainSelector > 0)
            .ToList();

        foreach (var source in ccipNetworks)
        {
            foreach (var dest in ccipNetworks)
            {
                if (source.ChainId != dest.ChainId)
                {
                    lanes.Add(new CcipLane(
                        source.Name,
                        source.ChainId,
                        dest.Name,
                        dest.ChainId,
                        IsActive: true));
                }
            }
        }

        return Task.FromResult<IReadOnlyList<CcipLane>>(lanes.AsReadOnly());
    }

    private async Task<CcipSendResult> SendCcipMessageInternalAsync(
        int sourceChainId, int destChainId, string receiver, byte[] data,
        string? tokenAddress, decimal tokenAmount, bool payInLink)
    {
        var sourceConfig = _clientManager.GetNetworkConfigOrThrow(sourceChainId);
        var destConfig = _clientManager.GetNetworkConfigOrThrow(destChainId);
        var routerAddress = sourceConfig.CcipRouterAddress
            ?? throw new InvalidOperationException($"CCIP Router address not configured for chain {sourceChainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(sourceChainId, activeWallet.PrivateKey);

        // Build token amounts array
        var tokenAmounts = Array.Empty<object>();
        if (!string.IsNullOrEmpty(tokenAddress) && tokenAmount > 0)
        {
            var amountWei = UnitConversion.Convert.ToWei(tokenAmount);

            // Approve router to spend tokens
            var tokenContract = client.Eth.GetContract(Erc20Abi.Abi, tokenAddress);
            var approveFunction = tokenContract.GetFunction("approve");
            var approveTxInput = approveFunction.CreateTransactionInput(activeWallet.Address, routerAddress, amountWei);
            approveTxInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(approveTxInput);
            await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(approveTxInput);

            tokenAmounts = new object[]
            {
                new object[] { tokenAddress, amountWei }
            };
        }

        var message = BuildCcipMessage(receiver, data, tokenAmounts, payInLink,
            payInLink ? sourceConfig.LinkTokenAddress : null);

        // Get fee
        var contract = client.Eth.GetContract(CcipRouterAbi.Abi, routerAddress);
        var getFeeFunction = contract.GetFunction("getFee");
        var feeWei = await getFeeFunction.CallAsync<BigInteger>(destConfig.CcipChainSelector, message);

        // If paying in LINK, approve LINK spend for the fee
        if (payInLink && !string.IsNullOrEmpty(sourceConfig.LinkTokenAddress))
        {
            var linkContract = client.Eth.GetContract(LinkTokenAbi.Abi, sourceConfig.LinkTokenAddress);
            var approveFunction = linkContract.GetFunction("approve");
            var linkApproveTxInput = approveFunction.CreateTransactionInput(activeWallet.Address, routerAddress, feeWei);
            linkApproveTxInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(linkApproveTxInput);
            await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(linkApproveTxInput);
        }

        // Send the message
        var ccipSendFunction = contract.GetFunction("ccipSend");

        _logger.LogInformation(
            "Sending CCIP message from {Source} to {Dest}, receiver={Receiver}, payInLink={PayInLink}",
            sourceConfig.Name, destConfig.Name, receiver, payInLink);

        Nethereum.RPC.Eth.DTOs.TransactionReceipt receipt;
        if (payInLink)
        {
            var ccipTxInput = ccipSendFunction.CreateTransactionInput(
                activeWallet.Address,
                destConfig.CcipChainSelector, message);
            ccipTxInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(ccipTxInput);
            receipt = await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(ccipTxInput);
        }
        else
        {
            // Nethereum 5.x no longer has an overload that accepts (from, value, args).
            // Build a TransactionInput with the ETH value and send manually.
            var txInput = ccipSendFunction.CreateTransactionInput(
                activeWallet.Address,
                destConfig.CcipChainSelector, message);
            txInput.Value = new HexBigInteger(feeWei);

            var txHash = await client.Eth.TransactionManager.SendTransactionAsync(txInput);
            receipt = await client.Eth.Transactions.GetTransactionReceipt
                .SendRequestAsync(txHash);

            // Poll until the receipt is available (transaction mined)
            while (receipt == null)
            {
                await Task.Delay(1000);
                receipt = await client.Eth.Transactions.GetTransactionReceipt
                    .SendRequestAsync(txHash);
            }
        }

        // Parse MessageSent event for message ID
        var messageSentEvent = contract.GetEvent("MessageSent");
        var eventLogs = messageSentEvent.DecodeAllEventsForEvent<MessageSentEvent>(receipt.Logs);
        var messageId = eventLogs.FirstOrDefault()?.Event.MessageId ?? new byte[32];
        var messageIdHex = "0x" + BitConverter.ToString(messageId).Replace("-", "").ToLowerInvariant();

        // Store in DB
        await StoreCcipMessageAsync(messageIdHex, sourceChainId, destChainId, receipt.TransactionHash);

        var result = new CcipSendResult(messageIdHex, receipt.TransactionHash, sourceChainId, destChainId);
        _logger.LogInformation("CCIP message sent: {MessageId}", messageIdHex);

        return result;
    }

    private static object[] BuildCcipMessage(
        string receiver, byte[] data, object[] tokenAmounts,
        bool payInLink, string? linkTokenAddress = null)
    {
        // EVM2AnyMessage struct: (bytes receiver, bytes data, EVMTokenAmount[] tokenAmounts, address feeToken, bytes extraArgs)
        var feeToken = payInLink && !string.IsNullOrEmpty(linkTokenAddress)
            ? linkTokenAddress
            : "0x0000000000000000000000000000000000000000"; // address(0) = pay in native

        return new object[]
        {
            System.Text.Encoding.UTF8.GetBytes(receiver).Length == 42
                ? HexToBytes(receiver)
                : System.Text.Encoding.UTF8.GetBytes(receiver),
            data,
            tokenAmounts,
            feeToken,
            Array.Empty<byte>() // extraArgs
        };
    }

    private static byte[] HexToBytes(string hex)
    {
        if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            hex = hex[2..];

        var bytes = new byte[hex.Length / 2];
        for (int i = 0; i < bytes.Length; i++)
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        return bytes;
    }

    private async Task StoreCcipMessageAsync(
        string messageId, int sourceChainId, int destChainId, string txHash)
    {
        try
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                INSERT INTO CcipMessages (MessageId, SourceChainId, DestChainId, Status, TransactionHash, SentAt)
                VALUES (@MessageId, @SourceChainId, @DestChainId, 'Sent', @TxHash, SYSUTCDATETIME())", conn);
            cmd.Parameters.AddWithValue("@MessageId", messageId);
            cmd.Parameters.AddWithValue("@SourceChainId", sourceChainId);
            cmd.Parameters.AddWithValue("@DestChainId", destChainId);
            cmd.Parameters.AddWithValue("@TxHash", txHash);

            await cmd.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to store CCIP message {MessageId}", messageId);
        }
    }

    [Event("MessageSent")]
    private class MessageSentEvent : IEventDTO
    {
        [Parameter("bytes32", "messageId", 1, true)]
        public byte[] MessageId { get; set; } = new byte[32];

        [Parameter("uint64", "sourceChainSelector", 2, true)]
        public ulong SourceChainSelector { get; set; }

        [Parameter("address", "sender", 3, false)]
        public string Sender { get; set; } = string.Empty;

        [Parameter("address", "feeToken", 4, false)]
        public string FeeToken { get; set; } = string.Empty;

        [Parameter("uint256", "feeTokenAmount", 5, false)]
        public BigInteger FeeTokenAmount { get; set; }
    }
}
