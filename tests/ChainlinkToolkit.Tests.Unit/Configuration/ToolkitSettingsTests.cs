using ChainlinkToolkit.Core.Configuration;
using FluentAssertions;
using Xunit;

namespace ChainlinkToolkit.Tests.Unit.Configuration;

public class ToolkitSettingsTests
{
    [Fact]
    public void ToolkitSettings_DefaultValues_AreCorrect()
    {
        var settings = new ToolkitSettings();

        settings.DefaultNetwork.Should().Be("Ethereum Sepolia");
        settings.MaxConcurrentRpcCalls.Should().Be(10);
        settings.TransactionTimeoutSeconds.Should().Be(120);
        settings.Networks.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void ToolkitSettings_SqlConnectionString_HasDefault()
    {
        var settings = new ToolkitSettings();

        settings.SqlConnectionString.Should().NotBeNullOrWhiteSpace();
        settings.SqlConnectionString.Should().Contain("ChainlinkToolkit");
    }

    [Fact]
    public void ToolkitSettings_ProjectScanRoot_HasDefault()
    {
        var settings = new ToolkitSettings();

        settings.ProjectScanRoot.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void RateLimitSettings_DefaultValues_AreCorrect()
    {
        var rateLimit = new RateLimitSettings();

        rateLimit.MaxRequestsPerSecond.Should().Be(25);
        rateLimit.MaxConcurrentPerEndpoint.Should().Be(10);
    }

    [Fact]
    public void ToolkitSettings_RateLimit_HasDefaultInstance()
    {
        var settings = new ToolkitSettings();

        settings.RateLimit.Should().NotBeNull();
        settings.RateLimit.MaxRequestsPerSecond.Should().Be(25);
        settings.RateLimit.MaxConcurrentPerEndpoint.Should().Be(10);
    }

    [Fact]
    public void McpSettings_DefaultValues_AreCorrect()
    {
        var mcp = new McpSettings();

        mcp.Enabled.Should().BeTrue();
        mcp.ServerName.Should().Be("chainlink-toolkit");
        mcp.ServerVersion.Should().Be("1.0.0");
    }

    [Fact]
    public void ToolkitSettings_Mcp_HasDefaultInstance()
    {
        var settings = new ToolkitSettings();

        settings.Mcp.Should().NotBeNull();
        settings.Mcp.Enabled.Should().BeTrue();
    }

    [Fact]
    public void ToolkitSettings_CanSetCustomValues()
    {
        var settings = new ToolkitSettings
        {
            DefaultNetwork = "Polygon Mainnet",
            MaxConcurrentRpcCalls = 20,
            TransactionTimeoutSeconds = 300
        };

        settings.DefaultNetwork.Should().Be("Polygon Mainnet");
        settings.MaxConcurrentRpcCalls.Should().Be(20);
        settings.TransactionTimeoutSeconds.Should().Be(300);
    }

    [Fact]
    public void RateLimitSettings_CanSetCustomValues()
    {
        var rateLimit = new RateLimitSettings
        {
            MaxRequestsPerSecond = 50,
            MaxConcurrentPerEndpoint = 20
        };

        rateLimit.MaxRequestsPerSecond.Should().Be(50);
        rateLimit.MaxConcurrentPerEndpoint.Should().Be(20);
    }
}
