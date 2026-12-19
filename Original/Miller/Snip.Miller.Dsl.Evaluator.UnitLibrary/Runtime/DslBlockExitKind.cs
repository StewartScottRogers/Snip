namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>How a statement leaves its block early.</summary>
internal enum DslBlockExitKind
{
    /// <summary>A <c>break</c>: leaves the innermost loop.</summary>
    Break,

    /// <summary>A <c>continue</c>: goes on with the innermost loop's next pass.</summary>
    Continue,

    /// <summary>A <c>return</c> without a value, from a subroutine.</summary>
    ReturnVoid,

    /// <summary>A <c>return</c> with a value, from a function.</summary>
    ReturnValue,
}
