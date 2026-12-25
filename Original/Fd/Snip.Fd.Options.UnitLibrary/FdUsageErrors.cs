namespace Snip.Fd.Options;

/// <summary>Builds fd's command-line errors in clap's words, each ending the parse with exit code 2.</summary>
internal static class FdUsageErrors
{
    /// <summary>The exit code clap ends with on a usage error.</summary>
    public const int UsageExitCode = 2;

    private const string Footer = "For more information, try '--help'.\n";

    /// <summary>An error with no usage line: <c>error: </c>, the body and the help footer.</summary>
    /// <param name="body">The message after <c>error: </c>.</param>
    /// <returns>The exception to throw.</returns>
    public static FdCommandLineException Plain(string body) => new($"error: {body}\n\n{Footer}", UsageExitCode);

    /// <summary>An option that takes a value was given none.</summary>
    /// <param name="spec">The option.</param>
    /// <returns>The exception to throw.</returns>
    public static FdCommandLineException ValueRequired(FdOptionSpec spec)
    {
        string possibleValues = spec.Short switch
        {
            't' => "\n" + FileTypeValueParser.PossibleValuesLine,
            'c' => "\n" + WhenValueParser.PossibleValuesLine,
            _ => string.Empty,
        };
        return Plain($"a value is required for '{spec.UsageToken}' but none was supplied{possibleValues}");
    }

    /// <summary>A switch was given a value with <c>=</c>.</summary>
    /// <param name="programName">The program name for the usage line.</param>
    /// <param name="spec">The switch.</param>
    /// <param name="value">The value given.</param>
    /// <returns>The exception to throw.</returns>
    public static FdCommandLineException UnexpectedValue(string programName, FdOptionSpec spec, string value) =>
        new(
            $"error: unexpected value '{value}' for '--{spec.Long}' found; no more were expected\n\n" +
            $"Usage: {programName} {spec.UsageToken} [pattern] [path]...\n\n{Footer}",
            UsageExitCode);

    /// <summary>Options were given that fd refuses together.</summary>
    /// <param name="firstToken">The usage token of the one given first.</param>
    /// <param name="otherTokens">The usage tokens of those it conflicts with, in the order given; one at least.</param>
    /// <param name="usage">The usage line after <c>Usage: </c>.</param>
    /// <returns>The exception to throw.</returns>
    public static FdCommandLineException ArgumentConflict(string firstToken, IReadOnlyList<string> otherTokens, string usage)
    {
        string others = otherTokens.Count == 1 ? $" '{otherTokens[0]}'" : ":" + string.Concat(otherTokens.Select(token => "\n  " + token));
        return new($"error: the argument '{firstToken}' cannot be used with{others}\n\nUsage: {usage}\n\n{Footer}", UsageExitCode);
    }

    /// <summary>An option was given without the option it requires.</summary>
    /// <param name="requiredToken">The usage token of the missing option.</param>
    /// <param name="usage">The usage line after <c>Usage: </c>.</param>
    /// <returns>The exception to throw.</returns>
    public static FdCommandLineException RequiredMissing(string requiredToken, string usage) =>
        new(
            $"error: the following required arguments were not provided:\n  {requiredToken}\n\nUsage: {usage}\n\n{Footer}",
            UsageExitCode);

    /// <summary>An argument fd does not know.</summary>
    /// <param name="shown">The argument as clap names it, e.g. <c>--nope</c> or <c>-z</c>.</param>
    /// <param name="suggestion">The similar long name clap suggests, or <see langword="null"/>.</param>
    /// <param name="usage">The usage line after <c>Usage: </c>.</param>
    /// <returns>The exception to throw.</returns>
    public static FdCommandLineException UnknownArgument(string shown, string? suggestion, string usage)
    {
        string tip = suggestion is null
            ? $"to pass '{shown}' as a value, use '-- {shown}'"
            : $"a similar argument exists: '--{suggestion}'";
        return new(
            $"error: unexpected argument '{shown}' found\n\n  tip: {tip}\n\nUsage: {usage}\n\n{Footer}",
            UsageExitCode);
    }

    /// <summary>An option fd knows that Snip has not ported yet.</summary>
    /// <param name="shown">The option as given, e.g. <c>--quiet</c> or <c>-q</c>.</param>
    /// <returns>The exception to throw.</returns>
    public static FdCommandLineException NotYetPorted(string shown) =>
        new($"snip find: option '{shown}' is not yet ported from fd.\n", UsageExitCode);
}
