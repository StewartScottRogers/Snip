namespace Snip.Miller.Verbs.Contracts;

/// <summary>How reading one verb's flags ended.</summary>
public enum VerbParseOutcome
{
    /// <summary>The flags were good: the verb can be constructed, and the command line goes on at <see cref="VerbParseResult.NextArgumentIndex"/>.</summary>
    Parsed,

    /// <summary><c>-h</c> or <c>--help</c> asked for the verb's usage: mlr prints <see cref="VerbParseResult.StandardOutput"/> and exits 0.</summary>
    HelpRequested,

    /// <summary>A flag was wrong: mlr prints <see cref="VerbParseResult.StandardError"/> and exits with <see cref="VerbParseResult.ExitCode"/>.</summary>
    Failed,
}
