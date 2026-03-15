namespace ChainlinkToolkit.Blockchain.AbiDefinitions;

/// <summary>
/// ABI for Chainlink Functions Router — handles sending JavaScript-based requests
/// and managing subscriptions for Chainlink Functions.
/// </summary>
public static class FunctionsRouterAbi
{
    public const string Abi = @"[
        {
            ""inputs"": [
                { ""internalType"": ""uint64"", ""name"": ""subscriptionId"", ""type"": ""uint64"" },
                { ""internalType"": ""bytes"", ""name"": ""data"", ""type"": ""bytes"" },
                { ""internalType"": ""uint16"", ""name"": ""dataVersion"", ""type"": ""uint16"" },
                { ""internalType"": ""uint32"", ""name"": ""callbackGasLimit"", ""type"": ""uint32"" },
                { ""internalType"": ""bytes32"", ""name"": ""donId"", ""type"": ""bytes32"" }
            ],
            ""name"": ""sendRequest"",
            ""outputs"": [
                { ""internalType"": ""bytes32"", ""name"": ""requestId"", ""type"": ""bytes32"" }
            ],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        },
        {
            ""inputs"": [],
            ""name"": ""createSubscription"",
            ""outputs"": [
                { ""internalType"": ""uint64"", ""name"": ""subscriptionId"", ""type"": ""uint64"" }
            ],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint64"", ""name"": ""subscriptionId"", ""type"": ""uint64"" },
                { ""internalType"": ""address"", ""name"": ""consumer"", ""type"": ""address"" }
            ],
            ""name"": ""addConsumer"",
            ""outputs"": [],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint64"", ""name"": ""subscriptionId"", ""type"": ""uint64"" }
            ],
            ""name"": ""getSubscription"",
            ""outputs"": [
                {
                    ""components"": [
                        { ""internalType"": ""uint96"", ""name"": ""balance"", ""type"": ""uint96"" },
                        { ""internalType"": ""address"", ""name"": ""owner"", ""type"": ""address"" },
                        { ""internalType"": ""uint96"", ""name"": ""blockedBalance"", ""type"": ""uint96"" },
                        { ""internalType"": ""address"", ""name"": ""proposedOwner"", ""type"": ""address"" },
                        { ""internalType"": ""address[]"", ""name"": ""consumers"", ""type"": ""address[]"" },
                        { ""internalType"": ""bytes32"", ""name"": ""flags"", ""type"": ""bytes32"" }
                    ],
                    ""internalType"": ""struct IFunctionsSubscriptions.Subscription"",
                    ""name"": """",
                    ""type"": ""tuple""
                }
            ],
            ""stateMutability"": ""view"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""bytes32"", ""name"": ""requestId"", ""type"": ""bytes32"" },
                { ""internalType"": ""bytes"", ""name"": ""response"", ""type"": ""bytes"" },
                { ""internalType"": ""bytes"", ""name"": ""err"", ""type"": ""bytes"" }
            ],
            ""name"": ""fulfillRequest"",
            ""outputs"": [
                { ""internalType"": ""uint96"", ""name"": ""callbackCost"", ""type"": ""uint96"" }
            ],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        },
        {
            ""anonymous"": false,
            ""inputs"": [
                { ""indexed"": true, ""internalType"": ""bytes32"", ""name"": ""requestId"", ""type"": ""bytes32"" },
                { ""indexed"": true, ""internalType"": ""uint64"", ""name"": ""subscriptionId"", ""type"": ""uint64"" },
                { ""indexed"": false, ""internalType"": ""uint96"", ""name"": ""totalCostJuels"", ""type"": ""uint96"" },
                { ""indexed"": false, ""internalType"": ""address"", ""name"": ""transmitter"", ""type"": ""address"" },
                { ""indexed"": false, ""internalType"": ""uint8"", ""name"": ""resultCode"", ""type"": ""uint8"" },
                { ""indexed"": false, ""internalType"": ""bytes"", ""name"": ""response"", ""type"": ""bytes"" },
                { ""indexed"": false, ""internalType"": ""bytes"", ""name"": ""err"", ""type"": ""bytes"" }
            ],
            ""name"": ""RequestProcessed"",
            ""type"": ""event""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint64"", ""name"": ""subscriptionId"", ""type"": ""uint64"" },
                { ""internalType"": ""address"", ""name"": ""consumer"", ""type"": ""address"" }
            ],
            ""name"": ""removeConsumer"",
            ""outputs"": [],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint64"", ""name"": ""subscriptionId"", ""type"": ""uint64"" },
                { ""internalType"": ""address"", ""name"": ""to"", ""type"": ""address"" }
            ],
            ""name"": ""cancelSubscription"",
            ""outputs"": [],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        },
        {
            ""anonymous"": false,
            ""inputs"": [
                { ""indexed"": true, ""internalType"": ""uint64"", ""name"": ""subscriptionId"", ""type"": ""uint64"" },
                { ""indexed"": false, ""internalType"": ""address"", ""name"": ""owner"", ""type"": ""address"" }
            ],
            ""name"": ""SubscriptionCreated"",
            ""type"": ""event""
        },
        {
            ""anonymous"": false,
            ""inputs"": [
                { ""indexed"": true, ""internalType"": ""uint64"", ""name"": ""subscriptionId"", ""type"": ""uint64"" },
                { ""indexed"": false, ""internalType"": ""address"", ""name"": ""consumer"", ""type"": ""address"" }
            ],
            ""name"": ""SubscriptionConsumerAdded"",
            ""type"": ""event""
        },
        {
            ""inputs"": [],
            ""name"": ""getAllowListId"",
            ""outputs"": [
                { ""internalType"": ""bytes32"", ""name"": """", ""type"": ""bytes32"" }
            ],
            ""stateMutability"": ""view"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""bytes32"", ""name"": ""id"", ""type"": ""bytes32"" }
            ],
            ""name"": ""getContractById"",
            ""outputs"": [
                { ""internalType"": ""address"", ""name"": """", ""type"": ""address"" }
            ],
            ""stateMutability"": ""view"",
            ""type"": ""function""
        },
        {
            ""inputs"": [],
            ""name"": ""getSubscriptionCount"",
            ""outputs"": [
                { ""internalType"": ""uint64"", ""name"": """", ""type"": ""uint64"" }
            ],
            ""stateMutability"": ""view"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint64"", ""name"": ""subscriptionIdStart"", ""type"": ""uint64"" },
                { ""internalType"": ""uint64"", ""name"": ""subscriptionIdEnd"", ""type"": ""uint64"" }
            ],
            ""name"": ""getSubscriptionsInRange"",
            ""outputs"": [
                {
                    ""components"": [
                        { ""internalType"": ""uint96"", ""name"": ""balance"", ""type"": ""uint96"" },
                        { ""internalType"": ""address"", ""name"": ""owner"", ""type"": ""address"" },
                        { ""internalType"": ""uint96"", ""name"": ""blockedBalance"", ""type"": ""uint96"" },
                        { ""internalType"": ""address"", ""name"": ""proposedOwner"", ""type"": ""address"" },
                        { ""internalType"": ""address[]"", ""name"": ""consumers"", ""type"": ""address[]"" },
                        { ""internalType"": ""bytes32"", ""name"": ""flags"", ""type"": ""bytes32"" }
                    ],
                    ""internalType"": ""struct IFunctionsSubscriptions.Subscription[]"",
                    ""name"": ""subscriptions"",
                    ""type"": ""tuple[]""
                }
            ],
            ""stateMutability"": ""view"",
            ""type"": ""function""
        }
    ]";
}
