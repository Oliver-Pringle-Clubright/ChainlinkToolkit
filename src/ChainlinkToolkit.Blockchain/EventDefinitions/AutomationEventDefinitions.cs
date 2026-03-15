using System.Numerics;
using Nethereum.ABI.FunctionEncoding.Attributes;

namespace ChainlinkToolkit.Blockchain.EventDefinitions;

/// <summary>
/// UpkeepPerformed event emitted by the KeeperRegistry when an upkeep is executed.
/// </summary>
[Event("UpkeepPerformed")]
public class UpkeepPerformedEvent : IEventDTO
{
    [Parameter("uint256", "id", 1, true)]
    public virtual BigInteger Id { get; set; }

    [Parameter("bool", "success", 2, true)]
    public virtual bool Success { get; set; }

    [Parameter("uint96", "totalPayment", 3, false)]
    public virtual BigInteger TotalPayment { get; set; }

    [Parameter("uint256", "gasUsed", 4, false)]
    public virtual BigInteger GasUsed { get; set; }

    [Parameter("uint256", "gasOverhead", 5, false)]
    public virtual BigInteger GasOverhead { get; set; }

    [Parameter("bytes", "trigger", 6, false)]
    public virtual byte[] Trigger { get; set; } = Array.Empty<byte>();
}
