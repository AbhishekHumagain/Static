namespace Static.Application.Backoffice.Dashboard.Dtos;

/// <summary>
/// Authentication activity derived from <see cref="Static.Domain.Entities.UserLoginAttempt"/>.
/// </summary>
public sealed record LoginStatsDto(
    int TotalAttempts,
    int Successful,
    int Failed,
    int Last24Hours,
    int Last7Days);
