// Add feature endpoints for NonConformanceService - use same pattern as other services
using NonConformanceService.Api.Domain.Services;
using Microsoft.AspNetCore.Http;
using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Features;

// Request DTOs
public record CreateNcrRequest(Guid InspectionId, Guid ProductId, string? Notes);
public record AssignRequest(string AssignedTo);
public record RootCauseRequest(string RootCause, RootCauseCategory RootCauseCategory);
public record DispositionRequest(Disposition Disposition);
public record ApproveRequest(string ApprovedBy);
public record CorrectiveActionRequest(string Description, CorrectiveActionType Type, string AssignedTo, DateTime? DueDate);
public record UpdateCorrectiveActionRequest(string? Description, string? AssignedTo, DateTime? DueDate);
public record RequestVerificationRequest(string Reason);
public record CloseRequest(Disposition Disposition, string ClosedBy);

// Create
public static class CreateNcr
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, CreateNcrRequest req) =>
        {
            var id = await svc.CreateAsync(req.InspectionId, req.ProductId, req.Notes);
            return Results.Created($"/api/ncr/{id}", new { id });
        };
    }
}

// Get all
public static class GetNcrs
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc) => Results.Ok(await svc.GetAllAsync());
    }
}

public static class GetOpenNcrs
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc) => Results.Ok(await svc.GetOpenAsync());
    }
}

public static class GetNcrById
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id) =>
        {
            var ncr = await svc.GetByIdAsync(id);
            return ncr is null ? Results.NotFound() : Results.Ok(ncr);
        };
    }
}

public static class AssignNcr
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, AssignRequest req) =>
        {
            await svc.AssignAsync(id, req.AssignedTo);
            return Results.NoContent();
        };
    }
}

public static class RootCause
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, RootCauseRequest req) =>
        {
            await svc.RecordRootCauseAsync(id, req.RootCause, req.RootCauseCategory);
            return Results.NoContent();
        };
    }
}

public static class DecideDisposition
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, DispositionRequest req) =>
        {
            await svc.DecideDispositionAsync(id, req.Disposition);
            return Results.NoContent();
        };
    }
}

public static class ApproveDisposition
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, ApproveRequest req) =>
        {
            await svc.ApproveDispositionAsync(id, req.ApprovedBy);
            return Results.NoContent();
        };
    }
}

public static class AddCorrectiveAction
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, CorrectiveActionRequest req) =>
        {
            var actionId = await svc.AddCorrectiveActionAsync(id, req.Description, req.Type, req.AssignedTo, req.DueDate);
            return Results.Created($"/api/ncr/{id}", new { actionId });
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

public static class RequestVerification
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, RequestVerificationRequest req) =>
        {
            await svc.RequestVerificationAsync(id, req.Reason);
            return Results.NoContent();
        };
    }
}

public static class CloseNcr
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc, Guid id, CloseRequest req) =>
        {
            await svc.CloseAsync(id, req.Disposition, req.ClosedBy);
            return Results.NoContent();
        };
    }
}

public static class GetSystemicIssues
{
    public static class Endpoint
    {
        public static readonly Delegate Handle = async (INcrService svc) => Results.Ok(await svc.GetSystemicIssuesAsync());
    }
}

