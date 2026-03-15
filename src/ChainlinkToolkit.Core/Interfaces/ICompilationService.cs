using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

/// <summary>
/// Compiles Solidity contracts, parses build artifacts, and generates
/// consumer contract templates for Chainlink VRF and Functions.
/// </summary>
public interface ICompilationService
{
    /// <summary>
    /// Compiles a Solidity source file using the specified (or auto-detected) compiler toolchain.
    /// Returns the ABI and bytecode for the target contract.
    /// </summary>
    Task<CompilationResult> CompileContractAsync(
        string sourcePath,
        string? contractName = null,
        CompilerKind compiler = CompilerKind.Auto);

    /// <summary>
    /// Scans a project directory for compiled build artifacts (Foundry out/, Hardhat artifacts/, Truffle build/).
    /// Returns all discovered contract ABIs and bytecodes.
    /// </summary>
    Task<List<BuildArtifact>> ParseBuildArtifactsAsync(string projectPath);

    /// <summary>
    /// Generates a Solidity consumer contract template for the specified Chainlink service.
    /// </summary>
    ConsumerTemplate GenerateConsumerContract(
        string contractName,
        string serviceType,
        int chainId,
        string? subscriptionId = null);
}
