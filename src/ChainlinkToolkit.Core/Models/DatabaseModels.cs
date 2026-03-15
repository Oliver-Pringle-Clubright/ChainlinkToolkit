namespace ChainlinkToolkit.Core.Models;

public record DatabaseInfo(
    string DatabaseName,
    long SizeBytes,
    int TableCount,
    DateTime? LastBackupDate,
    Dictionary<string, int> TableRowCounts);

public record BackupResult(
    bool Success,
    string? BackupPath,
    long FileSizeBytes,
    DateTime BackupDate,
    string? Error);
