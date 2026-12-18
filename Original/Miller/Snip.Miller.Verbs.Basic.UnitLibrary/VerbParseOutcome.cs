namespace Snip.Miller.Verbs.Basic;

/// <summary>What happened when a verb parsed its own flags.</summary>
public enum VerbParseOutcome
{
    /// <summary>The verb took its flags and built its record transformer.</summary>
    Parsed,

    /// <summary>The verb was given <c>-h</c> or <c>--help</c>: Miller prints its usage on standard output and exits 0.</summary>
    HelpRequested,

    /// <summary>The verb rejected its flags: Miller writes <see cref="VerbParse.ErrorText"/> on standard error and exits with <see cref="VerbParse.ExitCode"/>.</summary>
    Failed,
}
