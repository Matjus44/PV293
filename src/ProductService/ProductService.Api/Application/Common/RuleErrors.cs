using ProductService.Api.Domain.Common;

namespace ProductService.Api.Application.Common;

/// <summary>
/// Defines domain-specific errors for Rules.
/// </summary>
public static class RuleErrors
{
    public static Error NotFound(Guid ruleVersionId) => 
        Error.NotFound("Rule", ruleVersionId);
    
    public static Error NoCurrentRule(Guid parameterId) => 
        Error.NotFound($"No current quality rule exists for parameter '{parameterId}'.");
    
    public static Error CurrentRuleNotFound(Guid currentRuleId) => 
        Error.NotFound($"Current rule version '{currentRuleId}' was not found.");
    
    public static Error InvalidRuleType() => 
        Error.Validation("Invalid rule type specified.");
}
