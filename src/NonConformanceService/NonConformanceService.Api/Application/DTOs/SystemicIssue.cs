using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Application.DTOs;

/// <summary>
/// Represents a systemic quality issue detected from recurring root causes.
/// Identifies patterns where the same root cause category appears multiple times
/// within a 30-day window, indicating a potential process or systemic problem.
/// </summary>
/// <param name="RootCauseCategory">The recurring root cause category.</param>
/// <param name="AffectedProductIds">IDs of products affected by this systemic issue.</param>
/// <param name="NcrIds">IDs of NCRs that share this root cause category.</param>
/// <param name="OccurrenceCount">Number of occurrences within the detection window.</param>
public record SystemicIssue(
    RootCauseCategory RootCauseCategory,
    Guid[] AffectedProductIds,
    Guid[] NcrIds,
    int OccurrenceCount
);
