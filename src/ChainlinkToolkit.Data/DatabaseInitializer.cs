using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data;

public class DatabaseInitializer
{
    private readonly SqlConnectionFactory _factory;

    public DatabaseInitializer(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        // First, ensure the database exists by connecting to master
        await EnsureDatabaseExistsAsync();

        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        var sql = @"
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Wallets')
CREATE TABLE Wallets (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Address NVARCHAR(42) NOT NULL,
    EncryptedPrivateKey NVARCHAR(MAX) NULL,
    IsActive BIT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Networks')
CREATE TABLE Networks (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    ChainId INT NOT NULL UNIQUE,
    RpcUrl NVARCHAR(500) NOT NULL,
    ConfigJson NVARCHAR(MAX) NULL,
    IsEnabled BIT NOT NULL DEFAULT 1
);

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Transactions')
CREATE TABLE Transactions (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TransactionHash NVARCHAR(66) NOT NULL,
    FromAddress NVARCHAR(42) NOT NULL,
    ToAddress NVARCHAR(42) NOT NULL,
    Value DECIMAL(38,18) NOT NULL DEFAULT 0,
    Method NVARCHAR(100) NULL,
    GasUsed BIGINT NOT NULL DEFAULT 0,
    Success BIT NOT NULL DEFAULT 1,
    ChainId INT NOT NULL,
    Timestamp DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'PriceFeedSnapshots')
CREATE TABLE PriceFeedSnapshots (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Pair NVARCHAR(50) NOT NULL,
    FeedAddress NVARCHAR(42) NOT NULL,
    Price DECIMAL(38,18) NOT NULL,
    RoundId BIGINT NOT NULL,
    ChainId INT NOT NULL,
    CapturedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'VrfSubscriptions')
CREATE TABLE VrfSubscriptions (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    SubscriptionId NVARCHAR(78) NOT NULL,
    Owner NVARCHAR(42) NOT NULL,
    LinkBalance DECIMAL(38,18) NOT NULL DEFAULT 0,
    ChainId INT NOT NULL,
    LastChecked DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    Email NVARCHAR(200) NULL,
    ProjectName NVARCHAR(200) NULL
);

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AutomationUpkeeps')
CREATE TABLE AutomationUpkeeps (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UpkeepId NVARCHAR(100) NOT NULL,
    Target NVARCHAR(42) NOT NULL,
    Balance DECIMAL(38,18) NOT NULL DEFAULT 0,
    Admin NVARCHAR(42) NOT NULL,
    Paused BIT NOT NULL DEFAULT 0,
    ChainId INT NOT NULL,
    LastChecked DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CcipMessages')
CREATE TABLE CcipMessages (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    MessageId NVARCHAR(66) NOT NULL,
    SourceChainId INT NOT NULL,
    DestChainId INT NOT NULL,
    Status NVARCHAR(50) NOT NULL,
    TransactionHash NVARCHAR(66) NULL,
    SentAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CompletedAt DATETIME2 NULL
);

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'FunctionsRequests')
CREATE TABLE FunctionsRequests (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    RequestId NVARCHAR(66) NOT NULL,
    SubscriptionId BIGINT NOT NULL,
    Source NVARCHAR(MAX) NULL,
    Status NVARCHAR(50) NOT NULL,
    Response NVARCHAR(MAX) NULL,
    ChainId INT NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Projects')
CREATE TABLE Projects (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Path NVARCHAR(500) NOT NULL,
    ProjectType NVARCHAR(50) NOT NULL,
    ChainlinkServices NVARCHAR(MAX) NULL,
    LastScanned DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AppConfig')
CREATE TABLE AppConfig (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    [Key] NVARCHAR(200) NOT NULL UNIQUE,
    Value NVARCHAR(MAX) NULL,
    UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'BlockCursors')
CREATE TABLE BlockCursors (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ChainId INT NOT NULL,
    ContractAddress NVARCHAR(42) NOT NULL,
    EventName NVARCHAR(100) NOT NULL,
    LastBlock BIGINT NOT NULL DEFAULT 0,
    UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Subscriptions')
CREATE TABLE Subscriptions (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    SubscriptionId BIGINT NOT NULL,
    Owner NVARCHAR(42) NOT NULL,
    LinkBalance DECIMAL(38,18) NOT NULL DEFAULT 0,
    ChainId INT NOT NULL,
    LastChecked DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Projects_VRFSubscriptions')
CREATE TABLE Projects_VRFSubscriptions (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ProjectId INT NOT NULL FOREIGN KEY REFERENCES Projects(Id),
    ChainId INT NOT NULL,
    Name NVARCHAR(200) NOT NULL,
    VRFSubscriptionId INT NULL FOREIGN KEY REFERENCES VrfSubscriptions(Id)
);

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Projects_ChainLinkSubscriptions')
CREATE TABLE Projects_ChainLinkSubscriptions (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ProjectId INT NOT NULL FOREIGN KEY REFERENCES Projects(Id),
    ChainId INT NOT NULL,
    Name NVARCHAR(200) NOT NULL,
    SubscriptionId INT NULL FOREIGN KEY REFERENCES Subscriptions(Id)
);

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'SavedContracts')
CREATE TABLE SavedContracts (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Address NVARCHAR(42) NOT NULL,
    ChainId INT NOT NULL,
    Abi NVARCHAR(MAX) NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'FunctionsTemplates')
CREATE TABLE FunctionsTemplates (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Description NVARCHAR(500) NULL,
    SourceCode NVARCHAR(MAX) NOT NULL,
    DefaultArgs NVARCHAR(MAX) NULL,
    Language NVARCHAR(50) NOT NULL DEFAULT 'JavaScript',
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

-- Migration: add WalletId column to Projects if it doesn't exist
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Projects') AND name = 'WalletId')
    ALTER TABLE Projects ADD WalletId INT NULL;

-- Migration: VRF V2.5 uses uint256 subscription IDs — widen SubscriptionId from BIGINT to NVARCHAR(78)
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('VrfSubscriptions') AND name = 'SubscriptionId' AND system_type_id = 127)
    ALTER TABLE VrfSubscriptions ALTER COLUMN SubscriptionId NVARCHAR(78) NOT NULL;

-- Migration: Replace unreliable Sepolia RPC with publicnode.com
UPDATE Networks SET RpcUrl = 'https://ethereum-sepolia-rpc.publicnode.com' WHERE ChainId = 11155111 AND RpcUrl = 'https://rpc.sepolia.org';

-- Migration: Update VRF Coordinator addresses from V2 to V2.5
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.VrfCoordinatorAddress', '0x9DdfaCa8183c41ad55329BdeeD9F6A8d53168B1B')
    WHERE ChainId = 11155111 AND JSON_VALUE(ConfigJson, '$.VrfCoordinatorAddress') = '0x8103B0A8A00be2DDC778e6e7eaa21791Cd364625';
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.VrfCoordinatorAddress', '0xD7f86b4b8Cae7D942340FF628F82735b7a20893a')
    WHERE ChainId = 1 AND JSON_VALUE(ConfigJson, '$.VrfCoordinatorAddress') = '0x271682DEB8C4E0901D1a1550aD2e64D568E69909';
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.VrfCoordinatorAddress', '0xE40895D055bccd2053dD0638C9695E326152b1A4')
    WHERE ChainId = 43114 AND JSON_VALUE(ConfigJson, '$.VrfCoordinatorAddress') = '0xd5D517aBE5cF79B7e95eC98dB0f0277788aFF634';
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.VrfCoordinatorAddress', '0x5C210eF41CD1a72de73bF76eC39637bB0d3d7BEE')
    WHERE ChainId = 43113 AND JSON_VALUE(ConfigJson, '$.VrfCoordinatorAddress') = '0x2eD832Ba664535e5886b75D64C46EB9a228C2610';

-- Migration: Add VRF V2.5 coordinator addresses for networks that were missing them
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.VrfCoordinatorAddress', '0x5CE8D5A2BC84beb22a398CCA51996F7930313D61')
    WHERE ChainId = 421614 AND JSON_VALUE(ConfigJson, '$.VrfCoordinatorAddress') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.VrfCoordinatorAddress', '0x3C0Ca683b403E37668AE3DC4FB62F4B29B6f7a3e')
    WHERE ChainId = 42161 AND JSON_VALUE(ConfigJson, '$.VrfCoordinatorAddress') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.VrfCoordinatorAddress', '0x343300b5d84D444B2ADc9116FEF1bED02BE49Cf2')
    WHERE ChainId = 80002 AND JSON_VALUE(ConfigJson, '$.VrfCoordinatorAddress') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.VrfCoordinatorAddress', '0xec0Ed46f36576541C75739E915ADbCb3DE24bD77')
    WHERE ChainId = 137 AND JSON_VALUE(ConfigJson, '$.VrfCoordinatorAddress') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.VrfCoordinatorAddress', '0x5C210eF41CD1a72de73bF76eC39637bB0d3d7BEE')
    WHERE ChainId = 84532 AND JSON_VALUE(ConfigJson, '$.VrfCoordinatorAddress') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.VrfCoordinatorAddress', '0xd5D517aBE5cF79B7e95eC98dB0f0277788aFF634')
    WHERE ChainId = 8453 AND JSON_VALUE(ConfigJson, '$.VrfCoordinatorAddress') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.VrfCoordinatorAddress', '0x02667f44a6a44E4BDddCF80e724512Ad3426B17d')
    WHERE ChainId = 11155420 AND JSON_VALUE(ConfigJson, '$.VrfCoordinatorAddress') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.VrfCoordinatorAddress', '0x5FE58960F730153eb5A84a47C51BD4E58302E1c8')
    WHERE ChainId = 10 AND JSON_VALUE(ConfigJson, '$.VrfCoordinatorAddress') IS NULL;

-- Migration: Add Email and ProjectName columns to VrfSubscriptions
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('VrfSubscriptions') AND name = 'Email')
    ALTER TABLE VrfSubscriptions ADD Email NVARCHAR(200) NULL;
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('VrfSubscriptions') AND name = 'ProjectName')
    ALTER TABLE VrfSubscriptions ADD ProjectName NVARCHAR(200) NULL;

-- Migration: Add FunctionsRouterAddress for all networks where NULL
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsRouterAddress', '0x234a5fb5Bd614a7AA2FfAB244D603abFA0Ac5C5C')
    WHERE ChainId = 421614 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsRouterAddress', '0x97083e831f8f0638855e2a515c90edcf158df238')
    WHERE ChainId = 42161 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsRouterAddress', '0xC22a79eBA640940ABB6dF0f7982cc119578E11De')
    WHERE ChainId = 80002 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsRouterAddress', '0xdc2AAF042Aeff2E68B3e8E33F19e4B9fA7C73F10')
    WHERE ChainId = 137 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsRouterAddress', '0xf9B8fc078197181C841c296C876945aaa425B278')
    WHERE ChainId = 84532 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsRouterAddress', '0xf9b8fc078197181c841c296c876945aaa425b278')
    WHERE ChainId = 8453 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsRouterAddress', '0xC17094E3A1348E5C7544D4fF8A36c28f2C6AAE28')
    WHERE ChainId = 11155420 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsRouterAddress', '0xaA8AaA682C9eF150C0C8E96a8D60945BCB21faad')
    WHERE ChainId = 10 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsRouterAddress', '0x9f82a6A0758517FD0AfA463820F586999AF314a0')
    WHERE ChainId = 43114 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NULL;

-- Migration: Fix Avalanche Fuji FunctionsRouterAddress (was wrong)
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsRouterAddress', '0xA9d587a00A31A52Ed70D6026794a8FC5E2F5dCb0')
    WHERE ChainId = 43113 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') = '0xA9d587a00A31A52Ed70D6026794a8FC5E2F5E789';

-- Migration: Add Email and ProjectName columns to Subscriptions (Functions)
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Subscriptions') AND name = 'Email')
    ALTER TABLE Subscriptions ADD Email NVARCHAR(200) NULL;
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Subscriptions') AND name = 'ProjectName')
    ALTER TABLE Subscriptions ADD ProjectName NVARCHAR(200) NULL;

-- Migration: Add FunctionsDonId to existing networks
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsDonId', 'fun-ethereum-sepolia-1')
    WHERE ChainId = 11155111 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NOT NULL AND JSON_VALUE(ConfigJson, '$.FunctionsDonId') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsDonId', 'fun-polygon-amoy-1')
    WHERE ChainId = 80002 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NOT NULL AND JSON_VALUE(ConfigJson, '$.FunctionsDonId') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsDonId', 'fun-avalanche-fuji-1')
    WHERE ChainId = 43113 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NOT NULL AND JSON_VALUE(ConfigJson, '$.FunctionsDonId') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsDonId', 'fun-arbitrum-sepolia-1')
    WHERE ChainId = 421614 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NOT NULL AND JSON_VALUE(ConfigJson, '$.FunctionsDonId') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsDonId', 'fun-base-sepolia-1')
    WHERE ChainId = 84532 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NOT NULL AND JSON_VALUE(ConfigJson, '$.FunctionsDonId') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsDonId', 'fun-optimism-sepolia-1')
    WHERE ChainId = 11155420 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NOT NULL AND JSON_VALUE(ConfigJson, '$.FunctionsDonId') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsDonId', 'fun-ethereum-mainnet-1')
    WHERE ChainId = 1 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NOT NULL AND JSON_VALUE(ConfigJson, '$.FunctionsDonId') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsDonId', 'fun-polygon-mainnet-1')
    WHERE ChainId = 137 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NOT NULL AND JSON_VALUE(ConfigJson, '$.FunctionsDonId') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsDonId', 'fun-avalanche-mainnet-1')
    WHERE ChainId = 43114 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NOT NULL AND JSON_VALUE(ConfigJson, '$.FunctionsDonId') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsDonId', 'fun-arbitrum-mainnet-1')
    WHERE ChainId = 42161 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NOT NULL AND JSON_VALUE(ConfigJson, '$.FunctionsDonId') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsDonId', 'fun-base-mainnet-1')
    WHERE ChainId = 8453 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NOT NULL AND JSON_VALUE(ConfigJson, '$.FunctionsDonId') IS NULL;
UPDATE Networks SET ConfigJson = JSON_MODIFY(ConfigJson, '$.FunctionsDonId', 'fun-optimism-mainnet-1')
    WHERE ChainId = 10 AND JSON_VALUE(ConfigJson, '$.FunctionsRouterAddress') IS NOT NULL AND JSON_VALUE(ConfigJson, '$.FunctionsDonId') IS NULL;

-- Unique constraints to prevent duplicate subscriptions per chain
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_VrfSubscriptions_SubId_ChainId' AND object_id = OBJECT_ID('VrfSubscriptions'))
    CREATE UNIQUE NONCLUSTERED INDEX UQ_VrfSubscriptions_SubId_ChainId ON VrfSubscriptions(SubscriptionId, ChainId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_Subscriptions_SubId_ChainId' AND object_id = OBJECT_ID('Subscriptions'))
    CREATE UNIQUE NONCLUSTERED INDEX UQ_Subscriptions_SubId_ChainId ON Subscriptions(SubscriptionId, ChainId);

-- Performance indexes for frequently filtered columns
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Transactions_ChainId' AND object_id = OBJECT_ID('Transactions'))
    CREATE NONCLUSTERED INDEX IX_Transactions_ChainId ON Transactions(ChainId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_VrfSubscriptions_ChainId' AND object_id = OBJECT_ID('VrfSubscriptions'))
    CREATE NONCLUSTERED INDEX IX_VrfSubscriptions_ChainId ON VrfSubscriptions(ChainId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Subscriptions_ChainId' AND object_id = OBJECT_ID('Subscriptions'))
    CREATE NONCLUSTERED INDEX IX_Subscriptions_ChainId ON Subscriptions(ChainId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AutomationUpkeeps_ChainId' AND object_id = OBJECT_ID('AutomationUpkeeps'))
    CREATE NONCLUSTERED INDEX IX_AutomationUpkeeps_ChainId ON AutomationUpkeeps(ChainId);

-- VrfRequests table (Feature 2: Request History)
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'VrfRequests')
CREATE TABLE VrfRequests (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    RequestId NVARCHAR(66) NOT NULL,
    SubscriptionId NVARCHAR(100) NOT NULL,
    ChainId INT NOT NULL,
    Status NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    NumWords INT NOT NULL DEFAULT 1,
    KeyHash NVARCHAR(66) NULL,
    TxHash NVARCHAR(66) NULL,
    RequestedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    FulfilledAt DATETIME2 NULL,
    FulfillmentTxHash NVARCHAR(66) NULL,
    ErrorMessage NVARCHAR(MAX) NULL
);

-- UpkeepExecutions table (Feature 11: Upkeep Analytics)
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'UpkeepExecutions')
CREATE TABLE UpkeepExecutions (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UpkeepId NVARCHAR(100) NOT NULL,
    ChainId INT NOT NULL,
    TxHash NVARCHAR(66) NOT NULL,
    BlockNumber BIGINT NOT NULL,
    GasUsed BIGINT NOT NULL,
    Success BIT NOT NULL,
    FailureReason NVARCHAR(MAX) NULL,
    ExecutedAt DATETIME2 NOT NULL
);

-- Indexes for new tables
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_VrfRequests_RequestId_ChainId')
    CREATE INDEX IX_VrfRequests_RequestId_ChainId ON VrfRequests(RequestId, ChainId);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_VrfRequests_SubscriptionId_ChainId')
    CREATE INDEX IX_VrfRequests_SubscriptionId_ChainId ON VrfRequests(SubscriptionId, ChainId);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_UpkeepExecutions_UpkeepId_ChainId')
    CREATE INDEX IX_UpkeepExecutions_UpkeepId_ChainId ON UpkeepExecutions(UpkeepId, ChainId);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_UpkeepExecutions_TxHash_ChainId')
    CREATE UNIQUE INDEX IX_UpkeepExecutions_TxHash_ChainId ON UpkeepExecutions(TxHash, ChainId);
";

        using var cmd = _factory.CreateCommand(conn, sql);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task EnsureDatabaseExistsAsync()
    {
        var connString = _factory.ConnectionString;
        var builder = new SqlConnectionStringBuilder(connString);
        var dbName = builder.InitialCatalog;
        builder.InitialCatalog = "master";

        using var masterConn = new SqlConnection(builder.ConnectionString);
        await masterConn.OpenAsync();

        var checkSql = $"IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = @db) CREATE DATABASE [{dbName}]";
        using var cmd = new SqlCommand(checkSql, masterConn);
        cmd.CommandTimeout = _factory.DefaultCommandTimeout;
        cmd.Parameters.AddWithValue("@db", dbName);
        await cmd.ExecuteNonQueryAsync();
    }
}
