# ChainlinkToolkit — Design Document

## 1. Overview

ChainlinkToolkit is a .NET 8.0 WinForms desktop application for managing and interacting with Chainlink oracle services across multiple EVM-compatible blockchains. It provides a unified interface for Price Feeds, VRF, Automation, CCIP, Functions, Data Streams, and general smart contract interaction, backed by a SQL Server database for persistent state. It also ships with a dedicated standalone MCP (Model Context Protocol) server (`ChainlinkToolkit.McpHost`) for AI-agent integration via Claude Code or any MCP-compatible client.

The toolkit's primary purpose is to maintain all Chainlink VRF and Functions subscriptions/consumers across all chains for crypto applications, and to automate the process of provisioning new projects — creating subscriptions, registering consumers, and ensuring adequate funding across both testnet and mainnet chains.

## 2. Architecture

### 2.1 Layered Design

```
┌─────────────────────────────────────────────────────────┐
│  ChainlinkToolkit.App (WinForms UI)                     │
│  - MainForm (tabbed interface, sortable grids)          │
│  - McpServerHost (headless --mcp-only mode)             │
├─────────────────────────────────────────────────────────┤
│  ChainlinkToolkit.McpHost (Standalone MCP Server)       │
│  - Dedicated console app for AI-agent integration       │
│  - stdio JSON-RPC transport                             │
│  - 138 MCP tools across 27 tool classes                 │
├─────────────────────────────────────────────────────────┤
│  ChainlinkToolkit.Mcp (AI tool exposure)                │
│  - MCP tool definitions for remote invocation           │
│  - ProvisionTools for automated project setup           │
├─────────────────────────────────────────────────────────┤
│  ChainlinkToolkit.Blockchain (On-chain operations)      │
│  - EthereumClientManager (Nethereum web3 per chain)     │
│  - RpcRateLimiter (per-endpoint throttling)             │
│  - Services: VRF, Functions, Automation, CCIP, Prices,  │
│    Provision, EventSync, GasEstimation, BlockExplorer,  │
│    Compilation, TxSimulation, Subgraph, DexSwap,        │
│    UpkeepAnalytics, CcipLifecycle, RpcHealth            │
│  - ABI definitions for all Chainlink contracts (9 ABIs) │
│  - EventDefinitions for VRF + Functions event scanning  │
│  - Wallet management (SecureWalletManager)              │
├─────────────────────────────────────────────────────────┤
│  ChainlinkToolkit.Core (Shared models + interfaces)     │
│  - 21 service interfaces (IVrfService, IProvision...)   │
│  - AbiParser (JSON ABI → typed model)                   │
│  - ToolkitReadiness (startup completion tracker)        │
│  - Configuration (ToolkitSettings, RateLimitSettings)   │
│  - Models (ProjectManifest, GasEstimation, etc.)        │
├─────────────────────────────────────────────────────────┤
│  ChainlinkToolkit.Data (Persistence + Seeding)          │
│  - SqlConnectionFactory (connection + write lock)       │
│  - DatabaseInitializer (schema bootstrap)               │
│  - NetworkSeeder (default networks + settings hydration)│
│  - Repositories (one per table)                         │
├─────────────────────────────────────────────────────────┤
│  ChainlinkToolkit.Tests.Unit (Test suite)               │
│  - 5 test classes, 101 tests covering core + infra      │
└─────────────────────────────────────────────────────────┘
```

### 2.2 Dependency Flow

Dependencies flow strictly downward:
- **App** → Blockchain, Core, Data, Mcp
- **McpHost** → Blockchain, Core, Data, Mcp
- **Mcp** → Blockchain, Core, Data
- **Blockchain** → Core, Data
- **Data** → Core
- **Core** → (none, leaf project)
- **Tests** → Core, Blockchain

### 2.3 Service Registration

All services are registered as singletons in `Program.cs`. Blockchain service implementations are resolved dynamically via reflection from the `ChainlinkToolkit.Blockchain` assembly, mapping `Core.Interfaces.I*Service` → `Blockchain.Services.*Service`. This allows the Core layer to remain free of Blockchain references.

Currently registered service mappings (21 services):
- INetworkService, IWalletService, IPriceFeedService, IVrfService, IAutomationService, ICcipService, IFunctionsService, IContractService, IProjectScannerService, IDataStreamsService, IGasEstimationService, IBlockExplorerService, IEventSyncService, IProvisionService, ITransactionSimulationService, ISubgraphService, IDexSwapService, IUpkeepAnalyticsService, ICcipLifecycleService, IRpcHealthService, ICompilationService

Additional infrastructure registered directly:
- `RpcRateLimiter` — per-endpoint semaphore + sliding-window token bucket
- `EthereumClientManager` — multi-chain Nethereum client pool with rate-limited RPC execution
- `HttpClient` — shared HTTP client for block explorer APIs

### 2.4 Network Configuration Hydration

Network configurations are stored in the `Networks` database table and seeded on first run by `NetworkSeeder.SeedDefaultNetworksAsync()`. At startup, both the GUI app and McpHost call `NetworkSeeder.HydrateSettingsFromDatabaseAsync()` to load all enabled networks from the database into the in-memory `ToolkitSettings.Networks` dictionary. This is critical because `EthereumClientManager` and all blockchain services resolve network RPC URLs and contract addresses from this dictionary.

## 3. Feature Design

### 3.1 Cross-Chain Dashboard

**Goal:** Provide a single-pane-of-glass view of all Chainlink service usage across every configured network.

**Data Aggregation:**
- Queries all enabled networks in parallel using `Task.WhenAll` and aggregates VRF subscriptions, Functions subscriptions, and Automation upkeeps
- Computes total LINK locked, active subscription count, connected chain count, and 24h transaction volume
- Builds a per-chain breakdown grid showing VRF/Functions/Automation counts and LINK totals
- Wallet balance queries are fired concurrently across all networks and wallets, throttled by the RPC rate limiter

**Health Monitoring:**
- Subscription health list flags `[LOW]` when LINK balance < 1, `[PAUSED]` for paused upkeeps, `[OK]` otherwise
- Recent activity list shows last 20 transactions across all chains with truncated hashes and timestamps

**UI Layout:**
```
┌──────────────────────────────────────────────────────────┐
│  [Total LINK] [Active Subs] [Chains] [24h Txns]         │  ← Summary cards
├──────────────────────────────────────────────────────────┤
│  Cross-Chain Overview Grid                               │  ← Per-network breakdown
│  Network | ChainId | VRF | Func | Upkeeps | LINK | Stat │
├──────────────────┬───────────────────────────────────────┤
│  Subscription     │  Recent Activity                     │  ← Split bottom panel
│  Health           │  [HH:mm] OK transfer on Sepolia ...  │
│  [OK] VRF #12...  │                                      │
└──────────────────┴───────────────────────────────────────┘
```

### 3.2 Contract Interaction UI

**Goal:** Allow users to call any smart contract function (read or write) with a dynamically generated UI based on the ABI.

**Design Decisions:**

1. **ABI Sources** — Three ways to provide an ABI:
   - Select a built-in preset (ERC-20, LINK, Price Feed, VRF Coordinator, Functions Router, CCIP Router, Automation Registry, Data Streams Verifier)
   - Paste raw ABI JSON from clipboard
   - Load from a previously saved contract

2. **ABI Parser** (`Core/AbiParser.cs`) — Parses JSON ABI arrays into typed `ParsedAbi` with `AbiFunction` and `AbiEvent` records. Functions include `Name`, `StateMutability` (view/pure/nonpayable/payable), typed `Inputs`/`Outputs`, and a computed `IsReadOnly` flag.

3. **Dynamic Parameter Generation** — When a function is selected, `BuildParamInputs()` creates a Label+TextBox pair per parameter inside a scrollable `FlowLayoutPanel`. Each TextBox stores its `AbiParam` in the `Tag` property for type conversion during execution.

4. **Type Conversion** — `CollectParamValues()` converts text inputs to the correct .NET types: `BigInteger` for uint/int variants, `bool` for bool, strings for address/bytes.

5. **Execution Path:**
   - **Read (view/pure)** → `IContractService.CallContractAsync()` → JSON-formatted result display
   - **Write (nonpayable/payable)** → `IContractService.SendContractTransactionAsync()` → Transaction hash + receipt display, auto-logged to `Transactions` table

6. **Contract Persistence** — Users can save contracts (`SavedContracts` table) per chain for quick access. The saved contract dropdown filters by the currently selected chain.

### 3.3 Functions Source Templates

**Goal:** Provide reusable Chainlink Functions JavaScript source templates with a built-in code editor and execution workflow.

**Design Decisions:**

1. **Template Storage** — `FunctionsTemplates` table stores `Name`, `Description`, `SourceCode`, `DefaultArgs` (JSON array), and `Language`.

2. **Default Templates** — Seeded on first run via `SeedDefaultTemplatesAsync()`:
   - **HTTP GET Request** — Generic URL fetch
   - **Multi-Source Price** — Aggregates prices from CoinGecko + CoinCap
   - **POST Request with Auth** — Authenticated POST with JSON body
   - **Weather Oracle** — Temperature/humidity from wttr.in

3. **Template CRUD** — Full create, edit, duplicate, delete operations. Duplicate creates a copy with "(Copy)" suffix for experimentation.

4. **Execution Flow:**
   - Select template → source populates editor
   - Choose chain and Functions subscription from dropdowns
   - Optionally modify args and gas limit
   - Execute → `IFunctionsService.SendRequestAsync()` with the template source
   - Results appear in the requests grid below

5. **Request Tracking** — `FunctionsRequests` table logs every request with its `RequestId`, `SubscriptionId`, `Source`, `Status`, and `Response`. The grid shows recent requests across all chains.

### 3.4 Subscription Management & Project Linking

**Goal:** Track VRF and Functions subscriptions and link them to detected Solidity projects.

**Data Model:**
- `Subscriptions` — Mirrors `VrfSubscriptions` but for Functions (Id, SubscriptionId, Owner, LinkBalance, ChainId, LastChecked)
- `Projects_VRFSubscriptions` — Many-to-many link between Projects and VRF subscriptions
- `Projects_ChainLinkSubscriptions` — Same for Functions subscriptions

**Discovery Flow:** VRF subscriptions are discovered via on-chain `SubscriptionCreated` event scanning. Functions subscriptions use the router's `getSubscriptionCount()` + `getSubscriptionsInRange()` view functions to enumerate all subscriptions and filter by owner address — this is more reliable than event scanning which can miss older subscriptions outside the block scan window. Both discovery paths run in parallel across all enabled chains.

**Project Linking UI:** The Projects tab uses a master-detail layout with the project grid on top and two sub-grids below (VRF links left, Functions links right) with full CRUD per sub-grid.

### 3.5 Project Provisioning System

**Goal:** Fully automate the setup of Chainlink services for new projects — create subscriptions, register consumer contracts, and fund subscriptions across all required chains.

**Manifest (`chainlink.json`):**

Each project can have a `chainlink.json` file in its root directory that declares what Chainlink services it needs:

```json
{
  "projectName": "MyProject",
  "chains": {
    "ethereum-sepolia": {
      "contracts": [
        { "name": "MyVrfConsumer", "address": "0x...", "needs": ["vrf"] },
        { "name": "MyFunctionsClient", "address": "0x...", "needs": ["functions"] }
      ]
    },
    "arbitrum-sepolia": {
      "contracts": [
        { "name": "MyFunctionsClient", "address": "0x...", "needs": ["functions"] }
      ]
    }
  },
  "funding": {
    "minLinkPerVrfSubscription": 5.0,
    "minLinkPerFunctionsSubscription": 5.0
  }
}
```

Chain keys can be network names (e.g. `"ethereum-sepolia"`) or numeric chain IDs (e.g. `"11155111"`). The provisioning engine resolves them via `ToolkitSettings.Networks`.

**Provisioning Engine (`ProvisionService`):**

The `IProvisionService` interface provides six operations:
1. **`LoadManifestAsync`** — Reads `chainlink.json` from the project directory
2. **`SaveManifestAsync`** — Writes `chainlink.json` with updated state
3. **`ProvisionAsync`** — Idempotent provisioning: discovers existing subscriptions, creates missing ones, adds missing consumers, funds below-minimum subscriptions
4. **`CheckHealthAsync`** — Reports subscription balances vs minimums, missing consumers, and chain reachability
5. **`TopUpAsync`** — Funds any subscriptions that have dropped below minimum
6. **`GenerateManifestAsync`** — Scans project for Solidity contracts using VRF/Functions and Foundry broadcast artifacts for deployed addresses

All provisioning operations are idempotent — safe to run repeatedly. Contracts with empty addresses are skipped for consumer registration (safe for pre-deployment manifests).

**Manifest Generation:**
- Scans `contracts/`, `src/`, and root for `.sol` files
- Detects VRF usage: `VRFConsumerBase`, `VRFCoordinatorV2`, `requestRandomWords`
- Detects Functions usage: `FunctionsClient`, `FunctionsRequest`
- Scans Foundry `broadcast/` for deployed contract addresses from `run-latest.json`

### 3.6 RPC Rate Limiting & Parallel Queries

**Goal:** Prevent RPC endpoint throttling while maximizing query throughput.

**RPC Rate Limiter (`RpcRateLimiter`):**
- Per-endpoint `SemaphoreSlim` limits concurrent requests (default: 10)
- Sliding-window token bucket limits requests per second (default: 25/s)
- Configured via `RateLimitSettings` in `ToolkitSettings`

**Parallel Query Pattern:**
- Dashboard wallet balance queries fire all tasks concurrently, then await results
- VRF and Functions subscription discovery use `Select(async net => ...) + Task.WhenAll` to parallelize per-chain
- The rate limiter handles throttling transparently

### 3.7 Event-Driven Sync

**Goal:** Incrementally scan blockchain events to track subscription lifecycle changes.

**Design:**
- `IEventSyncService` scans 10 event types (5 VRF + 5 Functions): SubscriptionCreated, SubscriptionFunded, ConsumerAdded, ConsumerRemoved, SubscriptionCanceled
- `BlockCursorRepository` tracks scan progress per contract+event combination
- Scans in 49,999-block chunks, with a 500,000-block default lookback window on first run
- Shared event DTOs in `EventDefinitions/` namespace (VrfEventDefinitions, FunctionsEventDefinitions)

### 3.8 Gas Estimation & Block Explorer Services

**Gas Estimation (`IGasEstimationService`):**
- Estimates gas cost for transactions with USD conversion via price feeds
- Returns detailed breakdown: gas units, gas price, ETH cost, USD cost

**Block Explorer (`IBlockExplorerService`):**
- Fetches ABIs from block explorer APIs (Etherscan, etc.)
- Contract verification status checking
- Supports per-network `BlockExplorerApiUrl` configuration

### 3.9 Grid Sorting & Filtering

**Goal:** All data grids are sortable ascending/descending by clicking column headers.

**Implementation:**
- `SortGrid()` handles grids bound to anonymous type lists via `System.Collections.IList` and reflection-based property access
- `SortFilteredGrid()` for VRF/Functions grids: sorts the master `_allVrfRows`/`_allFuncSubRows` list in-place, then re-applies the active filter (creating a new list copy to force WinForms rebinding)
- `CompareValues()` provides alphanumeric-aware comparison: strips commas, attempts `decimal.TryParse` for formatted numbers, falls back to `IComparable` then string comparison
- Sort state tracked per grid in `_gridSortState` dictionary; clicking the same column toggles direction

**Filter Panels (VRF & Functions tabs):**
- Combo box with options: All, All Mainnet, All Testnet, and per-network entries
- Filters applied by comparing `ChainId` against testnet chain ID set from cached network data

### 3.10 Transaction Simulation

**Goal:** Allow dry-running contract calls via `eth_call` without broadcasting, to preview success/failure, gas costs, and return values before committing real transactions.

**Implementation:**
- `TransactionSimulationService` builds call inputs from ABI or raw hex data
- `SimulateCallAsync` — ABI-based simulation, decodes function signature and arguments
- `SimulateRawAsync` — Raw hex data simulation for pre-encoded calldata
- Uses `web3.Eth.Transactions.Call.SendRequestAsync` for eth_call simulation
- Falls back to `EstimateGasAsync` for gas estimation even if the call reverts
- `ExtractRevertReason` decodes Solidity revert strings from SmartContractRevertException, "execution reverted:" prefixes, and ABI-encoded Error(string)

### 3.11 RPC Health Monitoring

**Goal:** Monitor RPC endpoint reliability, latency, and circuit breaker status across all configured networks.

**Implementation:**
- `RpcHealthService` pings each endpoint with `eth_blockNumber` calls
- Reports latency (ms), block height, and circuit breaker state (Closed/Open/HalfOpen)
- Integrates with `RpcRetryPolicy.GetCircuitInfo()` for per-endpoint failure tracking
- Surfaced in the UI via a dedicated RPC Health grid and via `get_rpc_health` / `ping_rpc_endpoint` MCP tools

### 3.12 Request History & Analytics

**Goal:** Track VRF randomness requests and Functions executions over time for debugging and monitoring.

**Implementation:**
- `VrfRequestRepository` / `UpkeepExecutionRepository` persist request history in SQL
- `RequestHistoryTools` expose 5 MCP tools for querying VRF/Functions request history
- `UpkeepAnalyticsTools` expose 4 MCP tools for upkeep execution analytics, success rates, and gas trends
- UI grids on VRF and Functions tabs show recent request history with status indicators

### 3.13 Bulk Operations & Export/Import

**Goal:** Perform batch operations across chains and enable data portability.

**Implementation:**
- `BulkOperationTools` — 6 tools for bulk add/remove consumers and bulk funding across multiple subscriptions/chains in a single call
- `ExportImportTools` — 7 tools for JSON export/import of subscriptions, wallets, network configs, and saved contracts
- Both tool classes operate via existing service interfaces, parallelizing cross-chain calls with `Task.WhenAll`

### 3.14 External Integrations

**Subgraph Integration:**
- `SubgraphService` queries The Graph subgraphs via GraphQL HTTP posts
- Supports custom subgraph endpoints, health checks, and arbitrary queries
- 3 MCP tools: `query_subgraph`, `list_subgraph_endpoints`, `get_subgraph_health`

**DEX Swap Helpers:**
- `DexSwapService` integrates with Uniswap V3 for token swaps
- Provides swap quotes via `quoteExactInputSingle` and executes swaps via `exactInputSingle`
- Primary use case: swapping native ETH for LINK to fund subscriptions
- 3 MCP tools: `get_swap_quote`, `swap_native_for_link`, `get_link_price`

**CCIP Lifecycle Tracking:**
- `CcipLifecycleService` tracks cross-chain messages from source send through destination receipt
- Monitors message status transitions and delivery confirmation
- 3 MCP tools: `track_ccip_message`, `get_ccip_lifecycle`, `list_ccip_messages`

## 4. Data Layer Design

### 4.1 Database Schema

The application uses a single SQL Server database bootstrapped by `DatabaseInitializer.EnsureDatabaseExistsAsync()` (creates the DB if needed) and `InitializeAsync()` (creates all tables with `IF NOT EXISTS` guards).

**Tables:**
| Table | Purpose |
|---|---|
| Wallets | Imported/created wallet keys |
| Networks | EVM chain configurations + Chainlink contract addresses |
| Transactions | Logged on-chain transactions |
| PriceFeedSnapshots | Historical price captures |
| VrfSubscriptions | VRF subscription state cache |
| AutomationUpkeeps | Automation upkeep state cache |
| CcipMessages | Cross-chain message tracking |
| FunctionsRequests | Functions request log |
| FunctionsTemplates | Reusable JavaScript source templates |
| Projects | Scanned Solidity project metadata |
| Subscriptions | Functions subscription state cache |
| Projects_VRFSubscriptions | Project ↔ VRF subscription links |
| Projects_ChainLinkSubscriptions | Project ↔ Functions subscription links |
| SavedContracts | User-saved contract addresses + ABIs |
| AppConfig | Key-value application settings |
| BlockCursors | Event scan checkpoints per contract/event |

### 4.2 Write Concurrency

All write operations acquire a `SemaphoreSlim` write lock via `SqlConnectionFactory.AcquireWriteLockAsync()` to serialize writes and prevent contention.

### 4.3 Network Seeding & Hydration

`NetworkSeeder` (in `ChainlinkToolkit.Data`) provides two static methods:

1. **`SeedDefaultNetworksAsync(NetworkRepository repo)`** — On first run (when the `Networks` table is empty), inserts default configurations for 14 networks: Ethereum, Polygon, Avalanche, Arbitrum One, Base, Optimism, BSC (mainnets) and their corresponding testnets (Sepolia, Amoy, Fuji, Arbitrum Sepolia, Base Sepolia, Optimism Sepolia, BSC Testnet). Each network includes RPC URL, explorer URL, Chainlink contract addresses, configured price feeds, and known token addresses.

2. **`HydrateSettingsFromDatabaseAsync(NetworkRepository repo, ToolkitSettings settings)`** — Loads all enabled networks from the database, deserializes their `ConfigJson`, and populates `ToolkitSettings.Networks`. This bridges the database (source of truth) to the in-memory settings consumed by `EthereumClientManager` and all blockchain services.

## 5. MCP Integration

### 5.1 Execution Modes

The application supports three execution modes:

1. **WinForms mode** (default) — Full GUI with all tabs
2. **App MCP-only mode** (`--mcp-only` flag on the App) — Headless stdio server via `McpServerHost`
3. **Standalone McpHost** (`ChainlinkToolkit.McpHost`) — Dedicated console application for AI-agent integration, designed to be launched by Claude Code or other MCP clients

### 5.2 Standalone McpHost

`ChainlinkToolkit.McpHost` is a separate executable console application that:
- Uses `Microsoft.Extensions.Hosting` with `WithStdioServerTransport()` from the `ModelContextProtocol` SDK (v1.1.0)
- Advertises as `chainlink-toolkit` v1.0.0 with `Tools.ListChanged` capability
- Registers 27 tool classes exposing 138 MCP tools
- Logs warnings and errors to stderr (does not interfere with JSON-RPC on stdout)
- Initializes the database, seeds networks, hydrates settings and app config (DefaultNetwork, ProjectScanRoot), and marks the toolkit as ready before accepting requests

### 5.3 MCP Tool Classes (137 tools)

| Tool Class | Count | Domain |
|---|---|---|
| NetworkTools | 5 | Chain status, gas prices, add/update networks |
| WalletTools | 8 | Wallet CRUD, balance queries, transactions |
| PriceFeedTools | 5 | Oracle price reads, history |
| VrfTools | 10 | VRF subscription CRUD, consumer management, randomness requests |
| AutomationTools | 7 | Upkeep registration, funding, pause/unpause |
| CcipTools | 6 | Cross-chain messaging, token transfers, lane discovery |
| FunctionsTools | 11 | Functions subscription CRUD, request execution |
| ContractTools | 8 | Deploy, call, transact, ABI fetch, verification, gas estimation |
| CompilationTools | 4 | compile_contract, parse_build_artifacts, generate_consumer_contract, deploy_and_register |
| ProjectTools | 4 | Scan directories for Chainlink projects |
| ProvisionTools | 7 | Manifest management, provisioning, health checks, top-up |
| DataStreamsTools | 3 | Data Streams report retrieval and verification |
| ConfigTools | 4 | App configuration, readiness checks |
| DashboardTools | 1 | Cross-chain dashboard with totals and health |
| SavedContractTools | 3 | Reusable contract ABI storage |
| FunctionsTemplateTools | 4 | JavaScript source template library |
| ProjectLinkTools | 10 | Link/unlink projects to VRF and Functions subscriptions |
| BulkOperationTools | 6 | Bulk add/remove consumers, bulk funding across chains |
| ExportImportTools | 7 | Export/import subscriptions, wallets, networks, contracts |
| TransactionSimulationTools | 2 | Dry-run contract calls via eth_call |
| DatabaseTools | 3 | Database backup, restore, info |
| SubgraphTools | 3 | Query subgraphs, list endpoints, health checks |
| DexSwapTools | 3 | Uniswap V3 swap quotes, native-to-LINK swaps |
| RequestHistoryTools | 5 | VRF and Functions request history tracking |
| UpkeepAnalyticsTools | 4 | Upkeep execution analytics, success rates, gas trends |
| CcipLifecycleTools | 3 | CCIP message lifecycle tracking |
| RpcHealthTools | 2 | RPC endpoint health, latency, circuit breaker status |

### 5.4 Claude Code Configuration

To use with Claude Code, place a `.mcp.json` file in the working directory:

```json
{
  "mcpServers": {
    "chainlink-toolkit": {
      "type": "stdio",
      "command": "C:\\path\\to\\ChainlinkToolkit.McpHost.exe",
      "args": []
    }
  }
}
```

And enable in `.claude/settings.local.json`:

```json
{
  "enableAllProjectMcpServers": true
}
```

Both modes share the same DI container, services, repositories, and database.

### 5.5 Automated Project Setup via MCP

The `ProvisionTools` class enables Claude to fully automate Chainlink project setup:

1. **`setup_project`** — One-shot command: generates manifest if needed, provisions everything, checks health
2. **`generate_manifest`** — Scans project for Solidity contracts and Foundry deployments
3. **`provision_project`** — Creates missing subscriptions, adds consumers, funds below-minimum subs
4. **`check_project_health`** — Reports balance levels, missing consumers, chain connectivity
5. **`top_up_project`** — Auto-funds any underfunded subscriptions

Typical AI-agent workflow:
```
Claude: setup_project("C:\code_crypto\MyProject")
  → Loads chainlink.json (or generates one from Solidity analysis)
  → Creates VRF subscription on Ethereum Sepolia
  → Creates Functions subscription on Arbitrum Sepolia
  → Adds consumer contracts to both subscriptions
  → Funds each with 5.0 LINK
  → Returns health report (all green)
```

### 5.6 Compile → Deploy → Register Pipeline

The `CompilationTools` class extends the provisioning system to cover the full contract lifecycle — from Solidity source to deployed and registered consumer:

**`compile_contract`** — Invokes the appropriate compiler toolchain:
- **Auto-detection**: checks for `foundry.toml` (Foundry), `hardhat.config.*` (Hardhat), else falls back to `solc`
- Runs the compiler via `System.Diagnostics.Process` (e.g., `forge build`, `npx hardhat compile`, `solc --combined-json`)
- Parses the output artifacts for the target contract's ABI and bytecode
- Returns `CompilationResult` with ABI, bytecode, compiler version, warnings, and errors

**`parse_build_artifacts`** — Scans a project directory for pre-compiled output:
- Foundry: `out/<FileName>.sol/<ContractName>.json` (bytecode in `bytecode.object`)
- Hardhat: `artifacts/contracts/<Path>/<ContractName>.json` (bytecode as top-level string)
- Truffle: `build/contracts/<ContractName>.json` (includes `compiler.version`)
- Returns `List<BuildArtifact>` with ABI, bytecode, source path, and compiler version

**`generate_consumer_contract`** — Outputs ready-to-compile Solidity templates:
- **VRF consumer**: `VRFConsumerBaseV2Plus` with `requestRandomWords()`, `fulfillRandomWords()`, configurable keyHash/gasLimit/numWords, owner-only admin functions
- **Functions consumer**: `FunctionsClient` + `ConfirmedOwner` with `sendRequest()`, `fulfillRequest()`, configurable DON ID/gasLimit
- Auto-fills coordinator/router addresses from the network config for the specified chain ID
- Optionally writes the generated `.sol` file to disk

**`deploy_and_register`** — Single orchestration call that chains all steps:
1. Compile from source (or use provided bytecode, or find in build artifacts)
2. Deploy via `IContractService.DeployContractAsync`
3. Register as VRF consumer via `IVrfService.AddConsumerAsync` (if `vrfSubscriptionId` provided)
4. Register as Functions consumer via `IFunctionsService.AddConsumerAsync` (if `functionsSubscriptionId` provided)
5. Update `chainlink.json` manifest with deployed address, source path, and bytecode
6. Return `DeployAndRegisterResult` with deployment address, registration results, and any errors

**Manifest enhancement**: `ContractManifest` now includes `SourcePath` (path to `.sol` file) and `Bytecode` (compiled hex) fields, enabling the pipeline to track compilation state across provision cycles.

Typical AI-agent workflow:
```
Claude: generate_consumer_contract("MyVRFConsumer", "vrf", 11155111, "12345")
  → Writes MyVRFConsumer.sol with Sepolia VRF coordinator address

Claude: deploy_and_register("MyVRFConsumer", 11155111, "C:\code_crypto\MyProject",
           sourcePath: "contracts/MyVRFConsumer.sol", vrfSubscriptionId: "12345")
  → Compiles via Foundry → deploys → registers on sub 12345 → updates chainlink.json
```

## 6. Test Suite

101 unit tests in `tests/ChainlinkToolkit.Tests.Unit/` using xUnit:

| Test Class | Tests | Coverage |
|---|---|---|
| `RpcRetryPolicyTests` | 11 | Retry logic, exponential backoff, circuit breaker state transitions |
| `NetworkConfigFunctionsDonIdTests` | 5 | Functions DON ID configuration and validation |
| `ProjectManifestTests` | 16 | Manifest serialization, chain resolution, contract matching, SourcePath/Bytecode fields |
| `SqlConnectionFactoryTests` | 13 | Connection creation, write locks, command timeout, concurrency |
| `EthereumClientManagerTests` | 14 | Client caching, multi-chain, network config lookup, error handling |
| `AbiParserTests` | varies | ABI JSON parsing, function/event extraction, type validation |
| `NetworkConfigTests` | varies | Network configuration serialization and validation |
| `RpcRateLimiterTests` | varies | Concurrency limits, sliding-window token bucket behavior |
| `GasEstimationServiceTests` | varies | Gas estimation calculations, USD conversion |
| `ToolkitSettingsTests` | varies | Configuration binding and default values |

## 7. Security Considerations

- Private keys are stored encrypted in the `EncryptedPrivateKey` column (encrypted by `SecureWalletManager`)
- No secrets are stored in configuration files — connection strings and RPC URLs are the only sensitive values in `appsettings.json`
- Contract interactions require explicit user confirmation for write operations
- All SQL parameters use parameterized queries (no string concatenation)
- RPC rate limiter prevents accidental DDoS of RPC endpoints
