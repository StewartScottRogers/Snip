namespace Snip.Miller.Options;

/// <summary>
/// Miller's <c>-s {file}</c> and <c>--s-no-comment-strip {file}</c>: when first on the command
/// line, the file's words (after a <c>#!</c> first line is dropped and, for <c>-s</c>, each
/// <c>#</c> comment stripped) replace the flag, followed by <c>--</c> and the rest of the
/// command line.
/// </summary>
internal static class MillerArgumentFile
{
    /// <summary>Expands a leading <c>-s</c>, or gives the arguments back; on failure gives the whole error message.</summary>
    public static (IReadOnlyList<string> Arguments, string? Error) Expand(IReadOnlyList<string> arguments, Func<string, MillerFileRead> readFile)
    {
        if (arguments.Count == 0 || arguments[0] is not ("-s" or "--s-no-comment-strip"))
        {
            return (arguments, null);
        }

        return arguments.Count < 2
            ? (arguments, "mlr: -s flag requires a filename after it")
            : ExpandFile(arguments, readFile);
    }

    private static (IReadOnlyList<string> Arguments, string? Error) ExpandFile(IReadOnlyList<string> arguments, Func<string, MillerFileRead> readFile)
    {
        string fileName = arguments[1];
        MillerFileRead read = readFile(fileName);
        if (read.Contents is null)
        {
            return (arguments, $"mlr: cannot read {fileName}: {read.ErrorText}");
        }

        (List<string> words, string? error) = MillerShellWords.Split(Prepare(read.Contents, arguments[0] == "-s"));
        return error is not null
            ? (arguments, $"mlr: cannot parse {fileName}: {error}")
            : ([.. words, "--", .. arguments.Skip(2)], null);
    }

    private static string Prepare(string contents, bool stripComments)
    {
        List<string> lines = contents.Length == 0 ? [] : [.. contents.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n')];
        if (lines.Count > 0 && lines[0].StartsWith("#!", StringComparison.Ordinal))
        {
            lines.RemoveAt(0);
        }

        return string.Join("\n", stripComments ? lines.Select(StripComment) : lines);
    }

    private static string StripComment(string line)
    {
        int hash = line.IndexOf('#', StringComparison.Ordinal);
        return hash < 0 ? line : line[..hash];
    }
}
