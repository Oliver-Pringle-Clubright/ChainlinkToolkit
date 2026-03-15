namespace ChainlinkToolkit.Core.Models;

/// <summary>
/// Declarative manifest for a Chainlink project — specifies what chains, contracts,
/// and services the project needs. Stored as chainlink.json in the project root.
/// </summary>
public class ProjectManifest
{
    public string ProjectName { get; set; } = string.Empty;
    public string? ProjectPath { get; set; }
    public Dictionary<string, ChainManifest> Chains { get; set; } = new();
    public FundingConfig Funding { get; set; } = new();
}

public class ChainManifest
{
    public List<ContractManifest> Contracts { get; set; } = new();
}

public class ContractManifest
{
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public List<string> Needs { get; set; } = new(); // "vrf", "functions"
    /// <summary>Path to the Solidity source file (relative to project root or absolute).</summary>
    public string? SourcePath { get; set; }
    /// <summary>Compiled bytecode (hex-encoded). Populated after compilation or parsed from artifacts.</summary>
    public string? Bytecode { get; set; }
}

public class FundingConfig
{
    public decimal MinLinkPerVrfSubscription { get; set; } = 5.0m;
    public decimal MinLinkPerFunctionsSubscription { get; set; } = 5.0m;
}

/// <summary>
/// Result of provisioning a project — what was created, funded, and any errors.
/// </summary>
public class ProvisionResult
{
    public string ProjectName { get; set; } = string.Empty;
    public List<ProvisionAction> Actions { get; set; } = new();
    public List<string> Errors { get; set; } = new();
    public bool FullyProvisioned => Errors.Count == 0;
}

public class ProvisionAction
{
    public string ChainName { get; set; } = string.Empty;
    public int ChainId { get; set; }
    public string ActionType { get; set; } = string.Empty; // "CreateVrfSubscription", "AddVrfConsumer", "FundVrfSubscription", etc.
    public string Description { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? TransactionHash { get; set; }
    public string? Error { get; set; }
}

/// <summary>
/// Health status of a project's Chainlink integrations across all chains.
/// </summary>
public class ProjectHealthReport
{
    public string ProjectName { get; set; } = string.Empty;
    public bool Healthy => Issues.Count == 0;
    public List<ChainHealthStatus> Chains { get; set; } = new();
    public List<string> Issues { get; set; } = new();
}

public class ChainHealthStatus
{
    public string ChainName { get; set; } = string.Empty;
    public int ChainId { get; set; }
    public bool Reachable { get; set; }
    public List<SubscriptionHealth> VrfSubscriptions { get; set; } = new();
    public List<SubscriptionHealth> FunctionsSubscriptions { get; set; } = new();
}

public class SubscriptionHealth
{
    public string SubscriptionId { get; set; } = string.Empty;
    public decimal LinkBalance { get; set; }
    public decimal MinRequired { get; set; }
    public bool Funded => LinkBalance >= MinRequired;
    public List<string> Consumers { get; set; } = new();
    public List<string> MissingConsumers { get; set; } = new();
    public bool AllConsumersRegistered => MissingConsumers.Count == 0;
}
