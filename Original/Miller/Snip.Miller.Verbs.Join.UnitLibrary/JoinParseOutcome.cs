namespace Snip.Miller.Verbs.Join;

/// <summary>What happened when <c>join</c> read its flags.</summary>
public enum JoinParseOutcome
{
    /// <summary>The flags were read; <see cref="JoinParse.Options"/> holds them and <see cref="JoinParse.End"/> is the index after them.</summary>
    Parsed,

    /// <summary>The flags were rejected; <see cref="JoinParse.ErrorMessage"/> is mlr's whole message for standard error, and the exit code is 1.</summary>
    Failed,

    /// <summary><c>-h</c> or <c>--help</c> asked for <see cref="JoinUsage.Text"/> on standard output, and the exit code is 0.</summary>
    HelpRequested,
}
