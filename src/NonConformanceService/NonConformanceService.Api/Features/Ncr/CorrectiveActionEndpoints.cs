using NonConformanceService.Api.Application.Abstractions;
using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Features.Ncr;

/// <summary>Request to add a corrective action to an NCR.</summary>
public record CorrectiveActionRequest(string Description, CorrectiveActionType Type, string AssignedTo, DateTime? DueDate);

/// <summary>Request to update a corrective action.</summary>
public record UpdateCorrectiveActionRequest(string? Description, string? AssignedTo, DateTime? DueDate);

/// <summary>Request to start work on a corrective action.</summary>
public record StartCorrectiveActionRequest(string StartedBy);

/// <summary>Endpoint for adding a corrective action to an NCR.</summary>
public static class AddCorrectiveAction
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, CorrectiveActionRequest req) =>
        {
            var actionId = await svc.AddCorrectiveActionAsync(id, req.Description, req.Type, req.AssignedTo, req.DueDate);
            return Results.Created($"/api/ncr/{id}/corrective-action/{actionId}", new { actionId });
        };
    }
}

/// <summary>Endpoint for retrieving all corrective actions for an NCR.</summary>
public static class GetCorrectiveActions
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id) => Results.Ok(await svc.GetCorrectiveActionsAsync(id));
    }
}

/// <summary>Endpoint for marking a corrective action as implemented.</summary>
public static class ImplementCorrectiveAction
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, Guid actionId) =>
        {
            await svc.ImplementCorrectiveActionAsync(id, actionId);
            return Results.NoContent();
        };
    }
}

/// <summary>Endpoint for updating a corrective action's details.</summary>
public static class UpdateCorrectiveAction
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, Guid actionId, UpdateCorrectiveActionRequest req) =>
        {
            await svc.UpdateCorrectiveActionAsync(id, actionId, req.Description, req.AssignedTo, req.DueDate);
            return Results.NoContent();
        };
    }
}

/// <summary>Endpoint for starting work on a corrective action.</summary>
public static class StartCorrectiveAction
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, Guid actionId, StartCorrectiveActionRequest req) =>
        {
            await svc.StartCorrectiveActionAsync(id, actionId, req.StartedBy);
            return Results.NoContent();
        };
    }
}
