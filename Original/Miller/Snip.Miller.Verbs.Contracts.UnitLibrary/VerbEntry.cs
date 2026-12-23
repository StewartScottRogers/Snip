namespace Snip.Miller.Verbs.Contracts;

/// <summary>One verb as its family's catalogue lists it: all the wiring needs to reach it from <c>snip data</c>, its help and its chain.</summary>
/// <param name="Name">The verb's name on mlr's command line, such as <c>sec2gmtdate</c>.</param>
/// <param name="Usage">What <c>mlr {verb} --help</c> prints, measured from mlr 6.24.0, final newline included.</param>
/// <param name="Parse">
/// Reads the verb's flags: given the whole argument list and the index of the verb's name, it says where the command
/// line goes on. It runs twice, as mlr's parse does, so it must only read.
/// </param>
public sealed record VerbEntry(string Name, string Usage, Func<IReadOnlyList<string>, int, VerbParseResult> Parse)
{
    /// <summary>Gets a value indicating whether, as the first verb of the chain, this one makes mlr read no input and open no file (<c>seqgen</c>).</summary>
    public bool IgnoresInput { get; init; }
}
