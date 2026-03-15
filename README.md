# ChainlinkToolkit

A .NET 8.0 desktop application and MCP server for managing Chainlink oracle services across multiple EVM blockchains. Automates the full lifecycle of VRF and Functions subscription management, consumer contract compilation/deployment/registration, and cross-chain monitoring.

## What It Does

- **Automate Chainlink Setup** - Create subscriptions, compile and deploy consumer contracts, register consumers, and fund subscriptions in a single pipeline (`deploy_and_register`)
- **Multi-Chain Management** - Monitor and manage VRF, Functions, Automation, CCIP, and Price Feed services across 14 pre-configured networks
- **AI-Powered via MCP** - 138 tools exposed via Model Context Protocol for use with Claude Code or any MCP-compatible client
- **WinForms Dashboard** - Cross-chain overview, sortable grids, filter panels, and interactive project setup wizard

## Architecture

```
ChainlinkToolkit.sln (7 projects)
src/
  ChainlinkToolkit.Core/          # 21 service interfaces, models, configuration
  ChainlinkToolkit.Data/          # SQL repositories, schema initializer, network seeder
  ChainlinkToolkit.Blockchain/    # Nethereum services, ABI definitions, rate limiter
  ChainlinkToolkit.Mcp/           # 138 MCP tools across 27 tool classes
  ChainlinkToolkit.App/           # WinForms entry point + embedded MCP server
  ChainlinkToolkit.McpHost/       # Standalone MCP server (console app)
tests/
  ChainlinkToolkit.Tests.Unit/    # 101 unit tests (xUnit)
doc/
  design.md                       # Architecture & design decisions
  technical-specification.md      # Detailed technical spec
  user-guide.md                   # End-user documentation
```

## Prerequisites

- Windows 10 or later
- .NET 8.0 SDK
- SQL Server (LocalDB works for development)
- RPC endpoints (public defaults included; replace with Infura/Alchemy for production)

## Quick Start

```bash
# Set wallet encryption key (required for wallet operations)
# On Windows:
set CHAINLINK_TOOLKIT_WALLET_KEY=your-secret-key-here
# On PowerShell:
$env:CHAINLINK_TOOLKIT_WALLET_KEY="your-secret-key-here"

# Clone and build
dotnet build

# Run the WinForms app
dotnet run --project src/ChainlinkToolkit.App

# Or run the standalone MCP server
dotnet run --project src/ChainlinkToolkit.McpHost
```

On first launch the app creates the database, seeds 14 default networks (7 testnets + 7 mainnets), and loads Functions templates.

## MCP Server Setup

Add to your Claude Code MCP configuration:

```json
{
  "mcpServers": {
    "chainlink-toolkit": {
      "command": "dotnet",
      "args": ["run", "--project", "C:\\code_crypto\\Chainlink\\ChainlinkToolkit\\src\\ChainlinkToolkit.McpHost"]
    }
  }
}
```

Or use the App's built-in MCP mode:

```json
{
  "mcpServers": {
    "chainlink-toolkit": {
      "command": "dotnet",
      "args": ["run", "--project", "C:\\code_crypto\\Chainlink\\ChainlinkToolkit\\src\\ChainlinkToolkit.App", "--", "--mcp-only"]
    }
  }
}
```

## Supported Networks (14)

| Network | Chain ID | Type | Chainlink Services |
|---------|----------|------|-------------------|
| Ethereum | 1 | Mainnet | VRF, Functions, Automation, CCIP, Price Feeds |
| Ethereum Sepolia | 11155111 | Testnet | VRF, Functions, Automation, CCIP, Price Feeds |
| Polygon | 137 | Mainnet | VRF, Functions, CCIP, Price Feeds |
| Polygon Amoy | 80002 | Testnet | VRF, Functions, CCIP, Price Feeds |
| Avalanche | 43114 | Mainnet | VRF, Functions, CCIP, Price Feeds |
| Avalanche Fuji | 43113 | Testnet | VRF, Functions, CCIP, Price Feeds |
| Arbitrum One | 42161 | Mainnet | VRF, Functions, CCIP, Price Feeds |
| Arbitrum Sepolia | 421614 | Testnet | VRF, Functions, CCIP, Price Feeds |
| Base | 8453 | Mainnet | VRF, Functions, CCIP, Price Feeds |
| Base Sepolia | 84532 | Testnet | VRF, Functions, CCIP, Price Feeds |
| Optimism | 10 | Mainnet | VRF, Functions, CCIP, Price Feeds |
| Optimism Sepolia | 11155420 | Testnet | VRF, Functions, CCIP, Price Feeds |
| BSC | 56 | Mainnet | VRF, Automation, CCIP, Price Feeds |
| BSC Testnet | 97 | Testnet | VRF, Price Feeds |

## MCP Tools (138 total)

### Core Chainlink Services

| Tool Class | Tools | Description |
|------------|-------|-------------|
| VrfTools | 10 | VRF subscription CRUD, consumer management, randomness requests, owner discovery |
| FunctionsTools | 11 | Functions subscription CRUD, request execution, response retrieval, allowlist check |
| AutomationTools | 7 | Upkeep registration, funding, pause/unpause, cancellation |
| CcipTools | 6 | Cross-chain messaging, token transfers, lane discovery, fee estimation |
| PriceFeedTools | 5 | Price feed reads, listing, history, round data |
| DataStreamsTools | 3 | Data Streams report retrieval and verification |

### Contract & Compilation Pipeline

| Tool Class | Tools | Description |
|------------|-------|-------------|
| ContractTools | 8 | Deploy, call, transact, ABI fetch, verification, gas estimation |
| CompilationTools | 4 | `compile_contract`, `parse_build_artifacts`, `generate_consumer_contract`, `deploy_and_register` |

### Project Management & Provisioning

| Tool Class | Tools | Description |
|------------|-------|-------------|
| ProvisionTools | 7 | Manifest generation, loading, provisioning, health checks, top-up |
| ProjectTools | 4 | Scan directories for Chainlink projects, detail views |
| ProjectLinkTools | 10 | Link/unlink projects to VRF and Functions subscriptions |

### Monitoring & Analytics

| Tool Class | Tools | Description |
|------------|-------|-------------|
| DashboardTools | 1 | Cross-chain dashboard with totals and health indicators |
| RequestHistoryTools | 5 | VRF and Functions request history and status tracking |
| UpkeepAnalyticsTools | 4 | Upkeep execution analytics, success rates, gas trends |
| CcipLifecycleTools | 3 | CCIP message lifecycle tracking across source and destination |
| RpcHealthTools | 2 | RPC endpoint health, latency, circuit breaker status |
| TransactionSimulationTools | 2 | Dry-run contract calls via `eth_call` with gas cost estimation |

### Wallet & Network

| Tool Class | Tools | Description |
|------------|-------|-------------|
| WalletTools | 8 | Create, import, list, balance queries, send transactions |
| NetworkTools | 5 | Network status, gas prices, chain listing, add/update networks |
| ConfigTools | 4 | App configuration, readiness checks |

### Data Management

| Tool Class | Tools | Description |
|------------|-------|-------------|
| BulkOperationTools | 6 | Bulk add/remove consumers, bulk funding across chains |
| ExportImportTools | 7 | Export/import subscriptions, wallets, networks, contracts |
| DatabaseTools | 3 | Database backup, restore, info |
| SavedContractTools | 3 | Save and manage reusable contract ABIs |
| FunctionsTemplateTools | 4 | JavaScript source template library for Functions |

### External Integrations

| Tool Class | Tools | Description |
|------------|-------|-------------|
| SubgraphTools | 3 | Query subgraphs, list endpoints, health checks |
| DexSwapTools | 3 | Uniswap V3 swap quotes, native-to-LINK swaps, LINK price |

## Compile-Deploy-Register Pipeline

The core workflow the toolkit automates:

```
1. generate_consumer_contract  -- Generate VRF/Functions consumer .sol from template
2. compile_contract            -- Compile via Foundry/Hardhat/solc (auto-detected)
3. deploy_and_register         -- Deploy on-chain + register as consumer + update manifest
```

Or use `deploy_and_register` as a single orchestration call that handles all steps:

```
deploy_and_register(
  contractName: "MyVRFConsumer",
  chainId: 11155111,
  projectPath: "C:\\code_crypto\\MyProject",
  sourcePath: "contracts/MyVRFConsumer.sol",
  vrfSubscriptionId: "12345"
)
```

This will: compile the contract -> deploy it -> register it as a VRF consumer on subscription 12345 -> update `chainlink.json` manifest with the deployed address.

## Project Manifest (chainlink.json)

Each project can have a `chainlink.json` manifest declaring its Chainlink service needs:

```json
{
  "projectName": "MyDApp",
  "projectPath": "C:\\code_crypto\\MyDApp",
  "chains": {
    "11155111": {
      "contracts": [
        {
          "name": "MyVRFConsumer",
          "address": "0x...",
          "needs": ["vrf"],
          "sourcePath": "contracts/MyVRFConsumer.sol",
          "bytecode": "0x..."
        }
      ]
    }
  },
  "funding": {
    "minLinkPerVrfSubscription": 5.0,
    "minLinkPerFunctionsSubscription": 5.0
  }
}
```

Use `provision_project` to idempotently create subscriptions, register consumers, and fund below-minimum subscriptions based on the manifest.

## Service Interfaces (21)

| Interface | Purpose |
|-----------|---------|
| INetworkService | Network/chain configuration management |
| IWalletService | Wallet creation, import, balance queries |
| IPriceFeedService | Chainlink Price Feed reads |
| IVrfService | VRF subscription management, randomness requests |
| IAutomationService | Automation upkeep registration and management |
| ICcipService | Cross-chain messaging and tracking |
| IFunctionsService | Functions request execution and subscription management |
| IContractService | Generic contract deploy/read/write via ABI |
| IProjectScannerService | Solidity project directory scanning |
| IDataStreamsService | Data Streams verification |
| IGasEstimationService | Gas cost estimation with USD conversion |
| IBlockExplorerService | ABI fetch, contract verification (Etherscan-compatible) |
| IEventSyncService | Incremental blockchain event scanning |
| IProvisionService | Automated project provisioning (subscriptions, consumers, funding) |
| ICompilationService | Solidity compilation, artifact parsing, consumer template generation |
| ITransactionSimulationService | Transaction simulation via eth_call |
| ISubgraphService | Subgraph/indexer queries |
| IDexSwapService | DEX swap operations (Uniswap V3) |
| IUpkeepAnalyticsService | Upkeep execution analytics |
| ICcipLifecycleService | CCIP message lifecycle tracking |
| IRpcHealthService | RPC endpoint health monitoring |

## Infrastructure

- **RPC Rate Limiter** - Per-endpoint semaphore + sliding-window token bucket (configurable max requests/sec and concurrent calls)
- **RPC Retry Policy** - Exponential backoff with jitter + per-endpoint circuit breaker (configurable threshold and cooldown)
- **Database** - SQL Server (LocalDB or full) with 18 tables, managed by DatabaseInitializer with idempotent migrations
- **Wallet Security** - Private keys encrypted before storage via SecureWalletManager

## Configuration

Edit `appsettings.json` or use the Settings tab / `set_config_value` MCP tool:

```json
{
  "ToolkitSettings": {
    "SqlConnectionString": "Server=(localdb)\\MSSQLLocalDB;Database=ChainlinkToolkit;...",
    "DefaultNetwork": "Ethereum Sepolia",
    "ProjectScanRoot": "C:\\code_crypto\\",
    "MaxConcurrentRpcCalls": 10,
    "TransactionTimeoutSeconds": 120,
    "RateLimit": {
      "MaxRequestsPerSecond": 25,
      "MaxConcurrentPerEndpoint": 10,
      "MaxRetries": 3,
      "RetryBaseDelayMs": 1000,
      "CircuitBreakerThreshold": 5,
      "CircuitBreakerDurationMs": 30000
    }
  }
}
```

## Testing

```bash
dotnet test
```

101 unit tests covering RPC retry policy, network configuration, project manifests, SQL connection factory, and Ethereum client manager.

## Documentation

Detailed documentation is in the `doc/` directory:

- **[Design Document](doc/design.md)** - Architecture, layered design, feature design decisions
- **[Technical Specification](doc/technical-specification.md)** - Interfaces, models, database schema, service implementations
- **[User Guide](doc/user-guide.md)** - Getting started, tab-by-tab walkthrough, provisioning, MCP setup, troubleshooting
