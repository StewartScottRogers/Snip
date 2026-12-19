namespace Snip.Miller.Verbs.Join;

/// <summary>The answer of <see cref="JoinVerb.Parse"/>.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="End">For <see cref="JoinParseOutcome.Parsed"/>, the index just after join's last flag.</param>
/// <param name="Options">For <see cref="JoinParseOutcome.Parsed"/>, the options read.</param>
/// <param name="ErrorMessage">For <see cref="JoinParseOutcome.Failed"/>, the whole message without a newline, such as <c>mlr join: need left file name</c>.</param>
public sealed record JoinParse(JoinParseOutcome Outcome, int End, JoinOptions? Options, string? ErrorMessage)
{
    internal static JoinParse Parsed(int end, JoinOptions options) => new(JoinParseOutcome.Parsed, end, options, null);

    internal static JoinParse Failed(string errorMessage) => new(JoinParseOutcome.Failed, 0, null, errorMessage);

    internal static JoinParse HelpRequested() => new(JoinParseOutcome.HelpRequested, 0, null, null);
}
