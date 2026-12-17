using static Snip.Miller.Options.MillerFlagBuilder;

namespace Snip.Miller.Options;

/// <summary>Miller's output-colorization flags.</summary>
/// <remarks>Lists hold at most four lambdas each: every non-capturing lambda adds a cached-delegate branch to the method that makes it.</remarks>
internal static class MillerColorFlags
{
    /// <summary>Gets the section's flags.</summary>
    public static IEnumerable<MillerFlag> Flags =>
    [
        Information("--list-color-codes"),
        Information("--list-color-names"),
        Colorization("--no-color", MillerColorization.Never, "-M"),
        Colorization("--always-color", MillerColorization.Always, "-C"),
        .. ColorChoiceFlags,
        .. OtherColorFlags,
    ];

    private static IEnumerable<MillerFlag> ColorChoiceFlags =>
    [
        Color("--key-color", (o, c) => o.KeyColor = c),
        Color("--value-color", (o, c) => o.ValueColor = c),
        Color("--pass-color", (o, c) => o.PassColor = c),
        Color("--fail-color", (o, c) => o.FailColor = c),
    ];

    private static IEnumerable<MillerFlag> OtherColorFlags =>
    [
        Color("--help-color", (o, c) => o.HelpColor = c),
        Switch("--pass-terminal-escapes", o => o.PassTerminalEscapes = true),
    ];

    private static MillerFlag Information(string name)
        => new(name, [], _ => MillerFlagResult.Information(name));

    private static MillerFlag Colorization(string name, MillerColorization colorization, string altName)
        => Switch(name, o => o.Colorization = colorization, altName);

    private static MillerFlag Color(string name, Action<MillerOptions, string> set)
        => Checked(name, (o, v) =>
        {
            if (!MillerColorNames.IsValid(v))
            {
                return $"mlr: {name} argument unrecognized; got \"{v}\".";
            }

            set(o, v);
            return null;
        });
}
