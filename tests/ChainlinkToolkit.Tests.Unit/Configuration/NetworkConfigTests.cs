using System.Text.Json;
using ChainlinkToolkit.Core.Configuration;
using FluentAssertions;
using Xunit;

namespace ChainlinkToolkit.Tests.Unit.Configuration;

public class NetworkConfigTests
{
    [Fact]
    public void NetworkConfig_JsonRoundTrip_PreservesAllProperties()
    {
        var config = new NetworkConfig
        {
            Name = "Ethereum Sepolia",
            ChainId = 11155111,
            RpcUrl = "https://rpc.sepolia.org",
            IsTestnet = true,
            NativeCurrencySymbol = "ETH",
            NativeCurrencyName = "Ether",
            LinkTokenAddress = "0x779877A7B0D9E8603169DdbD7836e478b4624789",
            ExplorerUrl = "https://sepolia.etherscan.io"
        };
        config.Tokens["LINK"] = "0x779877A7B0D9E8603169DdbD7836e478b4624789";
        config.PriceFeeds["ETH/USD"] = "0x694AA1769357215DE4FAC081bf1f309aDC325306";

        var json = JsonSerializer.Serialize(config);
        var deserialized = JsonSerializer.Deserialize<NetworkConfig>(json);

        deserialized.Should().NotBeNull();
        deserialized!.Name.Should().Be("Ethereum Sepolia");
        deserialized.ChainId.Should().Be(11155111);
        deserialized.RpcUrl.Should().Be("https://rpc.sepolia.org");
        deserialized.IsTestnet.Should().BeTrue();
        deserialized.NativeCurrencySymbol.Should().Be("ETH");
        deserialized.NativeCurrencyName.Should().Be("Ether");
        deserialized.LinkTokenAddress.Should().Be("0x779877A7B0D9E8603169DdbD7836e478b4624789");
        deserialized.ExplorerUrl.Should().Be("https://sepolia.etherscan.io");
        deserialized.Tokens.Should().ContainKey("LINK");
        deserialized.PriceFeeds.Should().ContainKey("ETH/USD");
    }

    [Fact]
    public void GetTokenAddress_WithKnownSymbol_ReturnsAddress()
    {
        var config = new NetworkConfig
        {
            Name = "Test",
            ChainId = 1,
            RpcUrl = "https://test.rpc"
        };
        config.Tokens["LINK"] = "0xLinkAddress";
        config.Tokens["WETH"] = "0xWethAddress";

        config.GetTokenAddress("LINK").Should().Be("0xLinkAddress");
    }

    [Fact]
    public void GetTokenAddress_IsCaseInsensitive()
    {
        var config = new NetworkConfig
        {
            Name = "Test",
            ChainId = 1,
            RpcUrl = "https://test.rpc"
        };
        config.Tokens["LINK"] = "0xLinkAddress";

        config.GetTokenAddress("link").Should().Be("0xLinkAddress");
        config.GetTokenAddress("Link").Should().Be("0xLinkAddress");
    }

    [Fact]
    public void GetTokenAddress_WithUnknownSymbol_ReturnsNull()
    {
        var config = new NetworkConfig
        {
            Name = "Test",
            ChainId = 1,
            RpcUrl = "https://test.rpc"
        };
        config.Tokens["LINK"] = "0xLinkAddress";

        config.GetTokenAddress("UNKNOWN").Should().BeNull();
    }

    [Fact]
    public void GetPriceFeedAddress_WithKnownPair_ReturnsAddress()
    {
        var config = new NetworkConfig
        {
            Name = "Test",
            ChainId = 1,
            RpcUrl = "https://test.rpc"
        };
        config.PriceFeeds["ETH/USD"] = "0xEthUsdFeed";

        config.GetPriceFeedAddress("ETH/USD").Should().Be("0xEthUsdFeed");
    }

    [Fact]
    public void GetPriceFeedAddress_IsCaseInsensitive()
    {
        var config = new NetworkConfig
        {
            Name = "Test",
            ChainId = 1,
            RpcUrl = "https://test.rpc"
        };
        config.PriceFeeds["ETH/USD"] = "0xEthUsdFeed";

        config.GetPriceFeedAddress("eth/usd").Should().Be("0xEthUsdFeed");
    }

    [Fact]
    public void GetPriceFeedAddress_WithUnknownPair_ReturnsNull()
    {
        var config = new NetworkConfig
        {
            Name = "Test",
            ChainId = 1,
            RpcUrl = "https://test.rpc"
        };

        config.GetPriceFeedAddress("BTC/USD").Should().BeNull();
    }

    [Fact]
    public void NetworkConfig_DefaultValues_AreCorrect()
    {
        var config = new NetworkConfig
        {
            Name = "Test",
            ChainId = 1,
            RpcUrl = "https://test.rpc"
        };

        config.NativeCurrencySymbol.Should().Be("ETH");
        config.NativeCurrencyName.Should().Be("Ether");
        config.IsTestnet.Should().BeFalse();
        config.Tokens.Should().BeEmpty();
        config.PriceFeeds.Should().BeEmpty();
        config.CustomContracts.Should().BeEmpty();
    }
}
