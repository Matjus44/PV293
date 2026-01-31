using NonConformanceService.Api.Application.Abstractions;
using Shared.Contracts.Enums;

namespace NonConformanceService.Api.Features.Ncr;

/// <summary>
/// Endpoint for verifying requests
/// </summary>
public static class RequestVerification
{
    /// <summary>
    /// RequestVerificationRequest record
    /// </summary>
    /// <param name="Reason">The reason for the verification request</param>
    public record RequestVerificationRequest(string Reason);

    /// <summary>
    /// Endpoint for handling request verification
    /// </summary>
    public static class Endpoint
    {
        /// <summary>
        /// Handle method for request verification
        /// </summary>
        public static readonly Delegate Handle = async (INcrService svc, Guid id, RequestVerificationRequest req) =>
        {
            await svc.RequestVerificationAsync(id, req.Reason);
            return Results.NoContent();
        };
    }
}

/// <summary>
/// Endpoint for closing non-conformance reports
/// </summary>
public static class CloseNcr
{
    /// <summary>
    /// CloseRequest record
    /// </summary>
    /// <param name="Disposition">The disposition of the close request</param>
    /// <param name="ClosedBy">The person who closed the request</param>
    public record CloseRequest(Disposition Disposition, string ClosedBy);

    /// <summary>
    /// Endpoint for handling close requests
    /// </summary>
    public static class Endpoint
    {
        /// <summary>
        /// Handle method for close requests
        /// </summary>
        public static readonly Delegate Handle = async (INcrService svc, Guid id, CloseRequest req) =>
        {
            await svc.CloseAsync(id, req.Disposition, req.ClosedBy);
            return Results.NoContent();
        };
    }
}

/// <summary>
/// Endpoint for retrieving systemic issues
/// </summary>
public static class GetSystemicIssues
{
    /// <summary>
    /// Endpoint for handling systemic issue retrieval
    /// </summary>
    public static class Endpoint
    {
        /// <summary>
        /// Handle method for retrieving systemic issues
        /// </summary>
        public static readonly Delegate Handle = async (INcrService svc) => Results.Ok(await svc.GetSystemicIssuesAsync());
    }
}
