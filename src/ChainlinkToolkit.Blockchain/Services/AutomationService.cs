using System.Numerics;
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
/// Manages Chainlink Automation upkeeps — registration, funding, pausing, and monitoring.
/// Uses the Automation Registry for state queries and the Registrar for new registrations.
/// </summary>
public class AutomationService : IAutomationService
{
    private readonly EthereumClientManager _clientManager;
    private readonly SqlConnectionFactory _dbFactory;
    private readonly IWalletService _walletService;
    private readonly ILogger<AutomationService> _logger;

    public AutomationService(
        EthereumClientManager clientManager,
        SqlConnectionFactory dbFactory,
        IWalletService walletService,
        ILogger<AutomationService> logger)
    {
        _clientManager = clientManager;
        _dbFactory = dbFactory;
        _walletService = walletService;
        _logger = logger;
    }

    public async Task<UpkeepRegistrationResult> RegisterUpkeepAsync(
        string name, string targetAddress, uint gasLimit, decimal linkFunding,
        byte[] checkData, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var registrarAddress = config.AutomationRegistrarAddress
            ?? throw new InvalidOperationException($"Automation Registrar address not configured for chain {chainId}.");
        var linkAddress = config.LinkTokenAddress
            ?? throw new InvalidOperationException($"LINK token address not configured for chain {chainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var fundingAmount = UnitConversion.Convert.ToWei(linkFunding);

        // First, approve the registrar to spend LINK
        var linkContract = client.Eth.GetContract(LinkTokenAbi.Abi, linkAddress);
        var approveFunction = linkContract.GetFunction("approve");
        var approveTxInput = approveFunction.CreateTransactionInput(activeWallet.Address, registrarAddress, fundingAmount);
        approveTxInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(approveTxInput);
        await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(approveTxInput);

        // Register the upkeep via the Registrar
        var registrarContract = client.Eth.GetContract(AutomationRegistryAbi.RegistrarAbi, registrarAddress);
        var registerFunction = registrarContract.GetFunction("registerUpkeep");

        // Build RegistrationParams struct
        var registrationParams = new object[]
        {
            new object[]
            {
                name,                               // name
                Array.Empty<byte>(),                // encryptedEmail
                targetAddress,                      // upkeepContract
                gasLimit,                           // gasLimit
                activeWallet.Address,               // adminAddress
                (byte)0,                            // triggerType (conditional)
                checkData,                          // checkData
                Array.Empty<byte>(),                // triggerConfig
                Array.Empty<byte>(),                // offchainConfig
                fundingAmount                       // amount (uint96)
            }
        };

        _logger.LogInformation(
            "Registering upkeep '{Name}' targeting {Target} with {GasLimit} gas on chain {ChainId}",
            name, targetAddress, gasLimit, chainId);

        var registerTxInput = registerFunction.CreateTransactionInput(activeWallet.Address, registrationParams);
        registerTxInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(registerTxInput);
        var receipt = await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(registerTxInput);

        // Parse RegistrationApproved event for upkeep ID
        var registrationEvent = registrarContract.GetEvent("RegistrationApproved");
        var eventLogs = registrationEvent.DecodeAllEventsForEvent<RegistrationApprovedEvent>(receipt.Logs);
        var upkeepId = eventLogs.FirstOrDefault()?.Event.Id ?? BigInteger.Zero;
        var upkeepIdStr = upkeepId.ToString();

        _logger.LogInformation("Upkeep registered with ID {UpkeepId}", upkeepIdStr);

        // Store in DB
        await StoreUpkeepAsync(upkeepIdStr, targetAddress, activeWallet.Address, chainId);

        return new UpkeepRegistrationResult(upkeepIdStr, receipt.TransactionHash, chainId);
    }

    public async Task<UpkeepInfo> GetUpkeepAsync(string upkeepId, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var registryAddress = config.AutomationRegistryAddress
            ?? throw new InvalidOperationException($"Automation Registry address not configured for chain {chainId}.");

        var client = _clientManager.GetClient(chainId);
        var contract = client.Eth.GetContract(AutomationRegistryAbi.Abi, registryAddress);
        var getUpkeepFunction = contract.GetFunction("getUpkeep");

        var result = await getUpkeepFunction.CallDeserializingToObjectAsync<GetUpkeepOutput>(
            BigInteger.Parse(upkeepId));

        var balance = UnitConversion.Convert.FromWei(result.Balance);

        return new UpkeepInfo(
            upkeepId,
            result.Target,
            balance,
            result.Admin,
            result.ExecuteGas,
            result.Paused,
            result.LastPerformBlockNumber,
            chainId);
    }

    public async Task<TransactionResult> FundUpkeepAsync(string upkeepId, decimal linkAmount, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var registryAddress = config.AutomationRegistryAddress
            ?? throw new InvalidOperationException($"Automation Registry address not configured for chain {chainId}.");
        var linkAddress = config.LinkTokenAddress
            ?? throw new InvalidOperationException($"LINK token address not configured for chain {chainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var amountWei = UnitConversion.Convert.ToWei(linkAmount);

        // Approve LINK spend
        var linkContract = client.Eth.GetContract(LinkTokenAbi.Abi, linkAddress);
        var approveFunction = linkContract.GetFunction("approve");
        var approveTxInput = approveFunction.CreateTransactionInput(activeWallet.Address, registryAddress, amountWei);
        approveTxInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(approveTxInput);
        await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(approveTxInput);

        // Add funds to upkeep
        var registryContract = client.Eth.GetContract(AutomationRegistryAbi.Abi, registryAddress);
        var addFundsFunction = registryContract.GetFunction("addFunds");

        _logger.LogInformation("Funding upkeep {UpkeepId} with {Amount} LINK on chain {ChainId}",
            upkeepId, linkAmount, chainId);

        var addFundsTxInput = addFundsFunction.CreateTransactionInput(
            activeWallet.Address,
            BigInteger.Parse(upkeepId), amountWei);
        addFundsTxInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(addFundsTxInput);
        var receipt = await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(addFundsTxInput);

        return new TransactionResult(
            receipt.TransactionHash,
            receipt.Status?.Value == 1,
            (long)(receipt.GasUsed?.Value ?? 0),
            ContractAddress: null,
            chainId,
            DateTime.UtcNow);
    }

    public async Task<TransactionResult> PauseUpkeepAsync(string upkeepId, int chainId)
    {
        return await ExecuteUpkeepAction("pauseUpkeep", upkeepId, chainId);
    }

    public async Task<TransactionResult> UnpauseUpkeepAsync(string upkeepId, int chainId)
    {
        return await ExecuteUpkeepAction("unpauseUpkeep", upkeepId, chainId);
    }

    public async Task<TransactionResult> CancelUpkeepAsync(string upkeepId, int chainId)
    {
        return await ExecuteUpkeepAction("cancelUpkeep", upkeepId, chainId);
    }

    public async Task<IReadOnlyList<UpkeepInfo>> ListUpkeepsAsync(int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var registryAddress = config.AutomationRegistryAddress
            ?? throw new InvalidOperationException($"Automation Registry address not configured for chain {chainId}.");

        var client = _clientManager.GetClient(chainId);
        var contract = client.Eth.GetContract(AutomationRegistryAbi.Abi, registryAddress);

        // Get active upkeep IDs (first 100)
        var getActiveIdsFunction = contract.GetFunction("getActiveUpkeepIDs");
        var ids = await getActiveIdsFunction.CallAsync<List<BigInteger>>(
            BigInteger.Zero, new BigInteger(100));

        var upkeeps = new List<UpkeepInfo>();

        foreach (var id in ids)
        {
            try
            {
                var upkeep = await GetUpkeepAsync(id.ToString(), chainId);
                upkeeps.Add(upkeep);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to get upkeep info for ID {UpkeepId}", id);
            }
        }

        return upkeeps.AsReadOnly();
    }

    private async Task<TransactionResult> ExecuteUpkeepAction(string functionName, string upkeepId, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var registryAddress = config.AutomationRegistryAddress
            ?? throw new InvalidOperationException($"Automation Registry address not configured for chain {chainId}.");

        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var contract = client.Eth.GetContract(AutomationRegistryAbi.Abi, registryAddress);
        var function = contract.GetFunction(functionName);

        _logger.LogInformation("Executing {Action} on upkeep {UpkeepId} on chain {ChainId}",
            functionName, upkeepId, chainId);

        var txInput = function.CreateTransactionInput(activeWallet.Address, BigInteger.Parse(upkeepId));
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

    private async Task StoreUpkeepAsync(string upkeepId, string target, string admin, int chainId)
    {
        try
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                INSERT INTO AutomationUpkeeps (UpkeepId, Target, Balance, Admin, Paused, ChainId, LastChecked)
                VALUES (@UpkeepId, @Target, 0, @Admin, 0, @ChainId, SYSUTCDATETIME())", conn);
            cmd.Parameters.AddWithValue("@UpkeepId", upkeepId);
            cmd.Parameters.AddWithValue("@Target", target);
            cmd.Parameters.AddWithValue("@Admin", admin);
            cmd.Parameters.AddWithValue("@ChainId", chainId);

            await cmd.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to store upkeep {UpkeepId}", upkeepId);
        }
    }

    [FunctionOutput]
    private class GetUpkeepOutput : IFunctionOutputDTO
    {
        [Parameter("address", "target", 1)]
        public string Target { get; set; } = string.Empty;

        [Parameter("uint32", "executeGas", 2)]
        public uint ExecuteGas { get; set; }

        [Parameter("bytes", "checkData", 3)]
        public byte[] CheckData { get; set; } = Array.Empty<byte>();

        [Parameter("uint96", "balance", 4)]
        public BigInteger Balance { get; set; }

        [Parameter("address", "admin", 5)]
        public string Admin { get; set; } = string.Empty;

        [Parameter("uint64", "maxValidBlocknumber", 6)]
        public ulong MaxValidBlocknumber { get; set; }

        [Parameter("uint32", "lastPerformBlockNumber", 7)]
        public long LastPerformBlockNumber { get; set; }

        [Parameter("uint96", "amountSpent", 8)]
        public BigInteger AmountSpent { get; set; }

        [Parameter("bool", "paused", 9)]
        public bool Paused { get; set; }

        [Parameter("bytes", "offchainConfig", 10)]
        public byte[] OffchainConfig { get; set; } = Array.Empty<byte>();
    }

    [Event("RegistrationApproved")]
    private class RegistrationApprovedEvent : IEventDTO
    {
        [Parameter("uint256", "id", 1, true)]
        public BigInteger Id { get; set; }

        [Parameter("uint32", "gasLimit", 2, false)]
        public uint GasLimit { get; set; }

        [Parameter("address", "admin", 3, false)]
        public string Admin { get; set; } = string.Empty;
    }
}
