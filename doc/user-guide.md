# ChainlinkToolkit — User Guide

## Getting Started

### Prerequisites

- Windows 10 or later
- .NET 8.0 Runtime
- SQL Server (LocalDB works for development)
- An Ethereum RPC endpoint (e.g., Infura, Alchemy, or a local node)

### First Launch

1. Build and run the application:
   ```
   dotnet run --project src/ChainlinkToolkit.App
   ```
2. On first startup, the application will:
   - Create the database if it doesn't exist
   - Create all required tables
   - Seed default network configurations (14 networks: Ethereum, Polygon, Avalanche, Arbitrum, Base, Optimism, BSC — both mainnets and testnets)
   - Load network configurations into memory for blockchain services
   - Seed default Functions source templates
   - Automatically load wallets and projects

3. Configure your SQL Server connection string in the **Settings** tab if the default LocalDB connection doesn't suit your environment.

---

## Dashboard

The **Dashboard** tab provides a real-time cross-chain overview of all your Chainlink service usage.

### Summary Cards

The top row shows global totals and an active wallet summary:
- **Total LINK** — Sum of all LINK across VRF subscriptions, Functions subscriptions, Automation upkeeps, and wallet balances, split into Mainnet and Testnet figures
- **Total ETH** — Sum of all wallet ETH balances across chains, split into Mainnet and Testnet
- **Active Subscriptions** — Total count of VRF subs + Functions subs + Automation upkeeps
- **Chains Connected** — Number of enabled networks
- **24h Transactions** — Transaction count in the last 24 hours
- **Active Wallet** — Shows the active wallet's subscription LINK, ETH balance (on default network), and subscription count

### Cross-Chain Grid

Shows a per-network breakdown with columns:
- Network name and Chain ID
- VRF subscription count
- Functions subscription count
- Automation upkeep count
- Total LINK on that chain
- Connection status

### Subscription Health

The left panel lists every subscription and upkeep with a health indicator:
- **[OK]** — Balance above 1 LINK
- **[LOW]** — Balance below 1 LINK (consider topping up)
- **[PAUSED]** — Automation upkeep is paused

### Recent Activity

The right panel shows the 20 most recent transactions across all chains, with timestamps, method names, and truncated transaction hashes.

Click **Refresh Dashboard** to reload all data.

---

## Networks

Configure your EVM blockchain connections.

Each network entry includes:
- **Name** — Display name (e.g., "Ethereum Sepolia")
- **Chain ID** — Numeric chain identifier
- **RPC URL** — Your JSON-RPC endpoint
- **Config JSON** — Chainlink contract addresses for this chain (Price Feeds, VRF Coordinator, Functions Router, etc.)
- **Enabled** — Whether this network is active

Default networks are seeded on first startup with public RPC endpoints. For production use, replace these with your own RPC provider (Infura, Alchemy, etc.) for better reliability and speed. Click **Add Network** to configure additional chains or **Refresh** to reload.

Networks can also be added via the `add_network` MCP tool, which persists to the database and makes the network available immediately without restarting:

```
add_network(
  name: "BSC",
  chainId: 56,
  rpcUrl: "https://bsc-dataseed.bnbchain.org",
  nativeCurrencySymbol: "BNB",
  linkTokenAddress: "0x404460C6A5EdE2D891e8297795264fDe62ADBB75",
  vrfCoordinatorAddress: "0xd691f04bc0C9a24Edb78af9E005Cf85768F694C9",
  priceFeedsJson: "{\"BNB/USD\":\"0x0567F2323251f0Aab15c8dFb1967E4e8A7D42aeE\"}"
)
```

---

## Wallets

Manage your Ethereum wallets. Wallets are loaded automatically on application startup.

- **Create Wallet** — Generate a new random wallet (private key stored encrypted)
- **Import Wallet** — Import an existing wallet by private key
- **Get Balance** — Query the native token (ETH) and LINK balance on a selected network
- **Set Active** — Set the selected wallet as the active wallet for transactions
- **Refresh** — Reload wallet list

Only one wallet can be **active** at a time. The active wallet is used for all write (transaction) operations. The active wallet's balance on the default network is displayed on the Dashboard.

> **Security Note:** Private keys are encrypted before storage. Never share your database with untrusted parties.

---

## Price Feeds

Query Chainlink Price Feed oracle data.

1. Select a network from the dropdown
2. Click **Refresh** to load configured price feeds for that network
3. The grid shows the latest price, round ID, and feed address for each pair
4. Click **Snapshot Prices** to capture the current prices to the database for historical tracking

---

## VRF (Verifiable Random Function)

Manage VRF V2.5 subscriptions for provably fair randomness.

### Subscription Grid
Displays subscription ID, owner, LINK balance, native (ETH) balance, consumer count, version, network, and last check time. Click any column header to sort ascending/descending.

### Filtering
Use the filter dropdown above the grid to filter by:
- **All** — Show all subscriptions
- **All Mainnet** / **All Testnet** — Filter by network type
- Individual network names

### Subscription Operations
- **Create Subscription** — Create on a single chain, or multi-chain create across all testnets at once (with rollback on failure). Supports email and project name fields.
- **Fund Subscription** — Add LINK or native ETH to a subscription
- **Add Consumer** — Add a consumer contract address to the subscription
- **Cancel Subscription** — Removes all consumers, cancels on-chain, and withdraws remaining LINK/ETH
- **Refresh** — Reload subscriptions from blockchain

### Consumer Grid
Below the subscription grid, a consumers grid shows each consumer's address, date added, total ETH/LINK spent, and last fulfillment time. Click column headers to sort.

---

## Automation

Monitor and manage Chainlink Automation (Keepers) upkeeps.

- **Refresh** — Load upkeeps from the database
- **Register Upkeep** — Register a new automated task on-chain

The grid shows upkeep ID, target contract, balance, admin address, paused status, and chain. Click column headers to sort.

---

## CCIP (Cross-Chain Interoperability Protocol)

Send and track cross-chain messages.

- **Refresh** — Load CCIP messages from the database
- **Send Message** — Send a new cross-chain message

The grid shows message ID, source/destination chains, status, transaction hash, and timestamps. Click column headers to sort.

---

## Functions Subscriptions

The **Functions** tab manages Chainlink Functions subscriptions, mirroring the VRF tab structure.

### Subscription Grid
Displays subscription ID, owner, LINK balance, consumer count, network, email, project name, and last check time. Click any column header to sort ascending/descending.

### Filtering
Use the filter dropdown above the grid to filter by:
- **All** — Show all subscriptions
- **All Mainnet** / **All Testnet** — Filter by network type
- Individual network names

### Operations
- **Create Subscription** — Single-chain or multi-chain. Checks the Functions Terms of Service allow list before creating — if not accepted, directs you to https://functions.chain.link to accept.
- **Fund Subscription** — Add LINK tokens
- **Add Consumer** — Add a consumer contract address
- **Cancel Subscription** — Removes consumers, cancels on-chain, and withdraws remaining LINK
- **Refresh** — Reload from blockchain

### Consumer Grid
Shows consumers for the selected subscription with address, date added, and fulfillment stats. Click column headers to sort.

---

## Templates — Source Templates & Execution

The **Functions** tab combines a template library with a built-in execution workflow for Chainlink Functions.

### Template Library (Left Panel)

Browse, create, and manage reusable JavaScript source templates.

**Built-in Templates:**
- **HTTP GET Request** — Fetch JSON from any URL
- **Multi-Source Price** — Average price from CoinGecko + CoinCap
- **POST Request with Auth** — Authenticated POST with JSON body
- **Weather Oracle** — Temperature and humidity from wttr.in

**Template Operations:**
- **Add** — Create a new template with a name, description, source code, default args, and language
- **Edit** — Modify the selected template
- **Delete** — Remove the selected template (with confirmation)
- **Duplicate** — Create a copy of the selected template for experimentation

### Source Editor (Right Panel)

When you select a template, its source code appears in the editor. The template name, description, and default args are shown above.

### Execution

1. Select a template from the list
2. Choose a **Chain** from the dropdown
3. Choose a **Functions Subscription** (must have LINK balance)
4. Set the **Gas Limit** (default: 300000)
5. Modify the **Args** JSON array if needed
6. Click **Execute Functions Request**

The request is sent on-chain and logged. Results appear in the **Recent Requests** grid below.

### Requests Grid

Shows recent Functions requests with:
- Request ID
- Subscription ID
- Status (Pending, Fulfilled, Failed)
- Response data
- Chain ID
- Timestamp

Click **Refresh** to reload the requests grid.

---

## Contracts — Generic Contract Interaction

The **Contracts** tab lets you interact with any smart contract using its ABI.

### Setting Up a Contract

1. **Select a Chain** — Choose the network where the contract is deployed
2. **Enter the Contract Address** — Paste the contract's address
3. **Provide the ABI** using one of three methods:
   - **ABI Preset** — Select from built-in presets:
     - ERC-20 Token
     - LINK Token
     - Price Feed (AggregatorV3Interface)
     - VRF Coordinator V2.5
     - Functions Router
     - CCIP Router
     - Automation Registry
     - Data Streams Verifier
   - **Paste ABI** — Copy a JSON ABI array from a block explorer or compilation output and click "Paste ABI"
   - **Saved Contracts** — Select a previously saved contract from the dropdown

### Browsing Functions

Once an ABI is loaded, the function list shows all available functions with prefixes:
- **[R]** — Read-only (view/pure) — free to call, no gas needed
- **[W]** — Write (nonpayable/payable) — requires gas and active wallet

### Calling a Function

1. Select a function from the list
2. Fill in the parameter fields (automatically generated based on the function signature)
3. For **read** functions: Click **Call (Read)** — result appears in the result panel
4. For **write** functions: Click **Send Transaction** — transaction is sent, and the hash + receipt are displayed

**For payable functions:** An additional "ETH Value" field appears to specify the amount of native token to send.

### Saving Contracts

Click **Save Contract** to persist the current address + ABI for quick access later. Saved contracts are filtered by the selected chain.

### Transaction History

The bottom grid shows recent transactions to the current contract address on the selected chain.

---

## Projects

Scan and manage Solidity projects. Projects are loaded automatically on application startup.

### Project Grid

Shows detected projects with name, path, project type (Hardhat, Foundry, .NET solution, etc.), detected Chainlink services, assigned wallet, and last scan time.

- **Scan Projects** — Scan the configured project root directory for Chainlink-related projects
- **Add Project** — Manually add a project by selecting its folder
- **Refresh** — Reload the project list from the database

### Subscription Linking

Below the project grid, two sub-grids let you link subscriptions to projects:

**VRF Subscription Links (Left):**
- **Add** — Link a VRF subscription to the selected project
- **Edit** — Modify an existing link
- **Delete** — Remove a link

**Functions Subscription Links (Right):**
- **Add** — Link a Functions subscription to the selected project
- **Edit** — Modify an existing link
- **Delete** — Remove a link

When adding/editing a link, a dialog appears with:
- **Name** — Descriptive label for this link
- **Chain** — Which network the subscription is on
- **Subscription** — Dropdown of available subscriptions for the selected chain

---

## Project Provisioning (chainlink.json)

Automate the setup of Chainlink services for your projects using a declarative manifest.

### Creating a Manifest

Create a `chainlink.json` file in your project root:

```json
{
  "projectName": "MyProject",
  "chains": {
    "ethereum-sepolia": {
      "contracts": [
        { "name": "MyVrfConsumer", "address": "0x1234...", "needs": ["vrf"] },
        { "name": "MyFunctionsClient", "address": "0x5678...", "needs": ["functions"] }
      ]
    },
    "arbitrum-sepolia": {
      "contracts": [
        { "name": "MyFunctionsClient", "address": "0xabcd...", "needs": ["functions"] }
      ]
    }
  },
  "funding": {
    "minLinkPerVrfSubscription": 5.0,
    "minLinkPerFunctionsSubscription": 5.0
  }
}
```

Chain keys can be network names (e.g. `"ethereum-sepolia"`) or numeric chain IDs (e.g. `"11155111"`).

Leave contract addresses empty if not yet deployed — the provisioning engine will still create subscriptions but skip consumer registration until addresses are filled in.

### What Provisioning Does

When you run provisioning (via MCP tools or CLI), the engine:

1. **Discovers** existing subscriptions owned by your active wallet on each chain
2. **Creates** new subscriptions on chains where none exist
3. **Registers** consumer contracts that are missing from subscriptions
4. **Funds** subscriptions that are below the minimum LINK amount

All operations are **idempotent** — safe to run repeatedly without side effects.

### Health Checks

Health checks report:
- Whether each chain is reachable
- Subscription LINK balances vs. minimum required
- Whether all declared consumers are registered
- Missing subscriptions that need provisioning

---

## Transactions

Browse all recorded on-chain transactions across all networks.

The grid shows: hash, from/to addresses, value, method name, gas used, success/fail, network, chain ID, and timestamp. Click column headers to sort.

Click **Refresh** to reload.

---

## Settings

Configure application-level settings:

- **SQL Connection String** — Database connection
- **Default Network** — The network selected by default in dropdowns. Changing this automatically refreshes the dashboard.
- **Active Wallet** — Select which wallet is active for transactions
- **Project Scan Root** — Root directory for Solidity project scanning

---

## MCP Mode — AI Agent Integration

ChainlinkToolkit includes a standalone MCP (Model Context Protocol) server that exposes all 95 toolkit tools to AI agents like Claude.

### Standalone MCP Server (Recommended)

The dedicated `ChainlinkToolkit.McpHost` executable is designed for use with Claude Code:

```
ChainlinkToolkit.McpHost.exe
```

This starts a stdio-based JSON-RPC server. Configure it in your project's `.mcp.json`:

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

**Important:** The `.mcp.json` file must be in your working directory (where you launch Claude Code from), not in a subdirectory.

### App MCP-Only Mode (Alternative)

You can also run the GUI app in headless mode:

```
dotnet run --project src/ChainlinkToolkit.App -- --mcp-only
```

### Available MCP Tools

The MCP server exposes 95 tools organized in 16 categories:

| Category | Example Tools |
|---|---|
| **Networks** (4) | list_networks, get_network_status, get_gas_price, get_block_number |
| **Wallets** (8) | list_wallets, create_wallet, get_balance, get_token_balance, send_transaction, send_token |
| **Price Feeds** (5) | get_price, list_price_feeds, get_price_history, monitor_price_feed |
| **VRF** (10) | get_vrf_subscription, create_vrf_subscription, create_vrf_subscriptions_multi, fund_vrf_subscription, fund_vrf_subscription_native, cancel_vrf_subscription, add_vrf_consumer, remove_vrf_consumer, request_randomness, discover_vrf_subscriptions |
| **Automation** (7) | register_upkeep, get_upkeep, fund_upkeep, pause_upkeep, unpause_upkeep, cancel_upkeep, list_upkeeps |
| **CCIP** (6) | estimate_ccip_fee, send_ccip_message, check_ccip_lane, list_ccip_lanes |
| **Functions** (11) | send_functions_request, get_functions_response, get_functions_subscription, create_functions_subscription, create_functions_subscriptions_multi, fund_functions_subscription, add_functions_consumer, remove_functions_consumer, cancel_functions_subscription, discover_functions_subscriptions, list_functions_requests |
| **Contracts** (8) | deploy_contract, call_contract, send_contract_transaction, get_transaction_receipt, get_transaction_history, estimate_gas, get_contract_events, get_contract_code |
| **Projects** (4) | scan_projects, get_project_detail, list_chainlink_projects, build_project |
| **Provisioning** (7) | generate_manifest, load_manifest, save_manifest, provision_project, check_project_health, top_up_project, setup_project |
| **Data Streams** (3) | get_data_stream_report, get_bulk_data_stream_reports, verify_data_stream_report |
| **Config** (4) | get_config_value, set_config_value, get_toolkit_config, is_toolkit_ready |
| **Dashboard** (1) | get_cross_chain_dashboard |
| **Saved Contracts** (3) | list_saved_contracts, save_contract, delete_saved_contract |
| **Templates** (4) | list_functions_templates, create_functions_template, update_functions_template, delete_functions_template |
| **Project Links** (10) | add_project_vrf_link, list_project_functions_links, list_vrf_subscriptions |

The MCP server uses the same database as the GUI app, so changes made via the AI agent are visible in the GUI and vice versa.

### Automated Project Setup via MCP

The most powerful MCP capability is automated project provisioning. Claude can:

1. **`setup_project`** — One-shot command that generates a manifest, provisions all services, and checks health
2. **`generate_manifest`** — Scans your Solidity project for VRF/Functions usage and creates `chainlink.json`
3. **`provision_project`** — Creates subscriptions, registers consumers, funds everything
4. **`check_project_health`** — Verifies all subscriptions are funded and consumers registered
5. **`top_up_project`** — Auto-funds any underfunded subscriptions

Example workflow:
```
User: "Set up all Chainlink services for my new project at C:\code_crypto\MyProject"
Claude: → calls setup_project("C:\code_crypto\MyProject")
       → Creates VRF subscription on Ethereum Sepolia
       → Creates Functions subscription on Arbitrum Sepolia
       → Adds consumer contracts
       → Funds each with 5.0 LINK
       → Reports: "All services provisioned and healthy"
```

---

## Compile, Deploy & Register Pipeline

The toolkit automates the full lifecycle from Solidity source code to a deployed, registered consumer contract.

### Generating Consumer Templates

Use the `generate_consumer_contract` MCP tool to create ready-to-compile Solidity contracts:

```
generate_consumer_contract("MyVRFConsumer", "vrf", 11155111, subscriptionId: "12345")
```

This generates a complete VRF v2.5 consumer contract with:
- Correct `VRFConsumerBaseV2Plus` inheritance and imports
- Pre-filled VRF Coordinator address for the specified chain
- `requestRandomWords()` and `fulfillRandomWords()` callback
- Owner-only admin functions for keyHash, gasLimit, and subscription ID

For Functions consumers:
```
generate_consumer_contract("MyFunctionsConsumer", "functions", 11155111, subscriptionId: "67890")
```

Generates a `FunctionsClient` contract with `sendRequest()` / `fulfillRequest()` and pre-filled router address and DON ID.

### Compiling Contracts

```
compile_contract("C:\\code_crypto\\MyProject\\contracts\\MyVRFConsumer.sol")
```

Auto-detects the compiler toolchain:
- **Foundry** — if `foundry.toml` exists in the project root, runs `forge build`
- **Hardhat** — if `hardhat.config.js/ts` exists, runs `npx hardhat compile`
- **solc** — fallback, runs `solc --combined-json abi,bin --optimize`

Returns the ABI and bytecode for the target contract.

### Parsing Existing Build Artifacts

If you've already compiled your contracts, scan the project for artifacts:

```
parse_build_artifacts("C:\\code_crypto\\MyProject")
```

Supports:
- Foundry: `out/<FileName>.sol/<ContractName>.json`
- Hardhat: `artifacts/contracts/<Path>/<ContractName>.json`
- Truffle: `build/contracts/<ContractName>.json`

### Full Pipeline: Deploy and Register

Use `deploy_and_register` for the complete flow in one call:

```
deploy_and_register(
  contractName: "MyVRFConsumer",
  chainId: 11155111,
  projectPath: "C:\\code_crypto\\MyProject",
  sourcePath: "contracts/MyVRFConsumer.sol",
  vrfSubscriptionId: "12345",
  constructorArgsJson: "[12345]"
)
```

This will:
1. Compile the contract (auto-detecting Foundry/Hardhat/solc)
2. Deploy it on-chain using your active wallet
3. Register it as a consumer on VRF subscription 12345
4. Update the project's `chainlink.json` manifest with the deployed address

The `chainlink.json` manifest now tracks `sourcePath` and `bytecode` per contract:

```json
{
  "contracts": [{
    "name": "MyVRFConsumer",
    "address": "0x...",
    "needs": ["vrf"],
    "sourcePath": "contracts/MyVRFConsumer.sol",
    "bytecode": "0x..."
  }]
}
```

---

## Transaction Simulation

Dry-run contract calls without broadcasting to preview success/failure and gas costs:

- **`simulate_transaction`** — ABI-based simulation with decoded return values
- **`simulate_raw_transaction`** — Raw hex calldata simulation

Returns: `wouldSucceed`, `wouldRevert`, `revertReason`, `estimatedGas`, `gasCostNative`, `gasCostUsd`

---

## RPC Health Monitoring

Monitor the health and reliability of your RPC endpoints:

- **`get_rpc_health`** — Pings all configured endpoints, reports latency, block height, and circuit breaker state
- **`ping_rpc_endpoint`** — Ping a specific chain's RPC endpoint

The circuit breaker automatically opens after 5 consecutive failures (configurable) and enters half-open state after 30 seconds to allow a probe request.

---

## Bulk Operations

Perform batch operations across multiple chains:

- **`bulk_add_vrf_consumers`** / **`bulk_remove_vrf_consumers`** — Add/remove a consumer on multiple VRF subscriptions
- **`bulk_add_functions_consumers`** / **`bulk_remove_functions_consumers`** — Same for Functions
- **`bulk_fund_vrf_subscriptions`** / **`bulk_fund_functions_subscriptions`** — Fund multiple subscriptions in one call

---

## Export & Import

Transfer configuration between environments:

- **`export_subscriptions`** / **`import_subscriptions`** — VRF and Functions subscription data
- **`export_wallets`** / **`import_wallets`** — Wallet configurations
- **`export_networks`** / **`import_networks`** — Network configurations
- **`export_contracts`** — Saved contract ABIs

All exports produce JSON files that can be imported on another machine.

---

## Database Management

- **`backup_database`** — Creates a SQL Server backup file
- **`restore_database`** — Restores from a backup file
- **`get_database_info`** — Shows database size, table counts, and connection info

---

## Troubleshooting

**"Database initialization failed"**
- Ensure SQL Server (or LocalDB) is running
- Check your connection string in `appsettings.json`
- Verify your user has CREATE DATABASE permissions

**"No network configuration found for chain"**
- This means the in-memory network settings were not hydrated from the database
- Restart the application — networks are loaded from the database at startup
- If the Networks table is empty, delete the database and restart to trigger re-seeding

**"No networks loaded"**
- Networks are seeded on first startup. If the table is empty, restart the application
- Check your SQL connection is working

**"Contract call failed" / RPC errors**
- Verify the contract address is correct for the selected chain
- Ensure the ABI matches the deployed contract
- Check that your RPC endpoint is responding
- Free public RPCs may rate-limit or time out — consider using a paid provider (Alchemy, Infura)
- The built-in rate limiter (25 req/s, 10 concurrent per endpoint) prevents throttling but may need tuning for aggressive use

**"Transaction failed"**
- Ensure you have an active wallet with sufficient native token for gas
- Check the LINK balance if the operation requires LINK
- Verify the contract is not paused or restricted

**Functions request stays "Pending"**
- Functions requests are fulfilled asynchronously by the DON (Decentralized Oracle Network)
- Wait a few minutes and refresh the requests grid
- Check that the subscription has sufficient LINK balance

**MCP server won't connect to Claude Code**
- Ensure `.mcp.json` is in the working directory where Claude Code is launched (not a subdirectory)
- Verify the executable path in `.mcp.json` is correct
- Check that the McpHost builds successfully: `dotnet build src/ChainlinkToolkit.McpHost`
- Restart Claude Code after creating or modifying `.mcp.json`
- If the process locks DLLs during rebuild, kill the McpHost process first

**"Wallet not on the Functions allow list"**
- You need to accept the Chainlink Functions Terms of Service on each chain before creating subscriptions
- Visit https://functions.chain.link, connect your wallet, and accept the ToS for the desired chains

**MCP tools return generic "An error occurred" messages**
- Check stderr output for detailed exception information
- Common causes: RPC endpoint unreachable, missing required parameters, database connection issues
- Call `is_toolkit_ready` first to verify the toolkit has finished initializing

**Grid sorting not working**
- Sorting works on all grids by clicking column headers (ascending on first click, descending on second)
- If VRF/Functions grids don't sort, ensure you have data loaded first — sorting requires at least one row
