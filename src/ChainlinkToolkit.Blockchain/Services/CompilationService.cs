using System.Diagnostics;
using System.Text.Json;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using Microsoft.Extensions.Logging;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Compiles Solidity contracts using solc, Foundry, or Hardhat; parses build
/// artifacts; and generates consumer contract templates for Chainlink VRF / Functions.
/// </summary>
public class CompilationService : ICompilationService
{
    private readonly EthereumClientManager _clientManager;
    private readonly ILogger<CompilationService> _logger;

    public CompilationService(EthereumClientManager clientManager, ILogger<CompilationService> logger)
    {
        _clientManager = clientManager;
        _logger = logger;
    }

    // ──────────────────────────────────────────────────────────────────────
    //  compile_contract
    // ──────────────────────────────────────────────────────────────────────

    public async Task<CompilationResult> CompileContractAsync(
        string sourcePath, string? contractName = null, CompilerKind compiler = CompilerKind.Auto)
    {
        var result = new CompilationResult();

        if (!File.Exists(sourcePath))
        {
            result.Errors.Add($"Source file not found: {sourcePath}");
            return result;
        }

        // Derive contract name from filename if not specified
        contractName ??= Path.GetFileNameWithoutExtension(sourcePath);
        result.ContractName = contractName;

        // Auto-detect compiler from project structure
        var projectDir = FindProjectRoot(sourcePath);
        var kind = compiler == CompilerKind.Auto ? DetectCompiler(projectDir) : compiler;
        result.CompilerUsed = kind;

        _logger.LogInformation("Compiling {Contract} from {Source} using {Compiler}",
            contractName, sourcePath, kind);

        try
        {
            switch (kind)
            {
                case CompilerKind.Foundry:
                    await CompileWithFoundryAsync(projectDir, sourcePath, contractName, result);
                    break;
                case CompilerKind.Hardhat:
                    await CompileWithHardhatAsync(projectDir, sourcePath, contractName, result);
                    break;
                default:
                    await CompileWithSolcAsync(sourcePath, contractName, result);
                    break;
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Compilation failed: {ex.Message}");
            _logger.LogError(ex, "Compilation failed for {Contract}", contractName);
        }

        result.Success = result.Errors.Count == 0 && !string.IsNullOrEmpty(result.Bytecode);
        return result;
    }

    // ──────────────────────────────────────────────────────────────────────
    //  parse_build_artifacts
    // ──────────────────────────────────────────────────────────────────────

    public Task<List<BuildArtifact>> ParseBuildArtifactsAsync(string projectPath)
    {
        var artifacts = new List<BuildArtifact>();

        // Foundry: out/<ContractName>.sol/<ContractName>.json
        var foundryOutDir = Path.Combine(projectPath, "out");
        if (Directory.Exists(foundryOutDir))
        {
            _logger.LogInformation("Parsing Foundry artifacts from {Dir}", foundryOutDir);
            ParseFoundryArtifacts(foundryOutDir, artifacts);
        }

        // Hardhat: artifacts/contracts/<Path>.sol/<ContractName>.json
        var hardhatArtifactsDir = Path.Combine(projectPath, "artifacts", "contracts");
        if (Directory.Exists(hardhatArtifactsDir))
        {
            _logger.LogInformation("Parsing Hardhat artifacts from {Dir}", hardhatArtifactsDir);
            ParseHardhatArtifacts(hardhatArtifactsDir, artifacts);
        }

        // Truffle: build/contracts/<ContractName>.json
        var truffleBuildDir = Path.Combine(projectPath, "build", "contracts");
        if (Directory.Exists(truffleBuildDir))
        {
            _logger.LogInformation("Parsing Truffle artifacts from {Dir}", truffleBuildDir);
            ParseTruffleArtifacts(truffleBuildDir, artifacts);
        }

        if (artifacts.Count == 0)
            _logger.LogWarning("No build artifacts found in {ProjectPath}", projectPath);

        return Task.FromResult(artifacts);
    }

    // ──────────────────────────────────────────────────────────────────────
    //  generate_consumer_contract
    // ──────────────────────────────────────────────────────────────────────

    public ConsumerTemplate GenerateConsumerContract(
        string contractName, string serviceType, int chainId, string? subscriptionId = null)
    {
        var network = _clientManager.GetNetworkConfig(chainId);
        var template = new ConsumerTemplate
        {
            ContractName = contractName,
            ServiceType = serviceType.ToLowerInvariant()
        };

        template.SourceCode = serviceType.ToLowerInvariant() switch
        {
            "vrf" => GenerateVrfConsumer(contractName, network, subscriptionId),
            "functions" => GenerateFunctionsConsumer(contractName, network, subscriptionId),
            _ => throw new ArgumentException($"Unknown service type: {serviceType}. Use 'vrf' or 'functions'.")
        };

        return template;
    }

    // ──────────────────────────────────────────────────────────────────────
    //  Compiler invocations
    // ──────────────────────────────────────────────────────────────────────

    private async Task CompileWithFoundryAsync(string projectDir, string sourcePath, string contractName, CompilationResult result)
    {
        var (exitCode, stdout, stderr) = await RunProcessAsync("forge", "build", projectDir);

        if (exitCode != 0)
        {
            result.Errors.Add($"forge build failed (exit {exitCode}): {stderr}");
            ParseCompilerWarnings(stderr, result);
            return;
        }

        ParseCompilerWarnings(stderr, result);

        // Read artifact from out/<FileName>.sol/<ContractName>.json
        var fileName = Path.GetFileName(sourcePath);
        var artifactPath = Path.Combine(projectDir, "out", fileName, $"{contractName}.json");

        if (!File.Exists(artifactPath))
        {
            // Try finding by contract name in any subdirectory
            artifactPath = Directory.GetFiles(Path.Combine(projectDir, "out"), $"{contractName}.json", SearchOption.AllDirectories)
                .FirstOrDefault() ?? string.Empty;
        }

        if (File.Exists(artifactPath))
        {
            ParseFoundryArtifactFile(artifactPath, result);
        }
        else
        {
            result.Errors.Add($"Foundry artifact not found for {contractName}. Check contract name matches the file.");
        }
    }

    private async Task CompileWithHardhatAsync(string projectDir, string sourcePath, string contractName, CompilationResult result)
    {
        var (exitCode, stdout, stderr) = await RunProcessAsync("npx", "hardhat compile", projectDir);

        if (exitCode != 0)
        {
            result.Errors.Add($"hardhat compile failed (exit {exitCode}): {stderr}");
            ParseCompilerWarnings(stderr, result);
            return;
        }

        ParseCompilerWarnings(stdout + stderr, result);

        // Read artifact from artifacts/contracts/<path>/<ContractName>.json
        var artifactFiles = Directory.GetFiles(
            Path.Combine(projectDir, "artifacts"), $"{contractName}.json", SearchOption.AllDirectories)
            .Where(f => !f.Contains("dbg.json"))
            .ToList();

        if (artifactFiles.Count > 0)
        {
            ParseHardhatArtifactFile(artifactFiles[0], result);
        }
        else
        {
            result.Errors.Add($"Hardhat artifact not found for {contractName}.");
        }
    }

    private async Task CompileWithSolcAsync(string sourcePath, string contractName, CompilationResult result)
    {
        // solc --combined-json abi,bin --optimize <source>
        var args = $"--combined-json abi,bin --optimize \"{sourcePath}\"";
        var workDir = Path.GetDirectoryName(sourcePath) ?? ".";
        var (exitCode, stdout, stderr) = await RunProcessAsync("solc", args, workDir);

        if (exitCode != 0)
        {
            result.Errors.Add($"solc failed (exit {exitCode}): {stderr}");
            ParseCompilerWarnings(stderr, result);
            return;
        }

        ParseCompilerWarnings(stderr, result);

        try
        {
            using var doc = JsonDocument.Parse(stdout);
            var root = doc.RootElement;

            if (root.TryGetProperty("version", out var versionElem))
                result.CompilerVersion = versionElem.GetString();

            if (root.TryGetProperty("contracts", out var contracts))
            {
                // Keys are "source:ContractName"
                foreach (var contract in contracts.EnumerateObject())
                {
                    var name = contract.Name.Contains(':')
                        ? contract.Name.Split(':').Last()
                        : contract.Name;

                    if (name.Equals(contractName, StringComparison.OrdinalIgnoreCase))
                    {
                        if (contract.Value.TryGetProperty("abi", out var abiElem))
                            result.Abi = abiElem.GetRawText();
                        if (contract.Value.TryGetProperty("bin", out var binElem))
                        {
                            var bytecode = binElem.GetString() ?? string.Empty;
                            result.Bytecode = bytecode.StartsWith("0x") ? bytecode : "0x" + bytecode;
                        }
                        break;
                    }
                }

                if (string.IsNullOrEmpty(result.Bytecode))
                    result.Errors.Add($"Contract '{contractName}' not found in solc output. Available: {string.Join(", ", contracts.EnumerateObject().Select(c => c.Name))}");
            }
        }
        catch (JsonException ex)
        {
            result.Errors.Add($"Failed to parse solc JSON output: {ex.Message}");
        }
    }

    // ──────────────────────────────────────────────────────────────────────
    //  Artifact parsers
    // ──────────────────────────────────────────────────────────────────────

    private void ParseFoundryArtifacts(string outDir, List<BuildArtifact> artifacts)
    {
        foreach (var file in Directory.GetFiles(outDir, "*.json", SearchOption.AllDirectories))
        {
            try
            {
                var json = File.ReadAllText(file);
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                // Foundry artifacts have "abi" and "bytecode" (with "object" inside)
                if (!root.TryGetProperty("abi", out var abi)) continue;
                if (!root.TryGetProperty("bytecode", out var bytecodeObj)) continue;

                string? bytecode = null;
                if (bytecodeObj.TryGetProperty("object", out var bcObj))
                    bytecode = bcObj.GetString();

                if (string.IsNullOrEmpty(bytecode) || bytecode == "0x") continue;

                var contractName = Path.GetFileNameWithoutExtension(file);

                artifacts.Add(new BuildArtifact
                {
                    ContractName = contractName,
                    Abi = abi.GetRawText(),
                    Bytecode = bytecode.StartsWith("0x") ? bytecode : "0x" + bytecode,
                    ArtifactPath = file,
                    SourcePath = ExtractSourcePath(root),
                    CompilerVersion = ExtractCompilerVersion(root)
                });
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Skipping non-artifact file {File}", file);
            }
        }
    }

    private void ParseHardhatArtifacts(string artifactsDir, List<BuildArtifact> artifacts)
    {
        foreach (var file in Directory.GetFiles(artifactsDir, "*.json", SearchOption.AllDirectories))
        {
            if (file.EndsWith(".dbg.json")) continue;

            try
            {
                var json = File.ReadAllText(file);
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                if (!root.TryGetProperty("abi", out var abi)) continue;
                if (!root.TryGetProperty("bytecode", out var bytecodeElem)) continue;

                var bytecode = bytecodeElem.GetString();
                if (string.IsNullOrEmpty(bytecode) || bytecode == "0x") continue;

                var contractName = root.TryGetProperty("contractName", out var cn)
                    ? cn.GetString() ?? Path.GetFileNameWithoutExtension(file)
                    : Path.GetFileNameWithoutExtension(file);

                artifacts.Add(new BuildArtifact
                {
                    ContractName = contractName,
                    Abi = abi.GetRawText(),
                    Bytecode = bytecode.StartsWith("0x") ? bytecode : "0x" + bytecode,
                    ArtifactPath = file,
                    SourcePath = root.TryGetProperty("sourceName", out var sn) ? sn.GetString() : null
                });
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Skipping non-artifact file {File}", file);
            }
        }
    }

    private void ParseTruffleArtifacts(string buildDir, List<BuildArtifact> artifacts)
    {
        foreach (var file in Directory.GetFiles(buildDir, "*.json"))
        {
            try
            {
                var json = File.ReadAllText(file);
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                if (!root.TryGetProperty("abi", out var abi)) continue;
                if (!root.TryGetProperty("bytecode", out var bytecodeElem)) continue;

                var bytecode = bytecodeElem.GetString();
                if (string.IsNullOrEmpty(bytecode) || bytecode == "0x") continue;

                var contractName = root.TryGetProperty("contractName", out var cn)
                    ? cn.GetString() ?? Path.GetFileNameWithoutExtension(file)
                    : Path.GetFileNameWithoutExtension(file);

                artifacts.Add(new BuildArtifact
                {
                    ContractName = contractName,
                    Abi = abi.GetRawText(),
                    Bytecode = bytecode.StartsWith("0x") ? bytecode : "0x" + bytecode,
                    ArtifactPath = file,
                    SourcePath = root.TryGetProperty("source", out var src) ? src.GetString() : null,
                    CompilerVersion = root.TryGetProperty("compiler", out var comp)
                        && comp.TryGetProperty("version", out var cv) ? cv.GetString() : null
                });
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Skipping non-artifact file {File}", file);
            }
        }
    }

    private void ParseFoundryArtifactFile(string artifactPath, CompilationResult result)
    {
        var json = File.ReadAllText(artifactPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (root.TryGetProperty("abi", out var abi))
            result.Abi = abi.GetRawText();

        if (root.TryGetProperty("bytecode", out var bytecodeObj)
            && bytecodeObj.TryGetProperty("object", out var bcObj))
        {
            var bytecode = bcObj.GetString() ?? string.Empty;
            result.Bytecode = bytecode.StartsWith("0x") ? bytecode : "0x" + bytecode;
        }

        result.CompilerVersion = ExtractCompilerVersion(root);
    }

    private void ParseHardhatArtifactFile(string artifactPath, CompilationResult result)
    {
        var json = File.ReadAllText(artifactPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (root.TryGetProperty("abi", out var abi))
            result.Abi = abi.GetRawText();

        if (root.TryGetProperty("bytecode", out var bytecodeElem))
        {
            var bytecode = bytecodeElem.GetString() ?? string.Empty;
            result.Bytecode = bytecode.StartsWith("0x") ? bytecode : "0x" + bytecode;
        }
    }

    // ──────────────────────────────────────────────────────────────────────
    //  Consumer template generators
    // ──────────────────────────────────────────────────────────────────────

    private static string GenerateVrfConsumer(string contractName, NetworkConfig? network, string? subscriptionId)
    {
        var coordinatorAddr = network?.VrfCoordinatorAddress ?? "/* SET VRF COORDINATOR ADDRESS */";
        var linkAddr = network?.LinkTokenAddress ?? "/* SET LINK TOKEN ADDRESS */";
        var subIdValue = subscriptionId ?? "/* SET SUBSCRIPTION ID */";

        return $@"// SPDX-License-Identifier: MIT
pragma solidity ^0.8.20;

import ""@chainlink/contracts/src/v0.8/vrf/dev/VRFConsumerBaseV2Plus.sol"";
import ""@chainlink/contracts/src/v0.8/vrf/dev/libraries/VRFV2PlusClient.sol"";

/**
 * @title {contractName}
 * @notice VRF v2.5 consumer contract generated by ChainlinkToolkit.
 */
contract {contractName} is VRFConsumerBaseV2Plus {{

    // ─── VRF Configuration ──────────────────────────────────────────
    uint256 public s_subscriptionId = {subIdValue};
    bytes32 public s_keyHash;      // Set via setKeyHash()
    uint32  public s_callbackGasLimit = 100_000;
    uint16  public s_requestConfirmations = 3;
    uint32  public s_numWords = 1;

    // ─── State ──────────────────────────────────────────────────────
    mapping(uint256 => uint256[]) public s_requestIdToRandomWords;
    uint256 public s_lastRequestId;

    event RandomnessRequested(uint256 indexed requestId);
    event RandomnessFulfilled(uint256 indexed requestId, uint256[] randomWords);

    constructor(uint256 subscriptionId)
        VRFConsumerBaseV2Plus({coordinatorAddr})
    {{
        s_subscriptionId = subscriptionId;
    }}

    /// @notice Request random words from VRF v2.5.
    function requestRandomWords() external onlyOwner returns (uint256 requestId) {{
        requestId = s_vrfCoordinator.requestRandomWords(
            VRFV2PlusClient.RandomWordsRequest({{
                keyHash: s_keyHash,
                subId: s_subscriptionId,
                requestConfirmations: s_requestConfirmations,
                callbackGasLimit: s_callbackGasLimit,
                numWords: s_numWords,
                extraArgs: VRFV2PlusClient._argsToBytes(
                    VRFV2PlusClient.ExtraArgsV1({{ nativePayment: false }})
                )
            }})
        );
        s_lastRequestId = requestId;
        emit RandomnessRequested(requestId);
    }}

    /// @notice Callback invoked by VRF Coordinator with the random values.
    function fulfillRandomWords(uint256 requestId, uint256[] calldata randomWords)
        internal override
    {{
        s_requestIdToRandomWords[requestId] = randomWords;
        emit RandomnessFulfilled(requestId, randomWords);
    }}

    // ─── Admin ──────────────────────────────────────────────────────
    function setKeyHash(bytes32 keyHash) external onlyOwner {{
        s_keyHash = keyHash;
    }}

    function setCallbackGasLimit(uint32 gasLimit) external onlyOwner {{
        s_callbackGasLimit = gasLimit;
    }}

    function setSubscriptionId(uint256 subscriptionId) external onlyOwner {{
        s_subscriptionId = subscriptionId;
    }}
}}
";
    }

    private static string GenerateFunctionsConsumer(string contractName, NetworkConfig? network, string? subscriptionId)
    {
        var routerAddr = network?.FunctionsRouterAddress ?? "/* SET FUNCTIONS ROUTER ADDRESS */";
        var donId = network?.FunctionsDonId ?? "/* SET DON ID */";
        var subIdValue = subscriptionId ?? "/* SET SUBSCRIPTION ID */";

        return $@"// SPDX-License-Identifier: MIT
pragma solidity ^0.8.20;

import ""@chainlink/contracts/src/v0.8/functions/v1_0_0/FunctionsClient.sol"";
import ""@chainlink/contracts/src/v0.8/functions/v1_0_0/libraries/FunctionsRequest.sol"";
import ""@chainlink/contracts/src/v0.8/shared/access/ConfirmedOwner.sol"";

/**
 * @title {contractName}
 * @notice Chainlink Functions consumer contract generated by ChainlinkToolkit.
 */
contract {contractName} is FunctionsClient, ConfirmedOwner {{
    using FunctionsRequest for FunctionsRequest.Request;

    // ─── Functions Configuration ────────────────────────────────────
    uint64  public s_subscriptionId = {subIdValue};
    bytes32 public s_donId = bytes32(""{donId}"");
    uint32  public s_callbackGasLimit = 300_000;

    // ─── State ──────────────────────────────────────────────────────
    bytes   public s_lastResponse;
    bytes   public s_lastError;
    bytes32 public s_lastRequestId;

    event RequestSent(bytes32 indexed requestId);
    event RequestFulfilled(bytes32 indexed requestId, bytes response, bytes err);

    constructor(uint64 subscriptionId)
        FunctionsClient({routerAddr})
        ConfirmedOwner(msg.sender)
    {{
        s_subscriptionId = subscriptionId;
    }}

    /// @notice Send a Chainlink Functions request with inline JavaScript source.
    /// @param source The JavaScript source code to execute.
    /// @param args   String arguments accessible in the JS source via `args[i]`.
    function sendRequest(string calldata source, string[] calldata args)
        external
        onlyOwner
        returns (bytes32 requestId)
    {{
        FunctionsRequest.Request memory req;
        req.initializeRequestForInlineJavaScript(source);
        if (args.length > 0) {{
            req.setArgs(args);
        }}

        requestId = _sendRequest(req.encodeCBOR(), s_subscriptionId, s_callbackGasLimit, s_donId);
        s_lastRequestId = requestId;
        emit RequestSent(requestId);
    }}

    /// @notice Callback invoked by the Functions router with the response.
    function fulfillRequest(bytes32 requestId, bytes memory response, bytes memory err)
        internal override
    {{
        s_lastResponse = response;
        s_lastError = err;
        emit RequestFulfilled(requestId, response, err);
    }}

    // ─── Admin ──────────────────────────────────────────────────────
    function setSubscriptionId(uint64 subscriptionId) external onlyOwner {{
        s_subscriptionId = subscriptionId;
    }}

    function setDonId(bytes32 donId) external onlyOwner {{
        s_donId = donId;
    }}

    function setCallbackGasLimit(uint32 gasLimit) external onlyOwner {{
        s_callbackGasLimit = gasLimit;
    }}
}}
";
    }

    // ──────────────────────────────────────────────────────────────────────
    //  Helpers
    // ──────────────────────────────────────────────────────────────────────

    private static CompilerKind DetectCompiler(string projectDir)
    {
        if (File.Exists(Path.Combine(projectDir, "foundry.toml")))
            return CompilerKind.Foundry;
        if (File.Exists(Path.Combine(projectDir, "hardhat.config.js"))
            || File.Exists(Path.Combine(projectDir, "hardhat.config.ts")))
            return CompilerKind.Hardhat;
        return CompilerKind.Solc;
    }

    private static string FindProjectRoot(string sourcePath)
    {
        var dir = Path.GetDirectoryName(sourcePath);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir, "foundry.toml"))
                || File.Exists(Path.Combine(dir, "hardhat.config.js"))
                || File.Exists(Path.Combine(dir, "hardhat.config.ts"))
                || File.Exists(Path.Combine(dir, "truffle-config.js"))
                || File.Exists(Path.Combine(dir, "package.json")))
            {
                return dir;
            }
            dir = Path.GetDirectoryName(dir);
        }
        return Path.GetDirectoryName(sourcePath) ?? ".";
    }

    private static async Task<(int ExitCode, string Stdout, string Stderr)> RunProcessAsync(
        string command, string arguments, string workingDirectory)
    {
        var isWindows = OperatingSystem.IsWindows();
        var psi = new ProcessStartInfo
        {
            FileName = isWindows ? "cmd.exe" : command,
            Arguments = isWindows ? $"/c {command} {arguments}" : arguments,
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException($"Failed to start process: {command}");

        var stdout = await process.StandardOutput.ReadToEndAsync();
        var stderr = await process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync();
        return (process.ExitCode, stdout, stderr);
    }

    private static void ParseCompilerWarnings(string output, CompilationResult result)
    {
        if (string.IsNullOrEmpty(output)) return;

        foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var trimmed = line.Trim();
            if (trimmed.Contains("Warning:", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("Warning", StringComparison.OrdinalIgnoreCase))
            {
                result.Warnings.Add(trimmed);
            }
        }
    }

    private static string? ExtractSourcePath(JsonElement root)
    {
        if (root.TryGetProperty("metadata", out var metadata)
            && metadata.TryGetProperty("sources", out var sources))
        {
            foreach (var source in sources.EnumerateObject())
                return source.Name;
        }
        return null;
    }

    private static string? ExtractCompilerVersion(JsonElement root)
    {
        if (root.TryGetProperty("metadata", out var metadata)
            && metadata.TryGetProperty("compiler", out var compiler)
            && compiler.TryGetProperty("version", out var version))
        {
            return version.GetString();
        }
        return null;
    }
}
