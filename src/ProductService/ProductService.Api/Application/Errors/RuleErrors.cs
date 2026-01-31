using ProductService.Api.Domain.Common;

namespace ProductService.Api.Application.Errors;

/// <summary>
/// Application-level errors for Rule use-cases (not found, etc.).
/// </summary>
public static class RuleErrors
{
    public static Error NoCurrentRule(Guid parameterId) => 
        Error.NotFound("Rule.NoCurrentRule", $"No current rule exists for parameter '{parameterId}'.");
    
    public static Error CurrentRuleNotFound(Guid ruleVersionId) => 
        Error.NotFound("Rule.CurrentRuleNotFound", $"Current rule version '{ruleVersionId}' was not found.");
}
