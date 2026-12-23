namespace Snip.Miller.Verbs.Contracts;

/// <summary>
/// mlr 6.24.0 stops the run from inside a verb, exit 1: while it constructs the verb (a regex that does not compile,
/// a template file that does not open), or on a record, when the output still in flight is lost.
/// </summary>
public sealed class VerbStoppedException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="VerbStoppedException"/> class.</summary>
    public VerbStoppedException()
        : this("mlr: stopped.\n")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="VerbStoppedException"/> class.</summary>
    /// <param name="standardErrorText">Exactly what mlr writes to standard error, with its final newline when it writes one.</param>
    public VerbStoppedException(string standardErrorText)
        : base(standardErrorText)
    {
        this.StandardErrorText = standardErrorText;
    }

    /// <summary>Initializes a new instance of the <see cref="VerbStoppedException"/> class.</summary>
    /// <param name="standardErrorText">Exactly what mlr writes to standard error, with its final newline when it writes one.</param>
    /// <param name="innerException">The error behind it.</param>
    public VerbStoppedException(string standardErrorText, Exception innerException)
        : base(standardErrorText, innerException)
    {
        this.StandardErrorText = standardErrorText;
    }

    /// <summary>Gets exactly what mlr writes to standard error.</summary>
    public string StandardErrorText { get; }
}
