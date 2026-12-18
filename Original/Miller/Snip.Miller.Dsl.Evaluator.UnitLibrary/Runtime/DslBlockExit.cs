namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// How a statement leaves its block early (Go's <c>BlockExitPayload</c>): <c>break</c>,
/// <c>continue</c>, or <c>return</c> with or without a value.
/// </summary>
internal sealed class DslBlockExit
{
    private DslBlockExit(DslBlockExitKind kind, MillerValue? returnValue)
    {
        this.Kind = kind;
        this.ReturnValue = returnValue;
    }

    /// <summary>Gets the exit of a <c>break</c>.</summary>
    public static DslBlockExit Break { get; } = new(DslBlockExitKind.Break, null);

    /// <summary>Gets the exit of a <c>continue</c>.</summary>
    public static DslBlockExit Continue { get; } = new(DslBlockExitKind.Continue, null);

    /// <summary>Gets the exit of a <c>return</c> without a value.</summary>
    public static DslBlockExit ReturnVoid { get; } = new(DslBlockExitKind.ReturnVoid, null);

    /// <summary>Gets how the block is left.</summary>
    public DslBlockExitKind Kind { get; }

    /// <summary>Gets the returned value, for <see cref="DslBlockExitKind.ReturnValue"/>.</summary>
    public MillerValue? ReturnValue { get; }

    /// <summary>Gets a value indicating whether this exit is a <c>return</c>, which leaves every loop it is in.</summary>
    public bool IsReturn => this.Kind is DslBlockExitKind.ReturnVoid or DslBlockExitKind.ReturnValue;

    /// <summary>Makes the exit of a <c>return</c> with a value.</summary>
    /// <param name="value">The value, already copied.</param>
    /// <returns>The exit.</returns>
    public static DslBlockExit Return(MillerValue value) => new(DslBlockExitKind.ReturnValue, value);
}
