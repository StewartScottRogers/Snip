using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Output;

/// <summary>Runs <c>tee</c> or <c>split</c> over DKVP records with files and commands in memory.</summary>
/// <param name="entry">The verb.</param>
internal sealed class OutputVerbRun(OutputVerbEntry entry)
{
    private VerbTestRun? run;

    public FakeVerbOutputs Outputs { get; } = new();

    public string StandardError => this.run!.StandardError.ToString();

    public OutputVerbParse Parse(params string[] arguments) => entry.Parse([entry.Name, .. arguments], 0, new FakeMainFlags());

    /// <summary>Runs the verb and gives the records it passed on, as DKVP lines.</summary>
    public string Run(string dkvp, params string[] arguments)
    {
        this.run = new VerbTestRun(new VerbEntry(entry.Name, entry.Usage, this.ParseForRun));
        return this.run.Run(dkvp, arguments);
    }

    /// <summary>Runs the verb to the failure it must end in.</summary>
    public OutputVerbStoppedException Fail(string dkvp, params string[] arguments) =>
        Assert.ThrowsExactly<OutputVerbStoppedException>(() => this.Run(dkvp, arguments));

    private VerbParseResult ParseForRun(IReadOnlyList<string> arguments, int verbIndex)
    {
        OutputVerbParse parse = entry.Parse(arguments, verbIndex, new FakeMainFlags());
        return parse.Stop ?? VerbParseResult.Parsed(parse.NextArgumentIndex, surroundings => parse.Construct!(this.Outputs, surroundings));
    }
}
