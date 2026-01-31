using NonConformanceService.Api.Application.Abstractions;
using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Features.Ncr;

public record CorrectiveActionRequest(string Description, CorrectiveActionType Type, string AssignedTo, DateTime? DueDate);
public record UpdateCorrectiveActionRequest(string? Description, string? AssignedTo, DateTime? DueDate);
public record StartCorrectiveActionRequest(string StartedBy);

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

public static class GetCorrectiveActions
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id) => Results.Ok(await svc.GetCorrectiveActionsAsync(id));
    }
}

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
