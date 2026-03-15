using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class CompilationTools
{
    [McpServerTool, Description(
        "Compile a Solidity source file using solc, Foundry (forge build), or Hardhat. " +
        "Auto-detects the compiler from the project structure (foundry.toml, hardhat.config.*). " +
        "Returns the ABI and bytecode for the specified contract.")]
    public static async Task<string> compile_contract(
        IServiceProvider serviceProvider,
        [Description("Absolute path to the .sol source file")] string sourcePath,
        [Description("Name of the contract to extract (defaults to file name)")] string? contractName = null,
        [Description("Compiler to use: Auto, Solc, Foundry, or Hardhat (default: Auto)")] string? compiler = null)
    {
        var service = serviceProvider.GetRequiredService<ICompilationService>();
        var kind = ParseCompilerKind(compiler);
        var result = await service.CompileContractAsync(sourcePath, contractName, kind);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description(
        "Scan a project directory for compiled Solidity build artifacts. " +
        "Supports Foundry (out/), Hardhat (artifacts/), and Truffle (build/contracts/) output formats. " +
        "Returns all discovered contract ABIs and bytecodes.")]
    public static async Task<string> parse_build_artifacts(
        IServiceProvider serviceProvider,
        [Description("Root directory of the Solidity project to scan")] string projectPath)
    {
        var service = serviceProvider.GetRequiredService<ICompilationService>();
        var artifacts = await service.ParseBuildArtifactsAsync(projectPath);
        return JsonSerializer.Serialize(new
        {
            count = artifacts.Count,
            artifacts = artifacts.Select(a => new
            {
                a.ContractName,
                a.SourcePath,
                a.CompilerVersion,
                a.ArtifactPath,
                hasAbi = !string.IsNullOrEmpty(a.Abi),
                hasBytecode = !string.IsNullOrEmpty(a.Bytecode),
                bytecodeLength = a.Bytecode?.Length ?? 0
            })
        });
    }

    [McpServerTool, Description(
        "Generate a Solidity consumer contract template for Chainlink VRF or Functions. " +
        "Outputs ready-to-compile source code with the correct imports, constructor, and callback. " +
        "The template uses the network's coordinator/router addresses from the toolkit configuration.")]
    public static Task<string> generate_consumer_contract(
        IServiceProvider serviceProvider,
        [Description("Name for the generated contract (e.g. 'MyVRFConsumer')")] string contractName,
        [Description("Chainlink service type: 'vrf' or 'functions'")] string serviceType,
        [Description("Chain ID (used to look up coordinator/router addresses)")] int chainId,
        [Description("Optional subscription ID to embed in the template")] string? subscriptionId = null,
        [Description("Optional file path to write the generated .sol file to")] string? outputPath = null)
    {
        var service = serviceProvider.GetRequiredService<ICompilationService>();
        var template = service.GenerateConsumerContract(contractName, serviceType, chainId, subscriptionId);

        if (!string.IsNullOrEmpty(outputPath))
        {
            var dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(outputPath, template.SourceCode);
        }

        return Task.FromResult(JsonSerializer.Serialize(new
        {
            template.ContractName,
            template.ServiceType,
            template.SolidityVersion,
            sourceCode = template.SourceCode,
            writtenTo = outputPath
        }));
    }

    [McpServerTool, Description(
        "Full pipeline: compile a Solidity contract, deploy it on-chain, register it as a consumer " +
        "on VRF and/or Functions subscriptions, and update the project's chainlink.json manifest. " +
        "If no sourcePath/bytecode is provided, attempts to find existing build artifacts in the project. " +
        "Requires an active wallet with sufficient ETH for gas and LINK for funding.")]
    public static async Task<string> deploy_and_register(
        IServiceProvider serviceProvider,
        [Description("The contract name")] string contractName,
        [Description("Chain ID to deploy to")] int chainId,
        [Description("Path to the project root (where chainlink.json is or will be created)")] string projectPath,
        [Description("Path to .sol source file (optional — will look in build artifacts if not provided)")] string? sourcePath = null,
        [Description("Pre-compiled bytecode hex (optional — will compile if not provided)")] string? bytecode = null,
        [Description("Contract ABI JSON (optional — will be extracted from compilation)")] string? abi = null,
        [Description("VRF subscription ID to register on (optional)")] string? vrfSubscriptionId = null,
        [Description("Functions subscription ID to register on (optional)")] string? functionsSubscriptionId = null,
        [Description("JSON array of constructor arguments (optional)")] string? constructorArgsJson = null,
        [Description("Compiler to use: Auto, Solc, Foundry, Hardhat (default: Auto)")] string? compiler = null)
    {
        var compilationService = serviceProvider.GetRequiredService<ICompilationService>();
        var contractService = serviceProvider.GetRequiredService<IContractService>();
        var provisionService = serviceProvider.GetRequiredService<IProvisionService>();

        var result = new DeployAndRegisterResult
        {
            ContractName = contractName,
            ChainId = chainId
        };

        // ── Step 1: Get ABI + bytecode ───────────────────────────────
        if (string.IsNullOrEmpty(bytecode) || string.IsNullOrEmpty(abi))
        {
            // Try compiling from source
            if (!string.IsNullOrEmpty(sourcePath))
            {
                var kind = ParseCompilerKind(compiler);
                var compilation = await compilationService.CompileContractAsync(sourcePath, contractName, kind);
                result.Compilation = compilation;

                if (!compilation.Success)
                {
                    result.Errors.AddRange(compilation.Errors);
                    return JsonSerializer.Serialize(result);
                }

                abi ??= compilation.Abi;
                bytecode ??= compilation.Bytecode;
            }

            // Still missing? Try parsing existing build artifacts
            if (string.IsNullOrEmpty(bytecode) || string.IsNullOrEmpty(abi))
            {
                var artifacts = await compilationService.ParseBuildArtifactsAsync(projectPath);
                var match = artifacts.FirstOrDefault(a =>
                    a.ContractName.Equals(contractName, StringComparison.OrdinalIgnoreCase));

                if (match is not null)
                {
                    abi ??= match.Abi;
                    bytecode ??= match.Bytecode;
                }
            }
        }

        if (string.IsNullOrEmpty(bytecode))
        {
            result.Errors.Add("No bytecode available. Provide sourcePath, bytecode, or ensure build artifacts exist.");
            return JsonSerializer.Serialize(result);
        }

        if (string.IsNullOrEmpty(abi))
        {
            result.Errors.Add("No ABI available. Provide abi, sourcePath, or ensure build artifacts exist.");
            return JsonSerializer.Serialize(result);
        }

        // ── Step 2: Deploy ───────────────────────────────────────────
        try
        {
            var constructorArgs = ParseArgs(constructorArgsJson);
            var deployment = await contractService.DeployContractAsync(abi, bytecode, chainId, constructorArgs);
            result.ContractAddress = deployment.ContractAddress;
            result.TransactionHash = deployment.TransactionHash;
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Deployment failed: {ex.Message}");
            return JsonSerializer.Serialize(result);
        }

        // ── Step 3: Register as consumer ─────────────────────────────
        if (!string.IsNullOrEmpty(vrfSubscriptionId))
        {
            var reg = new ConsumerRegistration { ServiceType = "vrf", SubscriptionId = vrfSubscriptionId };
            try
            {
                var vrfService = serviceProvider.GetRequiredService<IVrfService>();
                var txResult = await vrfService.AddConsumerAsync(vrfSubscriptionId, result.ContractAddress!, chainId);
                reg.Success = txResult.Success;
                reg.TransactionHash = txResult.TransactionHash;
            }
            catch (Exception ex)
            {
                reg.Error = ex.Message;
            }
            result.Registrations.Add(reg);
        }

        if (!string.IsNullOrEmpty(functionsSubscriptionId))
        {
            var reg = new ConsumerRegistration { ServiceType = "functions", SubscriptionId = functionsSubscriptionId };
            try
            {
                var functionsService = serviceProvider.GetRequiredService<IFunctionsService>();
                var subId = ulong.Parse(functionsSubscriptionId);
                var txResult = await functionsService.AddConsumerAsync(subId, result.ContractAddress!, chainId);
                reg.Success = txResult.Success;
                reg.TransactionHash = txResult.TransactionHash;
            }
            catch (Exception ex)
            {
                reg.Error = ex.Message;
            }
            result.Registrations.Add(reg);
        }

        // ── Step 4: Update manifest ──────────────────────────────────
        try
        {
            var manifest = await provisionService.LoadManifestAsync(projectPath);
            if (manifest is null)
            {
                manifest = new ProjectManifest
                {
                    ProjectName = Path.GetFileName(projectPath) ?? contractName,
                    ProjectPath = projectPath
                };
            }

            var chainKey = chainId.ToString();
            if (!manifest.Chains.ContainsKey(chainKey))
                manifest.Chains[chainKey] = new ChainManifest();

            var chain = manifest.Chains[chainKey];
            var existing = chain.Contracts.FirstOrDefault(c =>
                c.Name.Equals(contractName, StringComparison.OrdinalIgnoreCase));

            if (existing is not null)
            {
                existing.Address = result.ContractAddress!;
                existing.Bytecode = bytecode;
                existing.SourcePath = sourcePath;
            }
            else
            {
                var needs = new List<string>();
                if (!string.IsNullOrEmpty(vrfSubscriptionId)) needs.Add("vrf");
                if (!string.IsNullOrEmpty(functionsSubscriptionId)) needs.Add("functions");

                chain.Contracts.Add(new ContractManifest
                {
                    Name = contractName,
                    Address = result.ContractAddress!,
                    Needs = needs,
                    SourcePath = sourcePath,
                    Bytecode = bytecode
                });
            }

            await provisionService.SaveManifestAsync(projectPath, manifest);
            result.ManifestUpdated = true;
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Manifest update failed: {ex.Message}");
        }

        result.Success = result.Errors.Count == 0 && !string.IsNullOrEmpty(result.ContractAddress);
        return JsonSerializer.Serialize(result);
    }

    // ──────────────────────────────────────────────────────────────────
    //  Helpers
    // ──────────────────────────────────────────────────────────────────

    private static CompilerKind ParseCompilerKind(string? compiler)
    {
        if (string.IsNullOrWhiteSpace(compiler)) return CompilerKind.Auto;
        return Enum.TryParse<CompilerKind>(compiler, ignoreCase: true, out var kind)
            ? kind
            : CompilerKind.Auto;
    }

    private static object[] ParseArgs(string? argsJson)
    {
        if (string.IsNullOrWhiteSpace(argsJson))
            return Array.Empty<object>();

        var elements = JsonSerializer.Deserialize<JsonElement[]>(argsJson);
        if (elements is null)
            return Array.Empty<object>();

        return elements.Select<JsonElement, object>(e => e.ValueKind switch
        {
            JsonValueKind.String => e.GetString()!,
            JsonValueKind.Number when e.TryGetInt64(out var l) => l,
            JsonValueKind.Number => e.GetDecimal(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => e.GetRawText()
        }).ToArray();
    }
}
