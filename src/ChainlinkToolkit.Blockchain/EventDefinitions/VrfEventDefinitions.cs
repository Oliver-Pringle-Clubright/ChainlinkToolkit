using System.Numerics;
using Nethereum.ABI.FunctionEncoding.Attributes;

namespace ChainlinkToolkit.Blockchain.EventDefinitions;

[Event("SubscriptionCreated")]
public class VrfSubscriptionCreatedEvent : IEventDTO
{
    [Parameter("uint256", "subId", 1, true)]
    public BigInteger SubId { get; set; }

    [Parameter("address", "owner", 2, false)]
    public string Owner { get; set; } = string.Empty;
}

[Event("SubscriptionFunded")]
public class VrfSubscriptionFundedEvent : IEventDTO
{
    [Parameter("uint256", "subId", 1, true)]
    public BigInteger SubId { get; set; }

    [Parameter("uint256", "oldBalance", 2, false)]
    public BigInteger OldBalance { get; set; }

    [Parameter("uint256", "newBalance", 3, false)]
    public BigInteger NewBalance { get; set; }
}

[Event("SubscriptionConsumerAdded")]
public class VrfConsumerAddedEvent : IEventDTO
{
    [Parameter("uint256", "subId", 1, true)]
    public BigInteger SubId { get; set; }

    [Parameter("address", "consumer", 2, false)]
    public string Consumer { get; set; } = string.Empty;
}

[Event("SubscriptionConsumerRemoved")]
public class VrfConsumerRemovedEvent : IEventDTO
{
    [Parameter("uint256", "subId", 1, true)]
    public BigInteger SubId { get; set; }

    [Parameter("address", "consumer", 2, false)]
    public string Consumer { get; set; } = string.Empty;
}

[Event("SubscriptionCanceled")]
public class VrfSubscriptionCanceledEvent : IEventDTO
{
    [Parameter("uint256", "subId", 1, true)]
    public BigInteger SubId { get; set; }

    [Parameter("address", "to", 2, false)]
    public string To { get; set; } = string.Empty;

    [Parameter("uint256", "amountLink", 3, false)]
    public BigInteger AmountLink { get; set; }

    [Parameter("uint256", "amountNative", 4, false)]
    public BigInteger AmountNative { get; set; }
}
