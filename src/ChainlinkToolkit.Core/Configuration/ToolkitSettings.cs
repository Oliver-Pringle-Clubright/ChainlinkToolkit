namespace ChainlinkToolkit.Core.Configuration;

public class ToolkitSettings
{
    public string SqlConnectionString { get; set; } = @"Server=(localdb)\MSSQLLocalDB;Database=ChainlinkToolkit;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;";
    public McpSettings Mcp { get; set; } = new();
    public Dictionary<string, NetworkConfig> Networks { get; set; } = new();
    public string DefaultNetwork { get; set; } = "Ethereum Sepolia";
    public string ProjectScanRoot { get; set; } = @"C:\code_crypto\";
    public int MaxConcurrentRpcCalls { get; set; } = 10;
    public int TransactionTimeoutSeconds { get; set; } = 120;
    public int SqlCommandTimeoutSeconds { get; set; } = 30;
    public int SqlConnectTimeoutSeconds { get; set; } = 15;
    public string NetworkPluginDirectory { get; set; } = "networks";
    public RateLimitSettings RateLimit { get; set; } = new();
}

public class McpSettings
{
    public bool Enabled { get; set; } = true;
    public string ServerName { get; set; } = "chainlink-toolkit";
    public string ServerVersion { get; set; } = "1.0.0";
}

public class RateLimitSettings
{
    public int MaxRequestsPerSecond { get; set; } = 25;
    public int MaxConcurrentPerEndpoint { get; set; } = 10;
    public int MaxRetries { get; set; } = 3;
    public int RetryBaseDelayMs { get; set; } = 1000;
    public int CircuitBreakerThreshold { get; set; } = 5;
    public int CircuitBreakerDurationMs { get; set; } = 30000;
}
