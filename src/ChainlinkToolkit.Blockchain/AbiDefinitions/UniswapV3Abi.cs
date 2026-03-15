namespace ChainlinkToolkit.Blockchain.AbiDefinitions;

/// <summary>
/// ABI fragments for Uniswap V3 SwapRouter and Quoter contracts used for DEX swap operations.
/// </summary>
public static class UniswapV3Abi
{
    // Uniswap V3 SwapRouter exactInputSingle
    public const string SwapRouterAbi = @"[
        {
            ""inputs"": [{
                ""components"": [
                    {""name"": ""tokenIn"", ""type"": ""address""},
                    {""name"": ""tokenOut"", ""type"": ""address""},
                    {""name"": ""fee"", ""type"": ""uint24""},
                    {""name"": ""recipient"", ""type"": ""address""},
                    {""name"": ""deadline"", ""type"": ""uint256""},
                    {""name"": ""amountIn"", ""type"": ""uint256""},
                    {""name"": ""amountOutMinimum"", ""type"": ""uint256""},
                    {""name"": ""sqrtPriceLimitX96"", ""type"": ""uint160""}
                ],
                ""name"": ""params"",
                ""type"": ""tuple""
            }],
            ""name"": ""exactInputSingle"",
            ""outputs"": [{""name"": ""amountOut"", ""type"": ""uint256""}],
            ""stateMutability"": ""payable"",
            ""type"": ""function""
        }
    ]";

    // Uniswap V3 Quoter quoteExactInputSingle
    public const string QuoterAbi = @"[
        {
            ""inputs"": [
                {""name"": ""tokenIn"", ""type"": ""address""},
                {""name"": ""tokenOut"", ""type"": ""address""},
                {""name"": ""fee"", ""type"": ""uint24""},
                {""name"": ""amountIn"", ""type"": ""uint256""},
                {""name"": ""sqrtPriceLimitX96"", ""type"": ""uint160""}
            ],
            ""name"": ""quoteExactInputSingle"",
            ""outputs"": [{""name"": ""amountOut"", ""type"": ""uint256""}],
            ""stateMutability"": ""view"",
            ""type"": ""function""
        }
    ]";
}
