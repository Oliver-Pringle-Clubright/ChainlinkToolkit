# ChainlinkToolkit — Technical Specification

## 1. Technology Stack

| Component | Technology | Version |
|---|---|---|
| Runtime | .NET | 8.0 |
| UI Framework | Windows Forms | .NET 8.0 built-in |
| Blockchain Client | Nethereum | 5.8.0 |
| Database | SQL Server (LocalDB or full) | Via Microsoft.Data.SqlClient 5.2.2 |
| Configuration | Microsoft.Extensions.Configuration | 8.x / 10.x |
| DI Container | Microsoft.Extensions.DependencyInjection | 8.x / 10.x |
| Hosting | Microsoft.Extensions.Hosting | 8.0.1 |
| MCP Server | ModelContextProtocol SDK | 1.1.0 |
| Testing | xUnit | 2.x |

## 2. Solution Structure

```
ChainlinkToolkit.sln
├── src/
│   ├── ChainlinkToolkit.Core/          # Interfaces, models, configuration, ABI parser
│   ├── ChainlinkToolkit.Data/          # SQL repositories, schema initializer, network seeder
│   ├── ChainlinkToolkit.Blockchain/    # Nethereum services, ABI definitions, rate limiter
│   ├── ChainlinkToolkit.Mcp/           # MCP tool definitions (shared library)
│   ├── ChainlinkToolkit.App/           # WinForms entry point, MainForm, MCP host
│   └── ChainlinkToolkit.McpHost/       # Standalone MCP server (console app)
├── tests/
│   └── ChainlinkToolkit.Tests.Unit/    # Unit tests (xUnit)
└── doc/                                # Documentation
```

## 3. Core Module

### 3.1 Interfaces

All blockchain service contracts are defined in `Core/Interfaces/` (21 interfaces):

```csharp
INetworkService         // Network/chain configuration management
IWalletService          // Wallet creation, import, balance queries
IPriceFeedService       // Chainlink Price Feed reads
IVrfService             // VRF subscription management, random number requests
IAutomationService      // Automation upkeep registration and management
ICcipService            // Cross-chain message sending and tracking
IFunctionsService       // Functions request execution and subscription management
IContractService        // Generic contract read/write via ABI
IProjectScannerService  // Solidity project scanning and analysis
IDataStreamsService      // Data Streams verification
IGasEstimationService   // Transaction gas cost estimation with USD conversion
IBlockExplorerService   // ABI fetch from block explorers, contract verification
IEventSyncService       // Incremental blockchain event scanning for VRF/Functions
IProvisionService       // Automated project provisioning (subscriptions, consumers, funding)
ICompilationService     // Solidity compilation, artifact parsing, consumer template generation
ITransactionSimulationService // Transaction dry-run via eth_call with gas cost estimation
ISubgraphService        // Subgraph/indexer queries and health checks
IDexSwapService         // DEX swap operations (Uniswap V3)
IUpkeepAnalyticsService // Upkeep execution analytics and gas trends
ICcipLifecycleService   // CCIP message lifecycle tracking across chains
IRpcHealthService       // RPC endpoint health, latency, circuit breaker status
```

Each interface includes a `DiscoverSubscriptionsByOwnerAsync(string ownerAddress, int chainId)` method (where applicable) for on-chain subscription discovery.

### 3.2 ABI Parser

`Core/AbiParser.cs` provides static ABI parsing:

```csharp
public static class AbiParser
{
    public static ParsedAbi Parse(string abiJson);
    public static bool IsValidAbi(string abiJson);
}
```

**Records:**
- `AbiFunction(Name, StateMutability, Inputs, Outputs, IsReadOnly)` — `IsReadOnly` is true when `StateMutability` is `"view"` or `"pure"`
- `AbiParam(Name, Type)` — Represents a single function parameter
- `AbiEvent(Name, Inputs)` — Represents a contract event
- `ParsedAbi(Functions, Events)` — Aggregated parse result, sorted alphabetically by name

**Supported Solidity types for parameter conversion:**
| Solidity Type | .NET Type |
|---|---|
| `uint256`, `uint128`, `uint64`, `uint32`, `uint16`, `uint8` | `BigInteger` |
| `int256`, `int128`, `int64`, `int32`, `int16`, `int8` | `BigInteger` |
| `bool` | `bool` |
| `address` | `string` |
| `bytes`, `bytes32` | `string` (hex) |
| All others | `string` |

### 3.3 Models

| File | Records |
|---|---|
| `ProjectModels.cs` | `ScannedProject`, `ScannedProjectWithId` |
| `ProjectManifest.cs` | `ProjectManifest`, `ChainManifest`, `ContractManifest` (with `SourcePath`, `Bytecode`), `FundingConfig`, `ProvisionResult`, `ProvisionAction`, `ProjectHealthReport`, `ChainHealthStatus`, `SubscriptionHealth` |
| `GasEstimation.cs` | `GasEstimate`, `GasEstimateDetails` |
| `BlockExplorerModels.cs` | `AbiResult`, `ContractVerification` |
| `SavedContractModels.cs` | `SavedContract(Id, Name, Address, ChainId, Abi, CreatedAt)` |
| `FunctionsTemplateModels.cs` | `FunctionsTemplate(Id, Name, Description, SourceCode, DefaultArgs, Language, CreatedAt, UpdatedAt)` |
| `SubscriptionLinkModels.cs` | `ProjectVrfSubscriptionLink`, `ProjectFunctionsSubscriptionLink` |
| `VrfModels.cs` | `VrfSubscriptionInfo`, `VrfConsumerDetail` |
| `FunctionsModels.cs` | `FunctionsSubscriptionInfo`, `FunctionsResponse` |
| `CcipModels.cs` | `CcipMessageStatus`, `CcipLane` |
| `AutomationModels.cs` | `UpkeepInfo` |
| `DataStreamsModels.cs` | `DataStreamReport` |
| `ContractModels.cs` | `TransactionResult`, `TransactionInfo` |
| `WalletModels.cs` | `WalletInfo`, `WalletBalance` |
| `NetworkStatus.cs` | `NetworkStatus` |
| `PriceFeedModels.cs` | `PriceFeedResult` |
| `CompilationModels.cs` | `CompilerKind`, `CompilationResult`, `BuildArtifact`, `ConsumerTemplate`, `DeployAndRegisterResult`, `ConsumerRegistration` |
| `TransactionSimulationModels.cs` | `TransactionSimulationResult` |
| `SubgraphModels.cs` | `SubgraphQueryResult`, `SubgraphEndpoint`, `SubgraphHealth` |
| `DexSwapModels.cs` | `SwapQuote`, `SwapResult`, `TokenPrice` |
| `RequestHistoryModels.cs` | `VrfRequestHistoryEntry`, `FunctionsRequestHistoryEntry` |
| `UpkeepAnalyticsModels.cs` | `UpkeepExecutionEntry`, `UpkeepAnalyticsSummary` |
| `CcipLifecycleModels.cs` | `CcipLifecycleEntry`, `CcipLifecycleSummary` |
| `RpcHealthModels.cs` | `RpcEndpointHealth`, `RpcPingResult` |
| `DatabaseModels.cs` | `DatabaseInfo`, `BackupResult`, `RestoreResult` |

### 3.4 Configuration

`ToolkitSettings` is bound from `appsettings.json`:

```json
{
  "ToolkitSettings": {
    "SqlConnectionString": "Server=(localdb)\\MSSQLLocalDB;Database=ChainlinkToolkit;...",
    "DefaultNetwork": "Ethereum Sepolia",
    "ProjectScanRoot": "C:\\projects",
    "MaxConcurrentRpcCalls": 10,
    "TransactionTimeoutSeconds": 120,
    "NetworkPluginDirectory": "networks",
    "RateLimit": {
      "MaxRequestsPerSecond": 25,
      "MaxConcurrentPerEndpoint": 10
    },
    "Mcp": {
      "Enabled": true,
      "ServerName": "chainlink-toolkit",
      "ServerVersion": "1.0.0"
    }
  }
}
```

**Runtime Hydration:** The `Networks` dictionary in `ToolkitSettings` is not populated from `appsettings.json`. Instead, it is hydrated at startup from the database by `NetworkSeeder.HydrateSettingsFromDatabaseAsync()`. This ensures all blockchain services can resolve chain configurations.

**NetworkConfig** fields include: Name, ChainId, RpcUrl, WssUrl, IsTestnet, ExplorerUrl, CcipChainSelector, LinkTokenAddress, VrfCoordinatorAddress, AutomationRegistryAddress, AutomationRegistrarAddress, CcipRouterAddress, FunctionsRouterAddress, DataStreamsVerifierAddress, BlockExplorerApiUrl, NativeCurrencySymbol, CustomContracts.

## 4. Data Module

### 4.1 SqlConnectionFactory

Central connection provider. All repositories receive this as a constructor dependency.

```csharp
public class SqlConnectionFactory
{
    public SqlConnection CreateConnection();
    public string ConnectionString { get; }
    public async Task<IDisposable> AcquireWriteLockAsync();  // SemaphoreSlim(1,1)
}
```

### 4.2 DatabaseInitializer

Bootstrap sequence:
1. `EnsureDatabaseExistsAsync()` — Connects to `master`, creates the target database if absent
2. `InitializeAsync()` — Runs `IF NOT EXISTS` CREATE TABLE statements for all 16 tables

All table creation is idempotent and safe to run on every application start.

### 4.3 NetworkSeeder

Located in `ChainlinkToolkit.Data` (shared by both App and McpHost):

```csharp
public static class NetworkSeeder
{
    // Seeds 12 default networks (6 mainnets + 6 testnets) if the table is empty
    public static async Task SeedDefaultNetworksAsync(NetworkRepository repo);

    // Loads all enabled networks from DB into ToolkitSettings.Networks
    public static async Task HydrateSettingsFromDatabaseAsync(NetworkRepository repo, ToolkitSettings settings);
}
```

**Default Networks Seeded:**
| Network | Chain ID | Type |
|---|---|---|
| Ethereum | 1 | Mainnet |
| Polygon | 137 | Mainnet |
| Avalanche | 43114 | Mainnet |
| Arbitrum One | 42161 | Mainnet |
| Base | 8453 | Mainnet |
| Optimism | 10 | Mainnet |
| Ethereum Sepolia | 11155111 | Testnet |
| Polygon Amoy | 80002 | Testnet |
| Avalanche Fuji | 43113 | Testnet |
| Arbitrum Sepolia | 421614 | Testnet |
| Base Sepolia | 84532 | Testnet |
| Optimism Sepolia | 11155420 | Testnet |

### 4.4 Repository Specifications

#### TransactionRepository

| Method | SQL | Notes |
|---|---|---|
| `InsertAsync(...)` | INSERT INTO Transactions | Write-locked |
| `GetByHashAsync(hash)` | WHERE TransactionHash = @TxHash | |
| `GetRecentAsync(chainId, limit)` | WHERE ChainId, ORDER BY Timestamp DESC | |
| `GetRecentAcrossAllChainsAsync(limit)` | TOP(@Limit) ORDER BY Timestamp DESC | Cross-chain dashboard |
| `GetCountSinceAsync(since)` | COUNT(*) WHERE Timestamp >= @Since | 24h tx count |
| `GetByContractAsync(address, chainId, limit)` | WHERE ToAddress = @Address | Contract tab history |

#### FunctionsRequestRepository

| Method | SQL |
|---|---|
| `InsertAsync(...)` | INSERT INTO FunctionsRequests |
| `UpdateResponseAsync(requestId, status, response)` | UPDATE WHERE RequestId |
| `GetByRequestIdAsync(requestId)` | SELECT WHERE RequestId |
| `GetRecentAsync(limit)` | TOP(@Limit) ORDER BY CreatedAt DESC |

#### FunctionsTemplateRepository

| Method | SQL |
|---|---|
| `InsertAsync(name, description, sourceCode, defaultArgs, language)` | INSERT OUTPUT INSERTED.Id |
| `UpdateAsync(id, ...)` | UPDATE WHERE Id |
| `DeleteAsync(id)` | DELETE WHERE Id |
| `GetAllAsync()` | SELECT ORDER BY Name |
| `GetCountAsync()` | SELECT COUNT(*) |
| `SeedDefaultTemplatesAsync()` | Seeds 4 templates if count = 0 |

#### SavedContractRepository

| Method | SQL |
|---|---|
| `InsertAsync(name, address, chainId, abi)` | INSERT |
| `DeleteAsync(id)` | DELETE WHERE Id |
| `GetAllAsync()` | SELECT ORDER BY Name |
| `GetByChainIdAsync(chainId)` | WHERE ChainId ORDER BY Name |

#### SubscriptionRepository

| Method | SQL |
|---|---|
| `UpsertAsync(subscriptionId, owner, linkBalance, chainId)` | MERGE on SubscriptionId + ChainId |
| `GetAllAsync()` | SELECT all |
| `GetBySubscriptionIdAsync(subscriptionId, chainId)` | WHERE SubscriptionId + ChainId |
| `GetByIdAsync(id)` | WHERE Id |

#### ProjectVrfSubscriptionRepository / ProjectSubscriptionRepository

Both follow the same pattern:
| Method | SQL |
|---|---|
| `InsertAsync(projectId, chainId, name, subscriptionId?)` | INSERT |
| `UpdateAsync(id, chainId, name, subscriptionId?)` | UPDATE WHERE Id |
| `DeleteAsync(id)` | DELETE WHERE Id |
| `GetByProjectIdAsync(projectId)` | WHERE ProjectId |

#### AppConfigRepository

| Method | SQL |
|---|---|
| `GetAsync(key)` | SELECT WHERE Key |
| `SetAsync(key, value)` | MERGE on Key |

#### BlockCursorRepository

| Method | SQL |
|---|---|
| `GetCursorAsync(contractAddress, eventName, chainId)` | SELECT WHERE contract+event+chain |
| `SetCursorAsync(contractAddress, eventName, chainId, blockNumber)` | MERGE on contract+event+chain |

## 5. Blockchain Module

### 5.1 RpcRateLimiter

Per-endpoint rate limiter protecting against RPC throttling:

```csharp
public class RpcRateLimiter
{
    public RpcRateLimiter(int maxConcurrentPerEndpoint, int maxRequestsPerSecond);
    public async Task<T> ExecuteAsync<T>(string endpoint, Func<Task<T>> action);
}
```

- `SemaphoreSlim` per endpoint for concurrency control
- Sliding-window token bucket for per-second rate limiting
- Default: 10 concurrent, 25/s per endpoint

### 5.2 EthereumClientManager

Maintains a `ConcurrentDictionary<int, Web3>` of Nethereum clients keyed by `chainId`. Creates new connections on demand using the RPC URL from `ToolkitSettings.Networks` (hydrated from the database at startup). Also manages per-chain `SemaphoreSlim` nonce locks for safe concurrent transaction submission.

Key methods:
- `GetClient(int chainId)` — Read-only Web3 client
- `GetClientWithAccount(int chainId, string privateKey)` — Authenticated Web3 for signing
- `GetNetworkConfigOrThrow(int chainId)` — Resolves config or throws `InvalidOperationException`
- `AcquireNonceLockAsync(int chainId)` — Prevents nonce collisions on concurrent writes
- `ExecuteRpcAsync<T>(int chainId, Func<Web3, Task<T>> action)` — Rate-limited RPC execution

### 5.3 ABI Definitions

Static `const string Abi` fields in `Blockchain/AbiDefinitions/` (9 ABI classes):

| Class | Contract |
|---|---|
| `Erc20Abi` | Standard ERC-20 interface |
| `LinkTokenAbi` | LINK token (ERC-677) |
| `PriceFeedAbi` | Chainlink AggregatorV3Interface |
| `VrfCoordinatorAbi` | VRF Coordinator V2.5 |
| `FunctionsRouterAbi` | Functions Router |
| `CcipRouterAbi` | CCIP Router |
| `AutomationRegistryAbi` | Automation KeeperRegistry 2.1 |
| `DataStreamsVerifierAbi` | Data Streams Verifier |
| `AccessControllerAbi` | TermsOfServiceAllowList (IAccessController) |

### 5.4 Event Definitions

Shared event DTOs in `Blockchain/EventDefinitions/`:

| File | Events |
|---|---|
| `VrfEventDefinitions.cs` | SubscriptionCreated, SubscriptionFunded, ConsumerAdded, ConsumerRemoved, SubscriptionCanceled |
| `FunctionsEventDefinitions.cs` | SubscriptionCreated, SubscriptionFunded, ConsumerAdded, ConsumerRemoved, SubscriptionCanceled |

### 5.5 Service Implementations

Each service in `Blockchain/Services/` implements the corresponding `Core/Interfaces/I*Service`:

- Uses `EthereumClientManager` to get `Web3` for the target chain
- Constructs Nethereum `Contract` objects from ABI + address
- Calls `contract.GetFunction("methodName").CallAsync<T>(...)` for reads
- Calls `contract.GetFunction("methodName").SendTransactionAndWaitForReceiptAsync(...)` for writes
- Logs write transactions via `TransactionRepository`

Additional services:

- **`ProvisionService`** — Implements `IProvisionService` for automated project setup. Resolves chain names/IDs via `ToolkitSettings.Networks`, discovers existing subscriptions, creates missing ones, adds missing consumers (skipping empty addresses), and funds below-minimum subscriptions.
- **`EventSyncService`** — Implements `IEventSyncService` for incremental event scanning across VRF/Functions contracts.
- **`GasEstimationService`** — Implements `IGasEstimationService` for transaction cost estimation with USD price conversion.
- **`BlockExplorerService`** — Implements `IBlockExplorerService` for ABI fetching and contract verification via block explorer APIs.
- **`CompilationService`** — Implements `ICompilationService` for Solidity compilation (solc/Foundry/Hardhat), build artifact parsing, and VRF/Functions consumer template generation. Uses `System.Diagnostics.Process` to invoke compiler toolchains.
- **`TransactionSimulationService`** — Implements `ITransactionSimulationService` for dry-running contract calls via `eth_call` and `eth_estimateGas`.
- **`SubgraphService`** — Implements `ISubgraphService` for querying The Graph subgraphs via GraphQL.
- **`DexSwapService`** — Implements `IDexSwapService` for Uniswap V3 swap quotes and execution (native → LINK).
- **`UpkeepAnalyticsService`** — Implements `IUpkeepAnalyticsService` for upkeep execution analytics and gas trend analysis.
- **`CcipLifecycleService`** — Implements `ICcipLifecycleService` for CCIP message lifecycle tracking.
- **`RpcHealthService`** — Implements `IRpcHealthService` for RPC endpoint health monitoring and circuit breaker status.

### 5.6 Subscription Discovery

**VRF** — `VrfService.DiscoverSubscriptionsByOwnerAsync`:
1. Scans `SubscriptionCreated` events on the VRF Coordinator
2. For each discovered subscription, calls `getSubscription()` on-chain
3. Upserts results into `VrfSubscriptions` table

**Functions** — `FunctionsService.DiscoverSubscriptionsForOwnersAsync`:
1. Calls `getSubscriptionCount()` on the Functions Router to get total count
2. Calls `getSubscriptionsInRange(start, end)` in batches of 100 to enumerate all subscriptions
3. Filters by owner address match from the returned tuple array
4. Upserts results into `Subscriptions` table

The Functions approach avoids event scanning (which can miss subscriptions outside the block window) by directly querying the contract's state.

### 5.7 Functions Terms of Service

Before creating Functions subscriptions, the toolkit checks the allow list:
1. Calls `getAllowListId()` on the Functions Router
2. Calls `getContractById(allowListId)` to get the AllowList contract address
3. Calls `hasAccess(walletAddress, "")` on the AllowList contract (via `AccessControllerAbi`)
4. If not allowed, returns a clear error directing the user to https://functions.chain.link to accept the ToS

## 6. Application Module

### 6.1 Program.cs Entry Point

```
Main(args)
├── --mcp-only? → RunMcpOnlyAsync() → headless MCP stdio server
└── default     → BuildServices()
                  → DatabaseInitializer.InitializeAsync()
                  → NetworkSeeder.SeedDefaultNetworksAsync()
                  → NetworkSeeder.HydrateSettingsFromDatabaseAsync()
                  → HydrateAppConfigAsync()
                  → FunctionsTemplateRepository.SeedDefaultTemplatesAsync()
                  → ToolkitReadiness.MarkReady()
                  → Application.Run(MainForm)
```

### 6.2 Startup Initialization

Both the GUI app and McpHost follow the same initialization sequence:
1. Build DI container with all services (including `ToolkitReadiness` singleton)
2. Initialize database schema (`DatabaseInitializer`)
3. Seed default networks if table is empty (`NetworkSeeder.SeedDefaultNetworksAsync`)
4. Hydrate `ToolkitSettings.Networks` from database (`NetworkSeeder.HydrateSettingsFromDatabaseAsync`)
5. Hydrate app config (DefaultNetwork, ProjectScanRoot) from `AppConfig` table
6. Seed default Functions templates (GUI app only)
7. Mark toolkit as ready via `ToolkitReadiness.MarkReady()`
8. Start the application (WinForms or MCP server)

### 6.3 DI Registration

All registrations are `AddSingleton`. Services registered:
- `ToolkitSettings` (from IOptions)
- `SqlConnectionFactory`, `DatabaseInitializer`
- `ToolkitReadiness` (startup completion tracker)
- `RpcRateLimiter` (configured from `RateLimitSettings`)
- `EthereumClientManager`
- `HttpClient`
- 16 repositories (Wallet, Network, Transaction, PriceFeedSnapshot, VrfSubscription, AutomationUpkeep, CcipMessage, FunctionsRequest, Project, Subscription, ProjectVrfSubscription, ProjectSubscription, SavedContract, FunctionsTemplate, AppConfig, BlockCursor)
- 14 blockchain services (via reflection): NetworkService, WalletService, PriceFeedService, VrfService, AutomationService, CcipService, FunctionsService, ContractService, ProjectScannerService, DataStreamsService, GasEstimationService, BlockExplorerService, EventSyncService, ProvisionService
- `SecureWalletManager` (via reflection)

### 6.4 MainForm Lifecycle

On `Shown` event, the form automatically loads:
1. Networks (populates dropdowns and caches)
2. Wallets (populates wallet grid)
3. Projects (populates project grid)
4. Dashboard (cross-chain aggregation with parallel queries)

### 6.5 MainForm Tab Structure

| Tab | Purpose | Key Controls |
|---|---|---|
| Dashboard | Cross-chain aggregation | Summary cards, dgvCrossChain, health list, activity list |
| Networks | Chain configuration | dgvNetworks, Add/Refresh buttons |
| Wallets | Key management | dgvWallets, Create/Import/Refresh/Balance buttons |
| Price Feeds | Oracle prices | dgvPriceFeeds, network combo, Refresh/Snapshot buttons |
| VRF | Random number service | dgvVrf (sortable, filterable), dgvVrfConsumers, filter combo, Create/Fund/Refresh buttons |
| Automation | Upkeep management | dgvAutomation (sortable), Register/Refresh buttons |
| CCIP | Cross-chain messaging | dgvCcip (sortable), Send/Refresh buttons |
| Functions | Subscription mgmt + templates | dgvFuncSubs (sortable, filterable), dgvFuncSubConsumers, filter combo, Create/Fund/Refresh buttons; Template list, source editor, chain/sub combos, gas limit, args, execute button, requests grid |
| Contracts | Generic interaction | Chain/address/ABI selectors, function list, dynamic params, result display, tx history |
| Projects | Solidity project tracking | Project grid, VRF sub-grid, Functions sub-grid, CRUD buttons |
| Transactions | Transaction log | dgvTransactions (sortable), Refresh button |
| Settings | Configuration | SQL connection, default network, scan root text fields |

### 6.6 Grid Sorting Infrastructure

All data grids support ascending/descending sort by clicking column headers.

```csharp
// Per-grid sort state
Dictionary<string, (string Column, bool Ascending)> _gridSortState;

// For grids bound directly to data
void SortGrid(DataGridView grid, int columnIndex);

// For grids with filter panels (VRF, Functions)
void SortFilteredGrid(DataGridView grid, int columnIndex,
    List<object> masterList, Action applyFilter);

// Alphanumeric comparison: strips commas, tries decimal parse, falls back to IComparable/string
static int CompareValues(object? a, object? b);
```

7 ColumnHeaderMouseClick handlers: DgvVrf, DgvVrfConsumers, DgvFuncSubs, DgvFuncSubConsumers, DgvAutomation, DgvCcip, DgvTransactions.

### 6.7 Contract Interaction Execution Flow

```
User selects ABI preset / pastes ABI / loads saved contract
  → AbiParser.Parse(abiJson) → ParsedAbi
  → lstContractFunctions populated with [R]/[W] prefix per function
  → User selects function
    → BuildParamInputs() creates dynamic Label+TextBox per parameter
    → User fills parameters
    → Read? → CollectParamValues() → IContractService.CallContractAsync()
              → Result displayed as formatted JSON
    → Write? → CollectParamValues() → IContractService.SendContractTransactionAsync()
               → Tx hash + receipt displayed, logged to Transactions table
```

### 6.8 Functions Template Execution Flow

```
User selects template from list
  → Source, description, default args populate editor
  → User selects chain + subscription
  → User modifies args/gas limit if needed
  → Execute → IFunctionsService.SendRequestAsync(source, subId, args, gasLimit, chainId)
  → Request logged to FunctionsRequests table
  → Requests grid refreshed
```

## 7. McpHost Module

### 7.1 Standalone MCP Server

`ChainlinkToolkit.McpHost` is a separate console application (`Exe` output type) that:

```
Program.cs
├── Host.CreateApplicationBuilder(args)
├── Logging: ClearProviders() + AddConsole(stderr Warning+)
├── Configure ToolkitSettings from appsettings.json
├── Register all repositories, services, EthereumClientManager, RpcRateLimiter
├── AddMcpServer() with WithStdioServerTransport()
│   └── Register 27 tool classes (138 tools total)
├── Build host
├── DatabaseInitializer.InitializeAsync()
├── NetworkSeeder.SeedDefaultNetworksAsync()
├── NetworkSeeder.HydrateSettingsFromDatabaseAsync()
├── Hydrate AppConfig (DefaultNetwork, ProjectScanRoot)
├── ToolkitReadiness.MarkReady()
└── host.RunAsync()
```

### 7.2 Transport

Uses **stdio** (standard input/output) with newline-delimited JSON-RPC messages. Stdout is reserved exclusively for JSON-RPC; diagnostic logging goes to stderr at Warning level and above.

### 7.3 Tool Implementation Pattern

All MCP tools follow a consistent pattern:

```csharp
[McpServerToolType]
public class XxxTools
{
    [McpServerTool, Description("...")]
    public static async Task<string> method_name(
        IServiceProvider serviceProvider,
        [Description("...")] param1,
        ...)
    {
        var service = serviceProvider.GetRequiredService<IService>();
        var result = await service.MethodAsync(...);
        return JsonSerializer.Serialize(result);
    }
}
```

- All methods are static async, returning JSON-serialized strings
- `IServiceProvider` is injected by the MCP SDK for DI resolution
- Parameters use `[Description]` attributes for tool documentation
- Hex data (bytes) is auto-detected by "0x" prefix and converted appropriately

## 8. Database Schema DDL

All tables use `IF NOT EXISTS` guards for idempotent creation. Key schema details:

```sql
-- Contract persistence for Contract Interaction tab
SavedContracts (
    Id INT IDENTITY PRIMARY KEY,
    Name NVARCHAR(200),
    Address NVARCHAR(42),
    ChainId INT,
    Abi NVARCHAR(MAX),
    CreatedAt DATETIME2 DEFAULT SYSUTCDATETIME()
)

-- Functions JavaScript templates
FunctionsTemplates (
    Id INT IDENTITY PRIMARY KEY,
    Name NVARCHAR(200),
    Description NVARCHAR(500) NULL,
    SourceCode NVARCHAR(MAX),
    DefaultArgs NVARCHAR(MAX) NULL,
    Language NVARCHAR(50) DEFAULT 'JavaScript',
    CreatedAt DATETIME2 DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2 DEFAULT SYSUTCDATETIME()
)

-- Functions subscriptions (mirrors VrfSubscriptions structure)
Subscriptions (
    Id INT IDENTITY PRIMARY KEY,
    SubscriptionId BIGINT,
    Owner NVARCHAR(42),
    LinkBalance DECIMAL(38,18) DEFAULT 0,
    ChainId INT,
    LastChecked DATETIME2 DEFAULT SYSUTCDATETIME()
)

-- Project-to-subscription linking
Projects_VRFSubscriptions (
    Id INT IDENTITY PRIMARY KEY,
    ProjectId INT FK → Projects(Id),
    ChainId INT,
    Name NVARCHAR(200),
    VRFSubscriptionId INT NULL FK → VrfSubscriptions(Id)
)

Projects_ChainLinkSubscriptions (
    Id INT IDENTITY PRIMARY KEY,
    ProjectId INT FK → Projects(Id),
    ChainId INT,
    Name NVARCHAR(200),
    SubscriptionId INT NULL FK → Subscriptions(Id)
)

-- Event scan checkpoints
BlockCursors (
    Id INT IDENTITY PRIMARY KEY,
    ContractAddress NVARCHAR(42),
    EventName NVARCHAR(200),
    ChainId INT,
    LastScannedBlock BIGINT,
    UpdatedAt DATETIME2 DEFAULT SYSUTCDATETIME()
)
```

## 9. Error Handling Strategy

- **Startup failures** — Database init errors show a `MessageBox` and exit gracefully
- **Tab loading errors** — Caught per-tab, displayed in status bar, other tabs remain functional
- **Blockchain RPC errors** — Caught per-operation, user notified via MessageBox or status bar; rate limiter prevents cascading failures
- **ABI parsing errors** — Validated via `AbiParser.IsValidAbi()` before parsing; parse errors shown in MessageBox
- **Write operations** — All behind `SemaphoreSlim` write lock to prevent concurrent modification
- **MCP tool errors** — Unhandled exceptions are caught by the MCP SDK and returned as `isError: true` responses; details logged to stderr
- **Provisioning errors** — Per-chain errors collected in `ProvisionResult.Errors`; partially provisioned state is safe due to idempotent operations

## 10. Build & Run

```bash
# Build entire solution
dotnet build ChainlinkToolkit.sln

# Run unit tests
dotnet test tests/ChainlinkToolkit.Tests.Unit

# Run (WinForms mode)
dotnet run --project src/ChainlinkToolkit.App

# Run (MCP-only mode via App)
dotnet run --project src/ChainlinkToolkit.App -- --mcp-only

# Run (Standalone MCP server)
dotnet run --project src/ChainlinkToolkit.McpHost

# Or run the built executable directly (used by Claude Code)
src/ChainlinkToolkit.McpHost/bin/Debug/net8.0/ChainlinkToolkit.McpHost.exe
```

**Prerequisites:**
- .NET 8.0 SDK
- SQL Server (LocalDB or full instance)
- Windows (WinForms requirement for GUI mode; McpHost runs on any .NET 8.0 platform)
