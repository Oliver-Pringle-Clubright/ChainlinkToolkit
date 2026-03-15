namespace ChainlinkToolkit.Blockchain.AbiDefinitions;

/// <summary>
/// Minimal ABI for IAccessController — used to check allow list access
/// on Chainlink Functions TermsOfServiceAllowList contracts.
/// </summary>
public static class AccessControllerAbi
{
    public const string Abi = @"[
        {
            ""inputs"": [
                { ""internalType"": ""address"", ""name"": ""user"", ""type"": ""address"" },
                { ""internalType"": ""bytes"", ""name"": ""data"", ""type"": ""bytes"" }
            ],
            ""name"": ""hasAccess"",
            ""outputs"": [
                { ""internalType"": ""bool"", ""name"": """", ""type"": ""bool"" }
            ],
            ""stateMutability"": ""view"",
            ""type"": ""function""
        }
    ]";
}
