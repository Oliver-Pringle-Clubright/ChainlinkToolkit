namespace ChainlinkToolkit.Core.Models;

public record FunctionsTemplate(
    int Id,
    string Name,
    string? Description,
    string SourceCode,
    string? DefaultArgs,
    string Language,
    DateTime CreatedAt,
    DateTime UpdatedAt);
