using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Application.DTOs;

public class SystemicIssue
{
    public RootCauseCategory RootCauseCategory { get; set; }
    public Guid[] AffectedProductIds { get; set; } = Array.Empty<Guid>();
    public Guid[] NcrIds { get; set; } = Array.Empty<Guid>();
    public int OccurrenceCount { get; set; }
}

