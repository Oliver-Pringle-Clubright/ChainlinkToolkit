using System.Numerics;
using Nethereum.ABI.FunctionEncoding.Attributes;

namespace ChainlinkToolkit.Blockchain.EventDefinitions;

[Event("SubscriptionCreated")]
public class FuncSubscriptionCreatedEvent : IEventDTO
{
    [Parameter("uint64", "subscriptionId", 1, true)]
    public ulong SubscriptionId { get; set; }

    [Parameter("address", "owner", 2, false)]
    public string Owner { get; set; } = string.Empty;
}

[Event("SubscriptionFunded")]
public class FuncSubscriptionFundedEvent : IEventDTO
{
    [Parameter("uint64", "subscriptionId", 1, true)]
    public ulong SubscriptionId { get; set; }

    [Parameter("uint256", "oldBalance", 2, false)]
    public BigInteger OldBalance { get; set; }

    [Parameter("uint256", "newBalance", 3, false)]
    public BigInteger NewBalance { get; set; }
}

[Event("SubscriptionConsumerAdded")]
public class FuncConsumerAddedEvent : IEventDTO
{
    [Parameter("uint64", "subscriptionId", 1, true)]
    public ulong SubscriptionId { get; set; }

    [Parameter("address", "consumer", 2, false)]
    public string Consumer { get; set; } = string.Empty;
}

[Event("SubscriptionConsumerRemoved")]
public class FuncConsumerRemovedEvent : IEventDTO
{
    [Parameter("uint64", "subscriptionId", 1, true)]
    public ulong SubscriptionId { get; set; }

    [Parameter("address", "consumer", 2, false)]
    public string Consumer { get; set; } = string.Empty;
}

[Event("SubscriptionCanceled")]
public class FuncSubscriptionCanceledEvent : IEventDTO
{
    [Parameter("uint64", "subscriptionId", 1, true)]
    public ulong SubscriptionId { get; set; }

    [Parameter("uint256", "fundsReturned", 2, false)]
    public BigInteger FundsReturned { get; set; }

    [Parameter("address", "to", 3, false)]
    public string To { get; set; } = string.Empty;
}
