using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>What mlr's main flags decide for a verb as it is constructed.</summary>
public sealed record VerbConstructionOptions
{
    /// <summary>Gets the options with every main flag at its default.</summary>
    public static VerbConstructionOptions Default { get; } = new();

    /// <summary>
    /// Gets how text from the command line becomes a typed value (<c>fill-empty -v</c>): Miller's
    /// inference by default, in which <c>true</c> and <c>false</c> are booleans; <c>-S</c>, <c>-A</c> and <c>-O</c> among the main flags change it.
    /// </summary>
    public Func<string, MillerValue> InferType { get; init; } = text => MillerValue.InferBooleanOr(text, MillerValue.InferFromText);
}
