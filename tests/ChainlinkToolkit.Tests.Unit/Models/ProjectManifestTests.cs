using System.Text.Json;
using ChainlinkToolkit.Core.Models;
using FluentAssertions;
using Xunit;

namespace ChainlinkToolkit.Tests.Unit.Models;

public class ProjectManifestTests
{
    [Fact]
    public void ProjectManifest_RoundTripsViaJson()
    {
        var manifest = new ProjectManifest
        {
            ProjectName = "TestProject",
            ProjectPath = "/home/user/projects/test",
            Chains = new Dictionary<string, ChainManifest>
            {
                ["ethereum-sepolia"] = new ChainManifest
                {
                    Contracts = new List<ContractManifest>
                    {
                        new ContractManifest
                        {
                            Name = "MyVRFConsumer",
                            Address = "0xABC",
                            Needs = new List<string> { "vrf" }
                        },
                        new ContractManifest
                        {
                            Name = "MyFunctionsConsumer",
                            Address = "0xDEF",
                            Needs = new List<string> { "functions" }
                        }
                    }
                }
            }
        };

        var json = JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true });
        var deserialized = JsonSerializer.Deserialize<ProjectManifest>(json);

        deserialized!.ProjectName.Should().Be("TestProject");
        deserialized.ProjectPath.Should().Be("/home/user/projects/test");
        deserialized.Chains.Should().ContainKey("ethereum-sepolia");

        var chain = deserialized.Chains["ethereum-sepolia"];
        chain.Contracts.Should().HaveCount(2);
        chain.Contracts[0].Name.Should().Be("MyVRFConsumer");
        chain.Contracts[0].Address.Should().Be("0xABC");
        chain.Contracts[0].Needs.Should().Contain("vrf");
        chain.Contracts[1].Name.Should().Be("MyFunctionsConsumer");
        chain.Contracts[1].Needs.Should().Contain("functions");
    }

    [Fact]
    public void ProjectManifest_DefaultValues_AreCorrect()
    {
        var manifest = new ProjectManifest();

        manifest.ProjectName.Should().BeEmpty();
        manifest.ProjectPath.Should().BeNull();
        manifest.Chains.Should().BeEmpty();
        manifest.Funding.Should().NotBeNull();
    }

    [Fact]
    public void FundingConfig_DefaultValues_AreCorrect()
    {
        var funding = new FundingConfig();

        funding.MinLinkPerVrfSubscription.Should().Be(5.0m);
        funding.MinLinkPerFunctionsSubscription.Should().Be(5.0m);
    }

    [Fact]
    public void FundingConfig_RoundTripsViaJson()
    {
        var funding = new FundingConfig
        {
            MinLinkPerVrfSubscription = 10.0m,
            MinLinkPerFunctionsSubscription = 3.5m
        };

        var json = JsonSerializer.Serialize(funding);
        var deserialized = JsonSerializer.Deserialize<FundingConfig>(json);

        deserialized!.MinLinkPerVrfSubscription.Should().Be(10.0m);
        deserialized.MinLinkPerFunctionsSubscription.Should().Be(3.5m);
    }

    [Fact]
    public void ContractManifest_DefaultValues_AreCorrect()
    {
        var contract = new ContractManifest();

        contract.Name.Should().BeEmpty();
        contract.Address.Should().BeEmpty();
        contract.Needs.Should().BeEmpty();
    }

    [Fact]
    public void ProvisionResult_TracksActions()
    {
        var result = new ProvisionResult { ProjectName = "Test" };
        result.Actions.Add(new ProvisionAction
        {
            Description = "Created VRF subscription",
            ChainName = "ethereum-sepolia",
            ChainId = 11155111,
            ActionType = "CreateVrfSubscription",
            Success = true,
            TransactionHash = "0x123"
        });
        result.Actions.Add(new ProvisionAction
        {
            Description = "Failed to fund",
            ChainName = "ethereum-sepolia",
            ChainId = 11155111,
            ActionType = "FundVrfSubscription",
            Success = false,
            Error = "Insufficient balance"
        });

        result.Actions.Should().HaveCount(2);
        result.Actions[0].Success.Should().BeTrue();
        result.Actions[0].TransactionHash.Should().Be("0x123");
        result.Actions[1].Error.Should().Be("Insufficient balance");
        result.Actions[1].Success.Should().BeFalse();
    }

    [Fact]
    public void ProvisionResult_FullyProvisioned_WhenNoErrors()
    {
        var result = new ProvisionResult { ProjectName = "Test" };
        result.FullyProvisioned.Should().BeTrue();
    }

    [Fact]
    public void ProvisionResult_NotFullyProvisioned_WhenErrorsExist()
    {
        var result = new ProvisionResult { ProjectName = "Test" };
        result.Errors.Add("Something went wrong");
        result.FullyProvisioned.Should().BeFalse();
    }

    [Fact]
    public void ProjectManifest_MultipleChains_RoundTripsCorrectly()
    {
        var manifest = new ProjectManifest
        {
            ProjectName = "MultiChainProject",
            Chains = new Dictionary<string, ChainManifest>
            {
                ["ethereum-sepolia"] = new ChainManifest
                {
                    Contracts = new List<ContractManifest>
                    {
                        new ContractManifest { Name = "ConsumerA", Address = "0x111", Needs = new List<string> { "vrf" } }
                    }
                },
                ["polygon-amoy"] = new ChainManifest
                {
                    Contracts = new List<ContractManifest>
                    {
                        new ContractManifest { Name = "ConsumerB", Address = "0x222", Needs = new List<string> { "functions" } }
                    }
                }
            }
        };

        var json = JsonSerializer.Serialize(manifest);
        var deserialized = JsonSerializer.Deserialize<ProjectManifest>(json);

        deserialized!.Chains.Should().HaveCount(2);
        deserialized.Chains.Should().ContainKey("ethereum-sepolia");
        deserialized.Chains.Should().ContainKey("polygon-amoy");
    }

    [Fact]
    public void ProjectHealthReport_Healthy_WhenNoIssues()
    {
        var report = new ProjectHealthReport { ProjectName = "Test" };
        report.Healthy.Should().BeTrue();
        report.Issues.Should().BeEmpty();
    }

    [Fact]
    public void ProjectHealthReport_NotHealthy_WhenIssuesExist()
    {
        var report = new ProjectHealthReport { ProjectName = "Test" };
        report.Issues.Add("VRF subscription underfunded");
        report.Healthy.Should().BeFalse();
    }

    [Fact]
    public void SubscriptionHealth_Funded_WhenBalanceMeetsMinimum()
    {
        var health = new SubscriptionHealth
        {
            SubscriptionId = "123",
            LinkBalance = 10.0m,
            MinRequired = 5.0m,
            Consumers = new List<string> { "0xAAA" }
        };
        health.Funded.Should().BeTrue();
    }

    [Fact]
    public void SubscriptionHealth_NotFunded_WhenBalanceBelowMinimum()
    {
        var health = new SubscriptionHealth
        {
            SubscriptionId = "123",
            LinkBalance = 2.0m,
            MinRequired = 5.0m
        };
        health.Funded.Should().BeFalse();
    }

    [Fact]
    public void SubscriptionHealth_AllConsumersRegistered_WhenNoneMissing()
    {
        var health = new SubscriptionHealth
        {
            SubscriptionId = "456",
            Consumers = new List<string> { "0xAAA", "0xBBB" },
            MissingConsumers = new List<string>()
        };
        health.AllConsumersRegistered.Should().BeTrue();
    }

    [Fact]
    public void SubscriptionHealth_NotAllConsumersRegistered_WhenSomeMissing()
    {
        var health = new SubscriptionHealth
        {
            SubscriptionId = "456",
            Consumers = new List<string> { "0xAAA" },
            MissingConsumers = new List<string> { "0xBBB" }
        };
        health.AllConsumersRegistered.Should().BeFalse();
    }
}
