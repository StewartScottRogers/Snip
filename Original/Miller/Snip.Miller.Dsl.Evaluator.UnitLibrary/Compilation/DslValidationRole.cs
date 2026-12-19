namespace Snip.Miller.Dsl.Evaluator.Compilation;

/// <summary>What a node is used as, for the validator's check of what may be assigned to or unset.</summary>
internal enum DslValidationRole
{
    /// <summary>Anything but an assignment's target or an unset's operand.</summary>
    Statement,

    /// <summary>The left-hand side of <c>=</c> or a compound assignment.</summary>
    AssignmentTarget,

    /// <summary>An operand of <c>unset</c>.</summary>
    UnsetTarget,
}
