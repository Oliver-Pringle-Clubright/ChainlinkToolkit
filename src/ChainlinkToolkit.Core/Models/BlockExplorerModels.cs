namespace ChainlinkToolkit.Core.Models;

public record VerifyContractRequest(
    string ContractAddress,
    string SourceCode,
    string ContractName,
    string CompilerVersion,
    bool OptimizationUsed = false,
    int OptimizationRuns = 200,
    string? ConstructorArguments = null);
