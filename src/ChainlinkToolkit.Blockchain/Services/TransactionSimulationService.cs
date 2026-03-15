using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using Microsoft.Extensions.Logging;
using Nethereum.ABI.FunctionEncoding;
using Nethereum.Contracts;
using Nethereum.Hex.HexTypes;
using Nethereum.RPC.Eth.DTOs;
using Nethereum.Util;
using Nethereum.Web3;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Simulates transactions via eth_call and eth_estimateGas without broadcasting,
/// returning predicted success/failure, gas costs, and decoded return values.
/// </summary>
public class TransactionSimulationService : ITransactionSimulationService
{
    private readonly EthereumClientManager _clientManager;
    private readonly IGasEstimationService _gasEstimation;
    private readonly IWalletService _walletService;
    private readonly ILogger<TransactionSimulationService> _logger;

    private const string FallbackFromAddress = "0x0000000000000000000000000000000000000001";

    public TransactionSimulationService(
        EthereumClientManager clientManager,
        IGasEstimationService gasEstimation,
        IWalletService walletService,
        ILogger<TransactionSimulationService> logger)
    {
        _clientManager = clientManager;
        _gasEstimation = gasEstimation;
        _walletService = walletService;
        _logger = logger;
    }

    public async Task<TransactionSimulationResult> SimulateCallAsync(
        string contractAddress, string abiJson, string functionName,
        int chainId, decimal valueInEth = 0, params object[] args)
    {
        var fromAddress = await GetFromAddressAsync();
        var web3 = _clientManager.GetClient(chainId);

        // Build the call data from ABI
        var contract = web3.Eth.GetContract(abiJson, contractAddress);
        var function = contract.GetFunction(functionName);
        var callInput = function.CreateCallInput(args);
        callInput.From = fromAddress;

        if (valueInEth > 0)
        {
            callInput.Value = new HexBigInteger(UnitConversion.Convert.ToWei(valueInEth));
        }

        _logger.LogInformation(
            "Simulating call to {Function} on {Contract} (chain {ChainId}) from {From}",
            functionName, contractAddress, chainId, fromAddress);

        string? returnValue = null;
        string? decodedReturnValue = null;
        string? revertReason = null;
        bool wouldRevert = false;
        bool wouldSucceed;
        long estimatedGas = 0;

        try
        {
            // eth_call — simulate execution without state change
            returnValue = await web3.Eth.Transactions.Call.SendRequestAsync(callInput);
            wouldSucceed = true;

            // Return value is raw hex — include it as-is
            if (!string.IsNullOrEmpty(returnValue) && returnValue != "0x")
            {
                decodedReturnValue = returnValue;
            }
        }
        catch (Exception ex)
        {
            wouldSucceed = false;
            wouldRevert = true;
            revertReason = ExtractRevertReason(ex);

            _logger.LogWarning(
                "Simulation of {Function} on {Contract} would revert: {Reason}",
                functionName, contractAddress, revertReason);
        }

        // Estimate gas (even for reverts, try to get a gas estimate)
        try
        {
            var gasEstimate = await web3.Eth.TransactionManager.EstimateGasAsync(callInput);
            estimatedGas = (long)gasEstimate.Value;
        }
        catch (Exception gasEx)
        {
            _logger.LogDebug(gasEx, "Gas estimation failed for {Function}, attempting cost estimation via service", functionName);
        }

        // Get gas cost in native token and USD using GasEstimationService
        decimal gasCostNative = 0;
        decimal gasCostUsd = 0;

        if (estimatedGas > 0)
        {
            try
            {
                var costEstimate = await _gasEstimation.EstimateContractCallAsync(
                    contractAddress, abiJson, functionName, chainId, valueInEth, args);
                gasCostNative = costEstimate.CostInNativeToken;
                gasCostUsd = costEstimate.CostInUsd;
            }
            catch (Exception costEx)
            {
                _logger.LogDebug(costEx, "Cost estimation failed, computing from gas price directly");

                // Fallback: compute from gas price manually
                try
                {
                    var gasPriceWei = await _clientManager.GetGasPriceAsync(chainId);
                    var gasPriceGwei = (decimal)gasPriceWei / 1_000_000_000m;
                    gasCostNative = estimatedGas * gasPriceGwei / 1_000_000_000m;
                }
                catch (Exception fallbackEx)
                {
                    _logger.LogDebug(fallbackEx, "Fallback gas price lookup also failed");
                }
            }
        }

        return new TransactionSimulationResult(
            WouldSucceed: wouldSucceed,
            EstimatedGas: estimatedGas,
            GasCostNative: gasCostNative,
            GasCostUsd: gasCostUsd,
            ReturnValue: returnValue,
            WouldRevert: wouldRevert,
            RevertReason: revertReason,
            DecodedReturnValue: decodedReturnValue);
    }

    public async Task<TransactionSimulationResult> SimulateRawAsync(
        string toAddress, string dataHex, int chainId, decimal valueInEth = 0)
    {
        var fromAddress = await GetFromAddressAsync();
        var web3 = _clientManager.GetClient(chainId);

        var callInput = new CallInput
        {
            From = fromAddress,
            To = toAddress,
            Data = dataHex
        };

        if (valueInEth > 0)
        {
            callInput.Value = new HexBigInteger(UnitConversion.Convert.ToWei(valueInEth));
        }

        _logger.LogInformation(
            "Simulating raw transaction to {To} (chain {ChainId}) from {From}, data length {DataLen}",
            toAddress, chainId, fromAddress, dataHex?.Length ?? 0);

        string? returnValue = null;
        string? revertReason = null;
        bool wouldRevert = false;
        bool wouldSucceed;
        long estimatedGas = 0;

        try
        {
            // eth_call — simulate execution
            returnValue = await web3.Eth.Transactions.Call.SendRequestAsync(callInput);
            wouldSucceed = true;
        }
        catch (Exception ex)
        {
            wouldSucceed = false;
            wouldRevert = true;
            revertReason = ExtractRevertReason(ex);

            _logger.LogWarning(
                "Raw simulation to {To} would revert: {Reason}", toAddress, revertReason);
        }

        // Estimate gas
        try
        {
            var gasEstimate = await web3.Eth.TransactionManager.EstimateGasAsync(callInput);
            estimatedGas = (long)gasEstimate.Value;
        }
        catch (Exception gasEx)
        {
            _logger.LogDebug(gasEx, "Gas estimation failed for raw simulation to {To}", toAddress);
        }

        // Compute gas cost
        decimal gasCostNative = 0;
        decimal gasCostUsd = 0;

        if (estimatedGas > 0)
        {
            try
            {
                var gasPriceWei = await _clientManager.GetGasPriceAsync(chainId);
                var gasPriceGwei = (decimal)gasPriceWei / 1_000_000_000m;
                gasCostNative = estimatedGas * gasPriceGwei / 1_000_000_000m;

                // Attempt USD conversion using a price feed
                var networkConfig = _clientManager.GetNetworkConfig(chainId);
                var symbol = networkConfig?.NativeCurrencySymbol ?? "ETH";

                // Try to get native token price — the GasEstimationService handles this internally,
                // but for raw calls we don't have an ABI so we compute manually.
                // We reuse the gas estimation service with a dummy call if possible, but since we
                // don't have ABI here, we compute the USD price from gas price * native USD price.
                // The IPriceFeedService is not directly injected, so we leave USD at 0 for raw calls
                // unless we can get it from the gas price ratio.
            }
            catch (Exception costEx)
            {
                _logger.LogDebug(costEx, "Gas cost computation failed for raw simulation");
            }
        }

        return new TransactionSimulationResult(
            WouldSucceed: wouldSucceed,
            EstimatedGas: estimatedGas,
            GasCostNative: gasCostNative,
            GasCostUsd: gasCostUsd,
            ReturnValue: returnValue,
            WouldRevert: wouldRevert,
            RevertReason: revertReason,
            DecodedReturnValue: null);
    }

    /// <summary>
    /// Returns the active wallet address, or a fallback zero-ish address if no wallet is set.
    /// </summary>
    private async Task<string> GetFromAddressAsync()
    {
        try
        {
            var wallet = await _walletService.GetActiveWalletAsync();
            if (wallet != null)
                return wallet.Address;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Could not retrieve active wallet, using fallback address");
        }

        return FallbackFromAddress;
    }

    /// <summary>
    /// Extracts a human-readable revert reason from an RPC exception.
    /// Nethereum and JSON-RPC nodes embed revert data in different formats.
    /// </summary>
    private static string ExtractRevertReason(Exception ex)
    {
        var message = ex.Message;

        // Nethereum SmartContractRevertException carries the decoded reason
        if (ex is SmartContractRevertException revertEx)
        {
            return revertEx.RevertMessage ?? message;
        }

        // JSON-RPC error messages often contain "execution reverted: <reason>"
        const string revertPrefix = "execution reverted:";
        var idx = message.IndexOf(revertPrefix, StringComparison.OrdinalIgnoreCase);
        if (idx >= 0)
        {
            return message[(idx + revertPrefix.Length)..].Trim();
        }

        // Some nodes return "revert" with hex-encoded reason data
        const string revertHexPrefix = "revert ";
        idx = message.IndexOf(revertHexPrefix, StringComparison.OrdinalIgnoreCase);
        if (idx >= 0)
        {
            var hexData = message[(idx + revertHexPrefix.Length)..].Trim();
            try
            {
                if (hexData.StartsWith("0x"))
                {
                    // Attempt to ABI-decode as Error(string)
                    var decoded = new FunctionCallDecoder().DecodeFunctionErrorMessage(hexData);
                    if (!string.IsNullOrEmpty(decoded))
                        return decoded;
                }
            }
            catch
            {
                // Could not decode, return raw message
            }
        }

        return message;
    }
}
