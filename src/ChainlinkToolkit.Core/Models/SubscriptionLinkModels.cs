namespace ChainlinkToolkit.Core.Models;

public record ProjectVrfSubscriptionLink(
    int Id,
    int ProjectId,
    int ChainId,
    string Name,
    int? VrfSubscriptionId);

public record ProjectFunctionsSubscriptionLink(
    int Id,
    int ProjectId,
    int ChainId,
    string Name,
    int? SubscriptionId);
