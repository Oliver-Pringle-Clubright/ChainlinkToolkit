namespace ChainlinkToolkit.Blockchain.AbiDefinitions;

/// <summary>
/// ABI for Chainlink Automation KeeperRegistry 2.1 — manages upkeep lifecycle and monitoring.
/// </summary>
public static class AutomationRegistryAbi
{
    public const string Abi = @"[
        {
            ""inputs"": [
                { ""internalType"": ""uint256"", ""name"": ""id"", ""type"": ""uint256"" }
            ],
            ""name"": ""getUpkeep"",
            ""outputs"": [
                {
                    ""components"": [
                        { ""internalType"": ""address"", ""name"": ""target"", ""type"": ""address"" },
                        { ""internalType"": ""uint32"", ""name"": ""executeGas"", ""type"": ""uint32"" },
                        { ""internalType"": ""bytes"", ""name"": ""checkData"", ""type"": ""bytes"" },
                        { ""internalType"": ""uint96"", ""name"": ""balance"", ""type"": ""uint96"" },
                        { ""internalType"": ""address"", ""name"": ""admin"", ""type"": ""address"" },
                        { ""internalType"": ""uint64"", ""name"": ""maxValidBlocknumber"", ""type"": ""uint64"" },
                        { ""internalType"": ""uint32"", ""name"": ""lastPerformBlockNumber"", ""type"": ""uint32"" },
                        { ""internalType"": ""uint96"", ""name"": ""amountSpent"", ""type"": ""uint96"" },
                        { ""internalType"": ""bool"", ""name"": ""paused"", ""type"": ""bool"" },
                        { ""internalType"": ""bytes"", ""name"": ""offchainConfig"", ""type"": ""bytes"" }
                    ],
                    ""internalType"": ""struct KeeperRegistryBase2_1.UpkeepInfo"",
                    ""name"": ""upkeepInfo"",
                    ""type"": ""tuple""
                }
            ],
            ""stateMutability"": ""view"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint256"", ""name"": ""id"", ""type"": ""uint256"" }
            ],
            ""name"": ""pauseUpkeep"",
            ""outputs"": [],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint256"", ""name"": ""id"", ""type"": ""uint256"" }
            ],
            ""name"": ""unpauseUpkeep"",
            ""outputs"": [],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint256"", ""name"": ""id"", ""type"": ""uint256"" }
            ],
            ""name"": ""cancelUpkeep"",
            ""outputs"": [],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint256"", ""name"": ""id"", ""type"": ""uint256"" },
                { ""internalType"": ""uint96"", ""name"": ""amount"", ""type"": ""uint96"" }
            ],
            ""name"": ""addFunds"",
            ""outputs"": [],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint256"", ""name"": ""startIndex"", ""type"": ""uint256"" },
                { ""internalType"": ""uint256"", ""name"": ""maxCount"", ""type"": ""uint256"" }
            ],
            ""name"": ""getActiveUpkeepIDs"",
            ""outputs"": [
                { ""internalType"": ""uint256[]"", ""name"": """", ""type"": ""uint256[]"" }
            ],
            ""stateMutability"": ""view"",
            ""type"": ""function""
        }
    ]";

    /// <summary>
    /// ABI for Chainlink Automation Registrar 2.1 — used to register new upkeeps.
    /// </summary>
    public const string RegistrarAbi = @"[
        {
            ""inputs"": [
                {
                    ""components"": [
                        { ""internalType"": ""string"", ""name"": ""name"", ""type"": ""string"" },
                        { ""internalType"": ""bytes"", ""name"": ""encryptedEmail"", ""type"": ""bytes"" },
                        { ""internalType"": ""address"", ""name"": ""upkeepContract"", ""type"": ""address"" },
                        { ""internalType"": ""uint32"", ""name"": ""gasLimit"", ""type"": ""uint32"" },
                        { ""internalType"": ""address"", ""name"": ""adminAddress"", ""type"": ""address"" },
                        { ""internalType"": ""uint8"", ""name"": ""triggerType"", ""type"": ""uint8"" },
                        { ""internalType"": ""bytes"", ""name"": ""checkData"", ""type"": ""bytes"" },
                        { ""internalType"": ""bytes"", ""name"": ""triggerConfig"", ""type"": ""bytes"" },
                        { ""internalType"": ""bytes"", ""name"": ""offchainConfig"", ""type"": ""bytes"" },
                        { ""internalType"": ""uint96"", ""name"": ""amount"", ""type"": ""uint96"" }
                    ],
                    ""internalType"": ""struct AutomationRegistrar2_1.RegistrationParams"",
                    ""name"": ""requestParams"",
                    ""type"": ""tuple""
                }
            ],
            ""name"": ""registerUpkeep"",
            ""outputs"": [
                { ""internalType"": ""uint256"", ""name"": """", ""type"": ""uint256"" }
            ],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        },
        {
            ""anonymous"": false,
            ""inputs"": [
                { ""indexed"": true, ""internalType"": ""uint256"", ""name"": ""id"", ""type"": ""uint256"" },
                { ""indexed"": false, ""internalType"": ""uint32"", ""name"": ""gasLimit"", ""type"": ""uint32"" },
                { ""indexed"": false, ""internalType"": ""address"", ""name"": ""admin"", ""type"": ""address"" }
            ],
            ""name"": ""RegistrationApproved"",
            ""type"": ""event""
        }
    ]";
}
