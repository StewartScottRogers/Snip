namespace Snip.Miller.Options;

/// <summary>
/// Parses one main flag at a time, as Go's <c>FLAG_TABLE.Parse</c> does for the verbs that take main
/// flags among their own: <c>join</c>'s left-file input flags (<c>-i csv</c>, <c>--ifs ;</c>) and
/// <c>put</c>'s and <c>filter</c>'s writer flags for redirected output (<c>--ojson</c>).
/// </summary>
public static class MillerMainFlags
{
    /// <summary>Parses the main flag at <paramref name="index"/> into <paramref name="options"/>.</summary>
    /// <param name="arguments">The command line.</param>
    /// <param name="index">The index of the flag.</param>
    /// <param name="options">The options the flag sets.</param>
    /// <param name="readFile">Reads a file a flag names, such as <c>--files</c>.</param>
    /// <returns>How far the flag and its values reach, that no main flag has that name, or mlr's whole message for a bad one.</returns>
    public static MillerMainFlagParse Parse(IReadOnlyList<string> arguments, int index, MillerOptions options, Func<string, MillerFileRead> readFile)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(readFile);
        MillerFlagResult? result = MillerFlagTable.TryParse(new MillerFlagInput(arguments, index, options, readFile));
        if (result is null)
        {
            return MillerMainFlagParse.NotAMainFlag();
        }

        return result.ErrorMessage is null ? MillerMainFlagParse.Taken(result.Continues ? result.NextIndex : index + 1) : MillerMainFlagParse.Failed(result.ErrorMessage);
    }
}
