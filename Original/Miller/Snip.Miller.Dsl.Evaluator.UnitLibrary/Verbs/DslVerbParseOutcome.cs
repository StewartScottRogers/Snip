namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>What parsing <c>put</c> or <c>filter</c> came to.</summary>
public enum DslVerbParseOutcome
{
    /// <summary>The verb is ready: run its transformer over the records.</summary>
    Parsed,

    /// <summary><c>-h</c> or <c>--help</c>: print the standard-output text and exit 0.</summary>
    HelpRequested,

    /// <summary><c>-X</c> or <c>--explain</c>: print the standard-output and standard-error texts and exit with the exit code, reading no records.</summary>
    Exited,

    /// <summary>An error: print the standard-output text, then the standard-error text, and exit with the exit code.</summary>
    Failed,
}
