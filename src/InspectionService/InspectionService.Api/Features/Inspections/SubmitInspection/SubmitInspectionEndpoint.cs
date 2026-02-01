using Microsoft.AspNetCore.Mvc;

namespace InspectionService.Api.Features.Inspections.SubmitInspection;

public static class SubmitInspectionEndpoint
{
    public static async Task<IResult> Handle(
        [FromBody] Request request,
        Handler handler)
    {
        return await handler.HandleAsync(request);
    }
}
