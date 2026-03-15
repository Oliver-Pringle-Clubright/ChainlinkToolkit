namespace ChainlinkToolkit.Blockchain.AbiDefinitions;

/// <summary>
/// ABI for Chainlink CCIP Router — handles cross-chain message sending and fee estimation.
/// </summary>
public static class CcipRouterAbi
{
    public const string Abi = @"[
        {
            ""inputs"": [
                { ""internalType"": ""uint64"", ""name"": ""destinationChainSelector"", ""type"": ""uint64"" },
                {
                    ""components"": [
                        { ""internalType"": ""bytes"", ""name"": ""receiver"", ""type"": ""bytes"" },
                        { ""internalType"": ""bytes"", ""name"": ""data"", ""type"": ""bytes"" },
                        {
                            ""components"": [
                                { ""internalType"": ""address"", ""name"": ""token"", ""type"": ""address"" },
                                { ""internalType"": ""uint256"", ""name"": ""amount"", ""type"": ""uint256"" }
                            ],
                            ""internalType"": ""struct Client.EVMTokenAmount[]"",
                            ""name"": ""tokenAmounts"",
                            ""type"": ""tuple[]""
                        },
                        { ""internalType"": ""address"", ""name"": ""feeToken"", ""type"": ""address"" },
                        { ""internalType"": ""bytes"", ""name"": ""extraArgs"", ""type"": ""bytes"" }
                    ],
                    ""internalType"": ""struct Client.EVM2AnyMessage"",
                    ""name"": ""message"",
                    ""type"": ""tuple""
                }
            ],
            ""name"": ""ccipSend"",
            ""outputs"": [
                { ""internalType"": ""bytes32"", ""name"": """", ""type"": ""bytes32"" }
            ],
            ""stateMutability"": ""payable"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint64"", ""name"": ""destinationChainSelector"", ""type"": ""uint64"" },
                {
                    ""components"": [
                        { ""internalType"": ""bytes"", ""name"": ""receiver"", ""type"": ""bytes"" },
                        { ""internalType"": ""bytes"", ""name"": ""data"", ""type"": ""bytes"" },
                        {
                            ""components"": [
                                { ""internalType"": ""address"", ""name"": ""token"", ""type"": ""address"" },
                                { ""internalType"": ""uint256"", ""name"": ""amount"", ""type"": ""uint256"" }
                            ],
                            ""internalType"": ""struct Client.EVMTokenAmount[]"",
                            ""name"": ""tokenAmounts"",
                            ""type"": ""tuple[]""
                        },
                        { ""internalType"": ""address"", ""name"": ""feeToken"", ""type"": ""address"" },
                        { ""internalType"": ""bytes"", ""name"": ""extraArgs"", ""type"": ""bytes"" }
                    ],
                    ""internalType"": ""struct Client.EVM2AnyMessage"",
                    ""name"": ""message"",
                    ""type"": ""tuple""
                }
            ],
            ""name"": ""getFee"",
            ""outputs"": [
                { ""internalType"": ""uint256"", ""name"": ""fee"", ""type"": ""uint256"" }
            ],
            ""stateMutability"": ""view"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint64"", ""name"": ""chainSelector"", ""type"": ""uint64"" }
            ],
            ""name"": ""isChainSupported"",
            ""outputs"": [
                { ""internalType"": ""bool"", ""name"": ""supported"", ""type"": ""bool"" }
            ],
            ""stateMutability"": ""view"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint64"", ""name"": ""chainSelector"", ""type"": ""uint64"" }
            ],
            ""name"": ""getSupportedTokens"",
            ""outputs"": [
                { ""internalType"": ""address[]"", ""name"": ""tokens"", ""type"": ""address[]"" }
            ],
            ""stateMutability"": ""view"",
            ""type"": ""function""
        },
        {
            ""anonymous"": false,
            ""inputs"": [
                { ""indexed"": true, ""internalType"": ""bytes32"", ""name"": ""messageId"", ""type"": ""bytes32"" },
                { ""indexed"": true, ""internalType"": ""uint64"", ""name"": ""sourceChainSelector"", ""type"": ""uint64"" },
                { ""indexed"": false, ""internalType"": ""address"", ""name"": ""sender"", ""type"": ""address"" },
                { ""indexed"": false, ""internalType"": ""address"", ""name"": ""feeToken"", ""type"": ""address"" },
                { ""indexed"": false, ""internalType"": ""uint256"", ""name"": ""feeTokenAmount"", ""type"": ""uint256"" }
            ],
            ""name"": ""MessageSent"",
            ""type"": ""event""
        }
    ]";
}
