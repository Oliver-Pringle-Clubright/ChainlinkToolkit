using ChainlinkToolkit.Core.Models;
using FluentAssertions;
using Xunit;

namespace ChainlinkToolkit.Tests.Unit.Services;

public class GasEstimationServiceTests
{
    [Fact]
    public void GasEstimation_CreatesRecordWithCorrectValues()
    {
        var estimation = new GasEstimation(
            EstimatedGasUnits: 21000,
            GasPriceGwei: 30.5m,
            CostInNativeToken: 0.0006405m,
            CostInUsd: 1.28m,
            NativeTokenSymbol: "ETH",
            NativeTokenUsdPrice: 2000m);

        estimation.EstimatedGasUnits.Should().Be(21000);
        estimation.GasPriceGwei.Should().Be(30.5m);
        estimation.CostInNativeToken.Should().Be(0.0006405m);
        estimation.CostInUsd.Should().Be(1.28m);
        estimation.NativeTokenSymbol.Should().Be("ETH");
        estimation.NativeTokenUsdPrice.Should().Be(2000m);
    }

    [Fact]
    public void GasEstimation_CostCalculation_IsCorrect()
    {
        // Simulate the same math that GasEstimationService does
        long gasUnits = 100_000;
        decimal gasPriceGwei = 20m;
        decimal costInNative = gasUnits * gasPriceGwei / 1_000_000_000m;
        decimal usdPrice = 3000m;
        decimal costInUsd = costInNative * usdPrice;

        var estimation = new GasEstimation(
            gasUnits, gasPriceGwei, costInNative, costInUsd, "ETH", usdPrice);

        // 100000 * 20 / 1_000_000_000 = 0.002 ETH
        estimation.CostInNativeToken.Should().Be(0.002m);
        // 0.002 * 3000 = 6.0 USD
        estimation.CostInUsd.Should().Be(6.0m);
    }

    [Fact]
    public void GasEstimation_WithZeroUsdPrice_CostInUsdIsZero()
    {
        long gasUnits = 50_000;
        decimal gasPriceGwei = 15m;
        decimal costInNative = gasUnits * gasPriceGwei / 1_000_000_000m;
        decimal usdPrice = 0m;
        decimal costInUsd = costInNative * usdPrice;

        var estimation = new GasEstimation(
            gasUnits, gasPriceGwei, costInNative, costInUsd, "MATIC", usdPrice);

        estimation.CostInUsd.Should().Be(0m);
        estimation.NativeTokenSymbol.Should().Be("MATIC");
        estimation.NativeTokenUsdPrice.Should().Be(0m);
    }

    [Fact]
    public void GasEstimation_RecordEquality_WorksCorrectly()
    {
        var a = new GasEstimation(21000, 30m, 0.00063m, 1.26m, "ETH", 2000m);
        var b = new GasEstimation(21000, 30m, 0.00063m, 1.26m, "ETH", 2000m);

        a.Should().Be(b);
    }

    [Fact]
    public void GasEstimation_RecordInequality_WorksCorrectly()
    {
        var a = new GasEstimation(21000, 30m, 0.00063m, 1.26m, "ETH", 2000m);
        var b = new GasEstimation(42000, 30m, 0.00063m, 1.26m, "ETH", 2000m);

        a.Should().NotBe(b);
    }

    [Fact]
    public void GasEstimation_WithHighGas_HandlesLargeValues()
    {
        long gasUnits = 10_000_000; // 10M gas (complex contract deployment)
        decimal gasPriceGwei = 100m;
        decimal costInNative = gasUnits * gasPriceGwei / 1_000_000_000m;
        decimal usdPrice = 4000m;
        decimal costInUsd = costInNative * usdPrice;

        var estimation = new GasEstimation(
            gasUnits, gasPriceGwei, costInNative, costInUsd, "ETH", usdPrice);

        // 10_000_000 * 100 / 1_000_000_000 = 1.0 ETH
        estimation.CostInNativeToken.Should().Be(1.0m);
        // 1.0 * 4000 = 4000 USD
        estimation.CostInUsd.Should().Be(4000m);
    }
}
