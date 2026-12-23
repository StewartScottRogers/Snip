namespace Snip.Eza.Options;

/// <summary>
/// eza's strict mode (<c>EZA_STRICT</c> or <c>EXA_STRICT</c> set): what eza 0.23.5 refuses, measured, exits 3 with a message of
/// Snip's own (ADR-0275).
/// </summary>
internal static class EzaStrictMode
{
    /// <summary>The exit code of a strict-mode refusal.</summary>
    public const int StrictExitCode = 3;

    /// <summary>Checks the options as eza 0.23.5 does in strict mode.</summary>
    /// <param name="parsed">The parsed command line.</param>
    /// <exception cref="EzaCommandLineException">Strict mode refuses the options.</exception>
    /// <remarks>
    /// Measured: without <c>--long</c> eza refuses every command line, <c>--binary</c> or not; <c>--code</c> skips every check.
    /// </remarks>
    public static void Check(EzaParsedArguments parsed)
    {
        if (parsed.IsGiven("code"))
        {
            return;
        }

        foreach ((Func<EzaParsedArguments, bool> refuses, Func<EzaParsedArguments, string> describe) in Rules)
        {
            if (refuses(parsed))
            {
                throw new EzaCommandLineException(
                    $"eza: strict mode (EZA_STRICT or EXA_STRICT is set) {describe(parsed)}, or unset the variable\n",
                    StrictExitCode);
            }
        }
    }

    // What strict mode refuses, then what to change; Check adds the other way out, leaving strict mode.
    private static readonly (Func<EzaParsedArguments, bool> Refuses, Func<EzaParsedArguments, string> Describe)[] Rules =
    [
        (parsed => !parsed.IsGiven("long"), _ => "lists only with --long (-l): add it"),
        (parsed => parsed.IsGiven("across"), _ => "does not take --across (-x) beside --long (-l): remove --across"),
        (parsed => parsed.IsGiven("oneline"), _ => "does not take --oneline (-1) beside --long (-l): remove --oneline"),
        (
            parsed => parsed.IsGiven("level") && !parsed.IsGiven("recurse") && !parsed.IsGiven("tree"),
            parsed => $"takes --level (-L) {parsed.ValueOf("level")} only when the listing goes into directories: add --recurse (-R) or --tree (-T), remove --level"),
    ];
}
