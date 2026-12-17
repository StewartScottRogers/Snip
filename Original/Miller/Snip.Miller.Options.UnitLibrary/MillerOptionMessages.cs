namespace Snip.Miller.Options;

/// <summary>Miller 6.24.0's option-level error messages, measured from the pinned binary.</summary>
internal static class MillerOptionMessages
{
    /// <summary>A flag that needs an argument came last.</summary>
    public static string MissingArgument(string flag)
        => $"mlr: option \"{flag}\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.";

    /// <summary>An argument starting with a dash is no main flag.</summary>
    public static string NotRecognized(string flag)
        => $"mlr: option \"{flag}\" not recognized. Please run \"mlr --help\" for usage information.";

    /// <summary>No verb has the name.</summary>
    public static string VerbNotFound(string verb)
        => $"mlr: verb \"{verb}\" not found. Please use \"mlr -l\" for a list.";

    /// <summary>A <c>then</c> ends the command line.</summary>
    public const string ThenWithoutVerb = "mlr: 'then' must have a verb after it.";

    /// <summary><c>-I</c> with no file to rewrite.</summary>
    public const string InPlaceWithoutFiles = "mlr: -I option (in-place operation) requires input files.";

    /// <summary>A value that must be a positive integer is not.</summary>
    public static string NotPositiveInteger(string flag, string value)
        => $"mlr: {flag} argument must be a positive integer; got \"{value}\".";
}
