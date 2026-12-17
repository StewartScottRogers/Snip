namespace Snip.Miller.Dsl.Functions;

/// <summary>The result of looking a function call up in <see cref="MillerFunctionRegistry"/>.</summary>
public sealed class MillerFunctionResolution
{
    private MillerFunctionResolution(MillerFunctionResolutionOutcome outcome, MillerFunctionDescriptor? descriptor, MillerFunction? implementation, string? message)
    {
        this.Outcome = outcome;
        this.Descriptor = descriptor;
        this.Implementation = implementation;
        this.Message = message;
    }

    /// <summary>Gets what the lookup found.</summary>
    public MillerFunctionResolutionOutcome Outcome { get; }

    /// <summary>Gets the function's row in the name table, or <see langword="null"/> for an unknown name.</summary>
    public MillerFunctionDescriptor? Descriptor { get; }

    /// <summary>Gets the implementation when <see cref="Outcome"/> is <see cref="MillerFunctionResolutionOutcome.Resolved"/>.</summary>
    public MillerFunction? Implementation { get; }

    /// <summary>Gets the message to write to standard error, without a trailing newline, for every outcome but a resolved one.</summary>
    public string? Message { get; }

    internal static MillerFunctionResolution Resolved(MillerFunctionDescriptor descriptor, MillerFunction implementation) =>
        new(MillerFunctionResolutionOutcome.Resolved, descriptor, implementation, null);

    internal static MillerFunctionResolution UnknownName(string name) =>
        new(MillerFunctionResolutionOutcome.UnknownName, null, null, $"mlr: function name not found: {name}");

    internal static MillerFunctionResolution WrongArgumentCount(MillerFunctionDescriptor descriptor, string message) =>
        new(MillerFunctionResolutionOutcome.WrongArgumentCount, descriptor, null, message);

    internal static MillerFunctionResolution NotYetPorted(MillerFunctionDescriptor descriptor) =>
        new(MillerFunctionResolutionOutcome.NotYetPorted, descriptor, null, $"snip data: function {descriptor.Name} not yet ported from Miller.");
}
