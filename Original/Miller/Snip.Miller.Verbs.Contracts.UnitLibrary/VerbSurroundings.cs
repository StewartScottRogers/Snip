namespace Snip.Miller.Verbs.Contracts;

/// <summary>Everything a verb may reach beyond its records and its own flags. The wiring makes one for each verb it constructs.</summary>
public sealed class VerbSurroundings
{
    /// <summary>
    /// Gets how a verb finds one of the DSL's built-in functions or operators (<c>sub</c>, <c>+</c>, <c>&lt;</c>) by its
    /// name and the number of arguments it will pass, so that a verb and the function it stands for cannot differ.
    /// Find it once, in the construct step; a name or count Miller does not have throws <see cref="ArgumentException"/>.
    /// </summary>
    public required Func<string, int, VerbBuiltInFunction> FindFunction { get; init; }

    /// <summary>Gets the run's random numbers, which <c>--seed</c> decides.</summary>
    public required IVerbRandomDraws RandomDraws { get; init; }

    /// <summary>Gets how a verb reads a text file one of its flags names, by its path.</summary>
    public required Func<string, VerbTextFile> ReadTextFile { get; init; }

    /// <summary>Gets standard error, for a warning after which the run goes on; an error that ends it is a <see cref="VerbStoppedException"/>.</summary>
    public required TextWriter StandardError { get; init; }

    /// <summary>Gets the field names <c>unflatten</c> has warned about. mlr warns about each once a run, so the run shares one set with its auto-unflatten.</summary>
    public ISet<string> WarnedUnflattenNames { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>Gets the separator that joins the names of flattened fields (<c>--flatsep</c>).</summary>
    public required string FlattenSeparator { get; init; }

    /// <summary>Gets how text becomes a typed value, as Miller infers field values, <c>-O</c> among the main flags included.</summary>
    public required Func<string, MillerValue> InferType { get; init; }
}
