namespace ChainlinkToolkit.Blockchain.AbiDefinitions;

/// <summary>
/// ABI for Chainlink VRF Coordinator V2.5 — manages VRF subscriptions and random number requests.
/// </summary>
public static class VrfCoordinatorAbi
{
    public const string Abi = @"[
        {
            ""inputs"": [],
            ""name"": ""createSubscription"",
            ""outputs"": [
                { ""internalType"": ""uint256"", ""name"": ""subId"", ""type"": ""uint256"" }
            ],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint256"", ""name"": ""subId"", ""type"": ""uint256"" },
                { ""internalType"": ""address"", ""name"": ""consumer"", ""type"": ""address"" }
            ],
            ""name"": ""addConsumer"",
            ""outputs"": [],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint256"", ""name"": ""subId"", ""type"": ""uint256"" },
                { ""internalType"": ""address"", ""name"": ""consumer"", ""type"": ""address"" }
            ],
            ""name"": ""removeConsumer"",
            ""outputs"": [],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint256"", ""name"": ""subId"", ""type"": ""uint256"" }
            ],
            ""name"": ""getSubscription"",
            ""outputs"": [
                { ""internalType"": ""uint96"", ""name"": ""balance"", ""type"": ""uint96"" },
                { ""internalType"": ""uint96"", ""name"": ""nativeBalance"", ""type"": ""uint96"" },
                { ""internalType"": ""uint64"", ""name"": ""reqCount"", ""type"": ""uint64"" },
                { ""internalType"": ""address"", ""name"": ""subOwner"", ""type"": ""address"" },
                { ""internalType"": ""address[]"", ""name"": ""consumers"", ""type"": ""address[]"" }
            ],
            ""stateMutability"": ""view"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                {
                    ""components"": [
                        { ""internalType"": ""bytes32"", ""name"": ""keyHash"", ""type"": ""bytes32"" },
                        { ""internalType"": ""uint256"", ""name"": ""subId"", ""type"": ""uint256"" },
                        { ""internalType"": ""uint16"", ""name"": ""requestConfirmations"", ""type"": ""uint16"" },
                        { ""internalType"": ""uint32"", ""name"": ""callbackGasLimit"", ""type"": ""uint32"" },
                        { ""internalType"": ""uint32"", ""name"": ""numWords"", ""type"": ""uint32"" },
                        { ""internalType"": ""bytes"", ""name"": ""extraArgs"", ""type"": ""bytes"" }
                    ],
                    ""internalType"": ""struct VRFV2PlusClient.RandomWordsRequest"",
                    ""name"": ""req"",
                    ""type"": ""tuple""
                }
            ],
            ""name"": ""requestRandomWords"",
            ""outputs"": [
                { ""internalType"": ""uint256"", ""name"": ""requestId"", ""type"": ""uint256"" }
            ],
            ""stateMutability"": ""nonpayable"",
            ""type"": ""function""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint256"", ""name"": ""subId"", ""type"": ""uint256"" }
            ],
            ""name"": ""fundSubscriptionWithNative"",
            ""outputs"": [],
            ""stateMutability"": ""payable"",
            ""type"": ""function""
        },
        {
            ""anonymous"": false,
            ""inputs"": [
                { ""indexed"": true, ""internalType"": ""uint256"", ""name"": ""subId"", ""type"": ""uint256"" },
                { ""indexed"": false, ""internalType"": ""address"", ""name"": ""owner"", ""type"": ""address"" }
            ],
            ""name"": ""SubscriptionCreated"",
            ""type"": ""event""
        },
        {
            ""anonymous"": false,
            ""inputs"": [
                { ""indexed"": true, ""internalType"": ""uint256"", ""name"": ""requestId"", ""type"": ""uint256"" },
                { ""indexed"": false, ""internalType"": ""uint256"", ""name"": ""preSeed"", ""type"": ""uint256"" },
                { ""indexed"": true, ""internalType"": ""uint256"", ""name"": ""subId"", ""type"": ""uint256"" },
                { ""indexed"": false, ""internalType"": ""uint16"", ""name"": ""minimumRequestConfirmations"", ""type"": ""uint16"" },
                { ""indexed"": false, ""internalType"": ""uint32"", ""name"": ""callbackGasLimit"", ""type"": ""uint32"" },
                { ""indexed"": false, ""internalType"": ""uint32"", ""name"": ""numWords"", ""type"": ""uint32"" },
                { ""indexed"": false, ""internalType"": ""bytes"", ""name"": ""extraArgs"", ""type"": ""bytes"" },
                { ""indexed"": true, ""internalType"": ""address"", ""name"": ""sender"", ""type"": ""address"" }
            ],
            ""name"": ""RandomWordsRequested"",
            ""type"": ""event""
        },
        {
            ""inputs"": [
                { ""internalType"": ""uint256"", ""name"": ""subId"", ""type"": ""uint256"" },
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
                { ""indexed"": true, ""internalType"": ""uint256"", ""name"": ""subId"", ""type"": ""uint256"" },
                { ""indexed"": false, ""internalType"": ""address"", ""name"": ""consumer"", ""type"": ""address"" }
            ],
            ""name"": ""SubscriptionConsumerAdded"",
            ""type"": ""event""
        },
        {
            ""anonymous"": false,
            ""inputs"": [
                { ""indexed"": true, ""internalType"": ""uint256"", ""name"": ""requestId"", ""type"": ""uint256"" },
                { ""indexed"": false, ""internalType"": ""uint256"", ""name"": ""outputSeed"", ""type"": ""uint256"" },
                { ""indexed"": true, ""internalType"": ""uint256"", ""name"": ""subId"", ""type"": ""uint256"" },
                { ""indexed"": false, ""internalType"": ""uint96"", ""name"": ""payment"", ""type"": ""uint96"" },
                { ""indexed"": false, ""internalType"": ""bool"", ""name"": ""nativePayment"", ""type"": ""bool"" },
                { ""indexed"": false, ""internalType"": ""bool"", ""name"": ""success"", ""type"": ""bool"" },
                { ""indexed"": false, ""internalType"": ""bool"", ""name"": ""onlyPremium"", ""type"": ""bool"" }
            ],
            ""name"": ""RandomWordsFulfilled"",
            ""type"": ""event""
        },
        {
            ""anonymous"": false,
            ""inputs"": [
                { ""indexed"": true, ""internalType"": ""uint256"", ""name"": ""subId"", ""type"": ""uint256"" },
                { ""indexed"": false, ""internalType"": ""address"", ""name"": ""to"", ""type"": ""address"" },
                { ""indexed"": false, ""internalType"": ""uint256"", ""name"": ""amountLink"", ""type"": ""uint256"" },
                { ""indexed"": false, ""internalType"": ""uint256"", ""name"": ""amountNative"", ""type"": ""uint256"" }
            ],
            ""name"": ""SubscriptionCanceled"",
            ""type"": ""event""
        }
    ]";
}
