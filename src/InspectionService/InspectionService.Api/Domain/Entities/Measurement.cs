namespace InspectionService.Api.Domain.Entities;

public class Measurement
{
    public Guid Id { get; set; }

    public Guid InspectionId { get; set; }

    public Guid ParameterId { get; set; }

    public string ParameterName { get; set; } = null!;

    public string MeasuredValue { get; set; } = null!;

    public bool? Passed { get; set; }

    public string? DeviationNote { get; set; }

    public Inspection Inspection { get; set; } = null!;
}
