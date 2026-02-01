using ProductService.Api.Domain.Common;

namespace ProductService.Api.Domain.Errors;

public static class RuleErrors
{
    public static readonly Error NoRuleExists =
        Error.NotFound("Rule.NoRuleExists", "No quality rule exists for this parameter.");

    public static readonly Error RuleAlreadyExists =
        Error.Conflict("Rule.RuleAlreadyExists", "A quality rule already exists for this parameter. Use update instead.");

    public static readonly Error UnsupportedRuleType =
        Error.Validation("Rule.UnsupportedRuleType", "Unsupported RuleType.");

    // Range rule errors
    public static readonly Error RangeRequiresMinMax =
        Error.Validation("Rule.RangeRequiresMinMax", "Range rule requires MinValue and MaxValue.");

    public static readonly Error MinCannotBeGreaterThanMax =
        Error.Validation("Rule.MinCannotBeGreaterThanMax", "MinValue cannot be greater than MaxValue.");

    // Exact rule errors
    public static readonly Error ExactRequiresExpectedValue =
        Error.Validation("Rule.ExactRequiresExpectedValue", "Exact rule requires ExpectedValue.");

    // Minimum rule errors
    public static readonly Error MinimumRequiresMinValue =
        Error.Validation("Rule.MinimumRequiresMinValue", "Minimum rule requires MinValue.");

    // Maximum rule errors
    public static readonly Error MaximumRequiresMaxValue =
        Error.Validation("Rule.MaximumRequiresMaxValue", "Maximum rule requires MaxValue.");

    // Tolerance rule errors
    public static readonly Error ToleranceRequiresExpectedAndTolerance =
        Error.Validation("Rule.ToleranceRequiresExpectedAndTolerance", "Tolerance rule requires ExpectedValue and Tolerance.");

    public static readonly Error ToleranceCannotBeNegative =
        Error.Validation("Rule.ToleranceCannotBeNegative", "Tolerance cannot be negative.");

    public static Error VersionNotFound(Guid ruleVersionId) =>
        Error.NotFound("Rule.VersionNotFound", $"Rule version '{ruleVersionId}' was not found.");

    public static Error NoCurrentRule(Guid parameterId) =>
        Error.NotFound("Rule.NoCurrentRule", $"No current rule exists for parameter '{parameterId}'.");

    public static Error CurrentRuleNotFound(Guid ruleVersionId) =>
        Error.NotFound("Rule.CurrentRuleNotFound", $"Current rule version '{ruleVersionId}' was not found.");
}
