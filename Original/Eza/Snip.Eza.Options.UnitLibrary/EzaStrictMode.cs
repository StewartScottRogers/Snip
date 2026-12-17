namespace Snip.Eza.Options;

/// <summary>eza's strict mode (<c>EZA_STRICT</c> set): options that do not combine exit 3, with eza 0.23.5's measured messages.</summary>
internal static class EzaStrictMode
{
    /// <summary>The exit code of a strict-mode refusal.</summary>
    public const int StrictExitCode = 3;

    /// <summary>Checks the options as eza 0.23.5 does in strict mode.</summary>
    /// <param name="parsed">The parsed command line.</param>
    /// <exception cref="EzaCommandLineException">Strict mode refuses the options.</exception>
    /// <remarks>
    /// Measured: without <c>--long</c> eza refuses every command line, <c>--binary</c> or not, with
    /// "Option binary is useless without option long"; <c>--code</c> skips every check.
    /// </remarks>
    public static void Check(EzaParsedArguments parsed)
    {
        if (parsed.IsGiven("code"))
        {
            return;
        }

        foreach ((Func<EzaParsedArguments, bool> refuses, string message) in Rules)
        {
            if (refuses(parsed))
            {
                throw new EzaCommandLineException($"eza: {message}\n", StrictExitCode);
            }
        }
    }

    private static readonly (Func<EzaParsedArguments, bool> Refuses, string Message)[] Rules =
    [
        (parsed => !parsed.IsGiven("long"), "Option binary is useless without option long"),
        (parsed => parsed.IsGiven("across"), "Option across is useless given option long"),
        (parsed => parsed.IsGiven("oneline"), "Option one-line is useless given option long"),
        (parsed => parsed.IsGiven("level") && !parsed.IsGiven("recurse") && !parsed.IsGiven("tree"), "Option level is useless without options recurse or tree"),
    ];
}
