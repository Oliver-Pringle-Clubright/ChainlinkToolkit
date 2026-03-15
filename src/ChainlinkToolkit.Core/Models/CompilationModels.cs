namespace ChainlinkToolkit.Core.Models;

/// <summary>
/// Which Solidity compiler toolchain to use.
/// </summary>
public enum CompilerKind
{
    /// <summary>Auto-detect from project files (foundry.toml → Foundry, hardhat.config.* → Hardhat, else solc).</summary>
    Auto,
    /// <summary>Direct solc invocation.</summary>
    Solc,
    /// <summary>Foundry (forge build).</summary>
    Foundry,
    /// <summary>Hardhat (npx hardhat compile).</summary>
    Hardhat
}

/// <summary>
/// Result of compiling a Solidity contract.
/// </summary>
public class CompilationResult
{
    public bool Success { get; set; }
    public string ContractName { get; set; } = string.Empty;
    public string? Abi { get; set; }
    public string? Bytecode { get; set; }
    public string? CompilerVersion { get; set; }
    public CompilerKind CompilerUsed { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
}

/// <summary>
/// A compiled contract artifact found in a build output directory.
/// </summary>
public class BuildArtifact
{
    public string ContractName { get; set; } = string.Empty;
    public string? Abi { get; set; }
    public string? Bytecode { get; set; }
    public string? SourcePath { get; set; }
    public string? CompilerVersion { get; set; }
    public string ArtifactPath { get; set; } = string.Empty;
}

/// <summary>
/// A generated Solidity consumer contract template.
/// </summary>
public class ConsumerTemplate
{
    public string ContractName { get; set; } = string.Empty;
    public string SourceCode { get; set; } = string.Empty;
    public string ServiceType { get; set; } = string.Empty; // "vrf" or "functions"
    public string SolidityVersion { get; set; } = "0.8.20";
}

/// <summary>
/// Composite result of the deploy-and-register orchestration flow.
/// </summary>
public class DeployAndRegisterResult
{
    public bool Success { get; set; }
    public string ContractName { get; set; } = string.Empty;
    public string? ContractAddress { get; set; }
    public string? TransactionHash { get; set; }
    public int ChainId { get; set; }
    public CompilationResult? Compilation { get; set; }
    public List<ConsumerRegistration> Registrations { get; set; } = new();
    public List<string> Errors { get; set; } = new();
    public bool ManifestUpdated { get; set; }
}

/// <summary>
/// Result of registering a deployed contract as a consumer on a subscription.
/// </summary>
public class ConsumerRegistration
{
    public string ServiceType { get; set; } = string.Empty; // "vrf" or "functions"
    public string SubscriptionId { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? TransactionHash { get; set; }
    public string? Error { get; set; }
}
