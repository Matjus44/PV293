using Shared.Contracts.Enums;

namespace Shared.Contracts.Events;

// Base interface for all events
public interface IEvent
{
    Guid EventId { get; }
    DateTime Timestamp { get; }
}

// Product Service Events

public record ProductCreated : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid ProductId { get; init; }
    public required string Name { get; init; }
    public required string Code { get; init; }
    public string? Description { get; init; }
}

public record ProductUpdated : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid ProductId { get; init; }
    public required string Name { get; init; }
    public required string Code { get; init; }
    public string? Description { get; init; }
}

public record ProductDeleted : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid ProductId { get; init; }
}

public record ParameterAdded : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid ProductId { get; init; }
    public required Guid ParameterId { get; init; }
    public required string Name { get; init; }
    public required string Unit { get; init; }
    public required DataType DataType { get; init; }
}

public record QualityRuleCreated : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid ProductId { get; init; }
    public required Guid ParameterId { get; init; }
    public required Guid RuleVersionId { get; init; }
    public required int Version { get; init; }
    public required RuleType RuleType { get; init; }
    public decimal? MinValue { get; init; }
    public decimal? MaxValue { get; init; }
    public decimal? ExpectedValue { get; init; }
    public decimal? Tolerance { get; init; }
    public string[]? AllowedValues { get; init; }
}

public record QualityRuleUpdated : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid ProductId { get; init; }
    public required Guid ParameterId { get; init; }
    public required Guid RuleVersionId { get; init; }
    public required int Version { get; init; }
    public required RuleType RuleType { get; init; }
    public decimal? MinValue { get; init; }
    public decimal? MaxValue { get; init; }
    public decimal? ExpectedValue { get; init; }
    public decimal? Tolerance { get; init; }
    public string[]? AllowedValues { get; init; }
}

public record QualityRuleDeleted : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    public required Guid ProductId { get; init; }
    public required Guid ParameterId { get; init; }

    public required Guid DeletedRuleVersionId { get; init; }
    public required int DeletedVersion { get; init; }

    public Guid? NewCurrentRuleVersionId { get; init; }
}

// Add ProductScraped event to complete Scrap disposition flow
public record ProductScraped : IEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public required Guid ProductId { get; init; }
    // Optional link back to originating NCR to help correlate
    public Guid? NcrId { get; init; }
}
