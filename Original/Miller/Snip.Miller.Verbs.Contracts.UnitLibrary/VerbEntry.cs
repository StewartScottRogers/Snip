namespace Snip.Miller.Verbs.Contracts;

/// <summary>One verb as its family's catalogue lists it: all the wiring needs to reach it from <c>snip data</c>, its help and its chain.</summary>
/// <param name="Name">The verb's name on mlr's command line, such as <c>sec2gmtdate</c>.</param>
/// <param name="Usage">What <c>mlr {verb} --help</c> prints, measured from mlr 6.24.0, final newline included.</param>
/// <param name="Parse">
/// Reads the verb's flags: given the whole argument list and the index of the verb's name, it says where the command
/// line goes on. It runs twice, as mlr's parse does, so it must only read. It also gets how to open a file one of its flags
/// names, which mlr too reads while it parses, both times. What cannot be opened or read throws an <see cref="IOException"/>
/// with Go's message (<c>open x: no such file or directory</c>); the verb closes the file.
/// </param>
public sealed record VerbEntry(string Name, string Usage, Func<IReadOnlyList<string>, int, Func<string, Stream>, VerbParseResult> Parse)
{
    /// <summary>Makes the entry of a verb whose flags name no file.</summary>
    /// <param name="name">The verb's name.</param>
    /// <param name="usage">What <c>mlr {verb} --help</c> prints.</param>
    /// <param name="parse">Reads the verb's flags, given the argument list and the index of the verb's name.</param>
    public VerbEntry(string name, string usage, Func<IReadOnlyList<string>, int, VerbParseResult> parse)
        : this(name, usage, (arguments, verbIndex, _) => parse(arguments, verbIndex))
    {
    }

    /// <summary>Gets a value indicating whether, as the first verb of the chain, this one makes mlr read no input and open no file (<c>seqgen</c>).</summary>
    public bool IgnoresInput { get; init; }

    /// <summary>
    /// Gets a value indicating whether this verb, wherever it is in the chain, makes mlr's CSV and TSV readers pass over a line
    /// that is not as long as the header when all its fields are empty (<c>skip-trivial-records</c>).
    /// </summary>
    public bool SkipsTrivialInputLines { get; init; }
}
