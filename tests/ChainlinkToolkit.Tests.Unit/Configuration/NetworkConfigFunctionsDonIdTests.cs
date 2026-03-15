using System.Text.Json;
using ChainlinkToolkit.Core.Configuration;
using FluentAssertions;
using Xunit;

namespace ChainlinkToolkit.Tests.Unit.Configuration;

public class NetworkConfigFunctionsDonIdTests
{
    [Fact]
    public void NetworkConfig_FunctionsDonId_DefaultsToNull()
    {
        var config = new NetworkConfig
        {
            Name = "Test",
            ChainId = 1,
            RpcUrl = "https://test.rpc"
        };
        config.FunctionsDonId.Should().BeNull();
    }

    [Fact]
    public void NetworkConfig_FunctionsDonId_RoundTripsViaJson()
    {
        var config = new NetworkConfig
        {
            Name = "Sepolia",
            ChainId = 11155111,
            RpcUrl = "https://rpc.sepolia.org",
            FunctionsDonId = "fun-ethereum-sepolia-1"
        };
        var json = JsonSerializer.Serialize(config);
        var deserialized = JsonSerializer.Deserialize<NetworkConfig>(json);
        deserialized!.FunctionsDonId.Should().Be("fun-ethereum-sepolia-1");
    }

    [Fact]
    public void NetworkConfig_WithoutFunctionsDonId_DeserializesGracefully()
    {
        var json = """{"Name":"Test","ChainId":1,"RpcUrl":"https://test.rpc"}""";
        var config = JsonSerializer.Deserialize<NetworkConfig>(json);
        config!.FunctionsDonId.Should().BeNull();
    }

    [Fact]
    public void NetworkConfig_FunctionsDonId_CanBeSetAndRead()
    {
        var config = new NetworkConfig
        {
            Name = "Avalanche Fuji",
            ChainId = 43113,
            RpcUrl = "https://rpc.fuji.avax.network",
            FunctionsDonId = "fun-avalanche-fuji-1"
        };
        config.FunctionsDonId.Should().Be("fun-avalanche-fuji-1");
    }

    [Fact]
    public void NetworkConfig_FunctionsRouterAddress_WithDonId_BothSerialize()
    {
        var config = new NetworkConfig
        {
            Name = "Sepolia",
            ChainId = 11155111,
            RpcUrl = "https://rpc.sepolia.org",
            FunctionsRouterAddress = "0xb83E47C2bC239B3bf370bc41e1459A34b41238D0",
            FunctionsDonId = "fun-ethereum-sepolia-1"
        };
        var json = JsonSerializer.Serialize(config);
        var deserialized = JsonSerializer.Deserialize<NetworkConfig>(json);

        deserialized!.FunctionsRouterAddress.Should().Be("0xb83E47C2bC239B3bf370bc41e1459A34b41238D0");
        deserialized.FunctionsDonId.Should().Be("fun-ethereum-sepolia-1");
    }
}
