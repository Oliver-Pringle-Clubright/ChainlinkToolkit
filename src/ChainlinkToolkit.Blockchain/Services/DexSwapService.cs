using System.Numerics;
using ChainlinkToolkit.Blockchain.AbiDefinitions;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using Microsoft.Extensions.Logging;
using Nethereum.Hex.HexTypes;
using Nethereum.Util;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Provides DEX swap operations for acquiring LINK tokens via Uniswap V3 on supported chains.
/// Supports quoting, swapping native currency for LINK, and fetching LINK prices.
/// </summary>
public class DexSwapService : IDexSwapService
{
    private readonly EthereumClientManager _clientManager;
    private readonly IWalletService _walletService;
    private readonly IPriceFeedService _priceFeedService;
    private readonly ILogger<DexSwapService> _logger;

    private static readonly Dictionary<int, DexConfig> DexConfigs = new()
    {
        // Ethereum Mainnet
        [1] = new("0xE592427A0AEce92De3Edee1F18E0157C05861564", "0xb27308f9F90D607463bb33eA1BeBb41C27CE5AB6",
                   "0xC02aaA39b223FE8D0A0e5C4F27eAD9083C756Cc2", "0x514910771AF9Ca656af840dff83E8264EcF986CA", 3000),
        // Arbitrum One
        [42161] = new("0xE592427A0AEce92De3Edee1F18E0157C05861564", "0xb27308f9F90D607463bb33eA1BeBb41C27CE5AB6",
                       "0x82aF49447D8a07e3bd95BD0d56f35241523fBab1", "0xf97f4df75117a78c1A5a0DBb814Af92458539FB4", 3000),
        // Polygon
        [137] = new("0xE592427A0AEce92De3Edee1F18E0157C05861564", "0xb27308f9F90D607463bb33eA1BeBb41C27CE5AB6",
                     "0x0d500B1d8E8eF31E21C99d1Db9A6444d3ADf1270", "0x53E0bca35eC356BD5ddDFebbD1Fc0fD03FaBad39", 3000),
        // Sepolia Testnet
        [11155111] = new("0x3bFA4769FB09eefC5a80d6E87c3B9C650f7Ae48E", "0xEd1f6473345F45b75F8179591dd5bA1888cf2FB3",
                          "0xfFf9976782d46CC05630D1f6eBAb18b2324d6B14", "0x779877A7B0D9E8603169DdbD7836e478b4624789", 3000),
    };

    private record DexConfig(string SwapRouter, string Quoter, string WrappedNative, string LinkToken, int FeeTier);

    public DexSwapService(
        EthereumClientManager clientManager,
        IWalletService walletService,
        IPriceFeedService priceFeedService,
        ILogger<DexSwapService> logger)
    {
        _clientManager = clientManager;
        _walletService = walletService;
        _priceFeedService = priceFeedService;
        _logger = logger;
    }

    public async Task<SwapQuote> GetSwapQuoteAsync(int chainId, decimal nativeAmount, decimal slippagePercent = 0.5m)
    {
        var config = GetDexConfigOrThrow(chainId);
        var amountInWei = UnitConversion.Convert.ToWei(nativeAmount);

        _logger.LogInformation("Getting swap quote for {Amount} native -> LINK on chain {ChainId}",
            nativeAmount, chainId);

        var expectedOutWei = await GetQuoteFromContractAsync(chainId, config, amountInWei);
        var expectedLinkOut = UnitConversion.Convert.FromWei(expectedOutWei);

        // Calculate minimum output accounting for slippage
        var slippageMultiplier = 1m - (slippagePercent / 100m);
        var minLinkOut = expectedLinkOut * slippageMultiplier;

        // Estimate price impact by comparing with a small reference quote
        var priceImpact = await EstimatePriceImpactAsync(chainId, config, amountInWei, expectedOutWei);

        _logger.LogInformation("Quote: {NativeAmount} native -> {ExpectedLink} LINK (min: {MinLink}, impact: {Impact}%)",
            nativeAmount, expectedLinkOut, minLinkOut, priceImpact);

        return new SwapQuote(
            InputNative: nativeAmount,
            ExpectedLinkOut: expectedLinkOut,
            PriceImpactPercent: priceImpact,
            MinLinkOut: minLinkOut,
            RouterAddress: config.SwapRouter,
            PoolFee: $"{config.FeeTier / 10000.0:0.##}%",
            ChainId: chainId);
    }

    public async Task<SwapResult> SwapNativeForLinkAsync(int chainId, decimal nativeAmount, decimal slippagePercent = 0.5m)
    {
        var config = GetDexConfigOrThrow(chainId);

        _logger.LogInformation("Initiating swap: {Amount} native -> LINK on chain {ChainId}",
            nativeAmount, chainId);

        try
        {
            // Get the active wallet credentials for signing
            var (walletAddress, privateKey) = await _walletService.GetActiveWalletKeyAsync();

            var amountInWei = UnitConversion.Convert.ToWei(nativeAmount);

            // Get quote to determine minimum output
            var expectedOutWei = await GetQuoteFromContractAsync(chainId, config, amountInWei);
            var slippageMultiplier = 1m - (slippagePercent / 100m);
            var minAmountOutWei = new BigInteger((decimal)expectedOutWei * slippageMultiplier);

            // Build the exactInputSingle call data
            var client = _clientManager.GetClient(chainId);
            var routerContract = client.Eth.GetContract(UniswapV3Abi.SwapRouterAbi, config.SwapRouter);
            var swapFunction = routerContract.GetFunction("exactInputSingle");

            // Deadline: 20 minutes from now
            var deadline = new BigInteger(DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 1200);

            // Build tuple parameters matching exactInputSingle struct
            var swapParams = new object[]
            {
                config.WrappedNative,  // tokenIn (WETH — router wraps native automatically)
                config.LinkToken,       // tokenOut (LINK)
                config.FeeTier,         // fee tier
                walletAddress,          // recipient
                deadline,               // deadline
                amountInWei,            // amountIn
                minAmountOutWei,        // amountOutMinimum
                BigInteger.Zero         // sqrtPriceLimitX96 (0 = no limit)
            };

            var txInput = swapFunction.CreateTransactionInput(walletAddress, swapParams);
            txInput.Value = new HexBigInteger(amountInWei);

            // Send transaction through the client manager with nonce locking
            var authenticatedClient = _clientManager.GetClientWithAccount(chainId, privateKey);
            using var nonceLock = await _clientManager.AcquireNonceLockAsync(chainId);

            txInput.From = walletAddress;
            txInput.Gas = await authenticatedClient.Eth.TransactionManager.EstimateGasAsync(txInput);

            var receipt = await authenticatedClient.Eth.TransactionManager
                .SendTransactionAndWaitForReceiptAsync(txInput);

            var success = receipt.Status?.Value == 1;
            var linkReceived = UnitConversion.Convert.FromWei(expectedOutWei); // Approximate from quote

            _logger.LogInformation("Swap completed: tx={TxHash}, success={Success}, ~{LinkReceived} LINK received",
                receipt.TransactionHash, success, linkReceived);

            return new SwapResult(
                Success: success,
                TransactionHash: receipt.TransactionHash,
                NativeSpent: nativeAmount,
                LinkReceived: success ? linkReceived : 0m,
                ChainId: chainId,
                Error: success ? null : "Transaction reverted on-chain");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Swap failed for {Amount} native on chain {ChainId}", nativeAmount, chainId);
            return new SwapResult(
                Success: false,
                TransactionHash: null,
                NativeSpent: 0m,
                LinkReceived: 0m,
                ChainId: chainId,
                Error: ex.Message);
        }
    }

    public async Task<LinkPrice> GetLinkPriceAsync(int chainId)
    {
        _ = GetDexConfigOrThrow(chainId); // Validate chain is supported

        _logger.LogInformation("Getting LINK price on chain {ChainId}", chainId);

        // Try Chainlink price feed first for the most accurate USD price
        decimal priceInUsd = 0m;
        decimal priceInNative = 0m;
        var source = "uniswap_v3_quoter";

        try
        {
            var linkUsdFeed = await _priceFeedService.GetPriceAsync("LINK/USD", chainId);
            priceInUsd = linkUsdFeed.Price;

            // Also get ETH/USD to derive native price
            try
            {
                var ethUsdFeed = await _priceFeedService.GetPriceAsync("ETH/USD", chainId);
                if (ethUsdFeed.Price > 0)
                {
                    priceInNative = priceInUsd / ethUsdFeed.Price;
                }
                source = "chainlink_price_feed";
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "ETH/USD price feed not available on chain {ChainId}, falling back to quoter for native price", chainId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "LINK/USD price feed not available on chain {ChainId}, using quoter", chainId);
        }

        // If we don't have a native price from feeds, use the Uniswap quoter
        if (priceInNative == 0m)
        {
            priceInNative = await GetLinkPriceFromQuoterAsync(chainId);

            // If we have USD from feed but not native, we already set it above
            // If we don't have USD either, try to derive it from native price + ETH/USD feed
            if (priceInUsd == 0m)
            {
                try
                {
                    var ethUsdFeed = await _priceFeedService.GetPriceAsync("ETH/USD", chainId);
                    priceInUsd = priceInNative * ethUsdFeed.Price;
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Could not derive USD price for LINK on chain {ChainId}", chainId);
                }
            }
        }

        _logger.LogInformation("LINK price on chain {ChainId}: {Native} native, {Usd} USD (source: {Source})",
            chainId, priceInNative, priceInUsd, source);

        return new LinkPrice(
            PriceInNative: priceInNative,
            PriceInUsd: priceInUsd,
            ChainId: chainId,
            Source: source);
    }

    private async Task<BigInteger> GetQuoteFromContractAsync(int chainId, DexConfig config, BigInteger amountInWei)
    {
        return await _clientManager.CallContractFunctionAsync<BigInteger>(
            chainId,
            config.Quoter,
            UniswapV3Abi.QuoterAbi,
            "quoteExactInputSingle",
            config.WrappedNative,   // tokenIn
            config.LinkToken,        // tokenOut
            config.FeeTier,          // fee
            amountInWei,             // amountIn
            BigInteger.Zero);        // sqrtPriceLimitX96 (0 = no limit)
    }

    private async Task<decimal> EstimatePriceImpactAsync(
        int chainId, DexConfig config, BigInteger amountInWei, BigInteger actualOutWei)
    {
        try
        {
            // Quote a tiny amount (0.001 native) to get the "market rate" without impact
            var referenceAmountWei = UnitConversion.Convert.ToWei(0.001m);
            var referenceOutWei = await GetQuoteFromContractAsync(chainId, config, referenceAmountWei);

            if (referenceOutWei == 0 || referenceAmountWei == 0)
                return 0m;

            // Rate for small trade (LINK per native wei)
            var referenceRate = (decimal)referenceOutWei / (decimal)referenceAmountWei;
            // Rate for actual trade
            var actualRate = (decimal)actualOutWei / (decimal)amountInWei;

            if (referenceRate == 0)
                return 0m;

            var impact = ((referenceRate - actualRate) / referenceRate) * 100m;
            return Math.Max(0, Math.Round(impact, 4));
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to estimate price impact, returning 0");
            return 0m;
        }
    }

    private async Task<decimal> GetLinkPriceFromQuoterAsync(int chainId)
    {
        var config = GetDexConfigOrThrow(chainId);

        // Quote 1 LINK -> WETH to get the price in native currency
        var oneLinkWei = UnitConversion.Convert.ToWei(1m);

        try
        {
            var nativeOutWei = await _clientManager.CallContractFunctionAsync<BigInteger>(
                chainId,
                config.Quoter,
                UniswapV3Abi.QuoterAbi,
                "quoteExactInputSingle",
                config.LinkToken,        // tokenIn (LINK)
                config.WrappedNative,    // tokenOut (WETH)
                config.FeeTier,          // fee
                oneLinkWei,              // amountIn (1 LINK)
                BigInteger.Zero);        // sqrtPriceLimitX96

            return UnitConversion.Convert.FromWei(nativeOutWei);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to get LINK price from quoter on chain {ChainId}", chainId);
            return 0m;
        }
    }

    private static DexConfig GetDexConfigOrThrow(int chainId)
    {
        if (!DexConfigs.TryGetValue(chainId, out var config))
        {
            throw new InvalidOperationException(
                $"DEX swap not supported on chain {chainId}. " +
                $"Supported chains: {string.Join(", ", DexConfigs.Keys)}");
        }
        return config;
    }
}
