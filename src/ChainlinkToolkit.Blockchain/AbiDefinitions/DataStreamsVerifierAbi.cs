namespace ChainlinkToolkit.Blockchain.AbiDefinitions;

/// <summary>
/// ABI for Chainlink Data Streams Verifier — verifies signed off-chain data reports on-chain.
/// </summary>
public static class DataStreamsVerifierAbi
{
    public const string Abi = @"[
        {
            ""inputs"": [
                { ""internalType"": ""bytes"", ""name"": ""signedReport"", ""type"": ""bytes"" }
            ],
            ""name"": ""verify"",
            ""outputs"": [
                { ""internalType"": ""bytes"", ""name"": ""verifierResponse"", ""type"": ""bytes"" }
            ],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""bytes[]"", ""name"": ""signedReports"", ""type"": ""bytes[]"" }
            ],
            ""name"": ""verifyBulk"",
            ""outputs"": [
                { ""internalType"": ""bytes[]"", ""name"": ""verifierResponses"", ""type"": ""bytes[]"" }
            ],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        }
    ]";
}
