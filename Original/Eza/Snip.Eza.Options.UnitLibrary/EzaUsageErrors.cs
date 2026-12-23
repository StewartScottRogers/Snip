namespace Snip.Eza.Options;

/// <summary>The command-line errors eza 0.23.5's argument parser writes, measured from the binary; each exits 2. The advice for a bad <c>--time-style</c> is Snip's own (ADR-0275).</summary>
internal static class EzaUsageErrors
{
    /// <summary>The exit code of an argument parser error.</summary>
    public const int UsageExitCode = 2;

    private const string Footer = "For more information, try '--help'.\n";

    /// <summary>An argument eza does not know.</summary>
    /// <param name="shown">The argument as clap names it, such as <c>--bogus</c> or <c>-z</c>.</param>
    /// <param name="suggestion">The similar option clap suggests, or <see langword="null"/>.</param>
    /// <param name="usage">The usage line after <c>Usage: </c>.</param>
    /// <returns>The exception to throw.</returns>
    public static EzaCommandLineException UnknownArgument(string shown, EzaOptionSpec? suggestion, string usage)
    {
        string tip = suggestion is null
            ? $"to pass '{shown}' as a value, use '-- {shown}'"
            : $"a similar argument exists: '--{suggestion.Long}'";
        return new($"error: unexpected argument '{shown}' found\n\n  tip: {tip}\n\nUsage: {usage}\n\n{Footer}", UsageExitCode);
    }

    /// <summary>A value given with <c>=</c> to an option that takes none.</summary>
    /// <param name="value">The value.</param>
    /// <param name="spec">The option.</param>
    /// <param name="usage">The usage line after <c>Usage: </c>.</param>
    /// <returns>The exception to throw.</returns>
    public static EzaCommandLineException UnexpectedValue(string value, EzaOptionSpec spec, string usage) =>
        new($"error: unexpected value '{value}' for '{spec.Display}' found; no more were expected\n\nUsage: {usage}\n\n{Footer}", UsageExitCode);

    /// <summary>An option that needs a value given none.</summary>
    /// <param name="spec">The option.</param>
    /// <returns>The exception to throw.</returns>
    public static EzaCommandLineException MissingValue(EzaOptionSpec spec) =>
        new($"error: a value is required for '{spec.Display}' but none was supplied\n{PossibleValues(spec)}\n{Footer}", UsageExitCode);

    /// <summary>A value not among the option's possible values.</summary>
    /// <param name="value">The value.</param>
    /// <param name="spec">The option.</param>
    /// <param name="suggestion">The similar value clap suggests, or <see langword="null"/>.</param>
    /// <returns>The exception to throw.</returns>
    public static EzaCommandLineException InvalidChoice(string value, EzaOptionSpec spec, string? suggestion)
    {
        string tip = suggestion is null ? "" : $"\n  tip: a similar value exists: '{suggestion}'\n";
        return new($"error: invalid value '{value}' for '{spec.Display}'\n{PossibleValues(spec)}{tip}\n{Footer}", UsageExitCode);
    }

    /// <summary>A value that is not an unsigned number.</summary>
    /// <param name="value">The value.</param>
    /// <param name="spec">The option.</param>
    /// <param name="reason">Rust's reason, such as <c>invalid digit found in string</c>.</param>
    /// <returns>The exception to throw.</returns>
    public static EzaCommandLineException InvalidNumber(string value, EzaOptionSpec spec, string reason) =>
        new($"error: invalid value '{value}' for '{spec.Display}': {reason}\n\n{Footer}", UsageExitCode);

    /// <summary>A <c>--time-style</c> value eza does not know.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The exception to throw.</returns>
    public static EzaCommandLineException InvalidTimeStyle(string value)
    {
        string advice = value == "+"
            ? "Nothing follows the +. Use one of the names above, or put date codes after the +: --time-style=+%H:%M\n"
            : "Use one of the names above. For a format of your own, put a + before its date codes: --time-style=+%d/%m/%Y\n";
        return new(
            $"error: invalid value '{value}' for '--time-style <STYLE>'\n  [possible values: default, iso, long-iso, full-iso, relative, +<CUSTOM_FORMAT>]\n\n{advice}\n{Footer}",
            UsageExitCode);
    }

    /// <summary>Two or more options eza refuses together.</summary>
    /// <param name="spec">The option given first.</param>
    /// <param name="others">The options it cannot be used with, in the order given.</param>
    /// <param name="usage">The usage line after <c>Usage: </c>.</param>
    /// <returns>The exception to throw.</returns>
    public static EzaCommandLineException Conflict(EzaOptionSpec spec, IReadOnlyList<EzaOptionSpec> others, string usage)
    {
        string with = others.Count == 1
            ? $" '{others[0].Display}'"
            : ":\n" + string.Concat(others.Select(other => $"  {other.Display}\n")).TrimEnd('\n');
        return new($"error: the argument '{spec.Display}' cannot be used with{with}\n\nUsage: {usage}\n\n{Footer}", UsageExitCode);
    }

    private static string PossibleValues(EzaOptionSpec spec) =>
        spec.ShownValues.Count == 0 ? "" : $"  [possible values: {string.Join(", ", spec.ShownValues)}]\n";
}
