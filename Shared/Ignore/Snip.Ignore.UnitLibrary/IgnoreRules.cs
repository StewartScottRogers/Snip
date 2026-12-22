using System.Text;

using Snip.Globset;

namespace Snip.Ignore;

/// <summary>The rules of one ignore file, matched against paths relative to the directory its patterns are anchored to.</summary>
internal sealed class IgnoreRules
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private readonly List<(GitignoreGlob Glob, bool IsWhitelist)> _rules = [];

    private IgnoreRules()
    {
    }

    /// <summary>Whether the file holds no rule.</summary>
    public bool IsEmpty => _rules.Count == 0;

    /// <summary>Parses an ignore file, adding one error for each line that is not a valid glob or not UTF-8.</summary>
    /// <param name="path">The file's path, as errors name it.</param>
    /// <param name="content">The file's bytes. Byte order marks at its start are dropped.</param>
    /// <param name="caseInsensitive">Whether ASCII letters match in either case.</param>
    /// <param name="globRules">Which upstream releases' reading to follow: see <see cref="IgnoreOptions.Rules"/>.</param>
    /// <param name="errors">Receives the errors.</param>
    public static IgnoreRules Parse(string path, ReadOnlySpan<byte> content, bool caseInsensitive, GlobRules globRules, List<IgnoreFileError> errors)
    {
        IgnoreRules rules = new();
        ReadOnlySpan<byte> remaining = WithoutByteOrderMarks(content);
        int lineNumber = 0;
        foreach (Range range in remaining.Split((byte)'\n'))
        {
            lineNumber++;
            bool endsInLineFeed = range.End.Value < remaining.Length;
            string? line = null;
            try
            {
                line = WithoutTrailingBlanks(DecodeLine(remaining[range], endsInLineFeed), globRules);
                rules.AddLine(line, caseInsensitive, globRules);
            }
            catch (Exception exception) when (exception is GlobSyntaxException or DecoderFallbackException)
            {
                errors.Add(new IgnoreFileError(path, lineNumber, line, exception));
                if (line is null && globRules != GlobRules.Ripgrep16)
                {
                    break;
                }
            }
        }

        return rules;
    }

    /// <summary>What the last matching line says about <paramref name="path"/>.</summary>
    /// <param name="path">The path separated by <c>/</c>.</param>
    /// <param name="isDirectory">Whether the path is a directory.</param>
    public IgnoreMatch Match(string path, bool isDirectory)
    {
        for (int index = _rules.Count - 1; index >= 0; index--)
        {
            if (_rules[index].Glob.IsMatch(path, isDirectory))
            {
                return _rules[index].IsWhitelist ? IgnoreMatch.Whitelisted : IgnoreMatch.Ignored;
            }
        }

        return IgnoreMatch.None;
    }

    private static ReadOnlySpan<byte> WithoutByteOrderMarks(ReadOnlySpan<byte> content)
    {
        while (content.StartsWith(Encoding.UTF8.Preamble))
        {
            content = content[Encoding.UTF8.Preamble.Length..];
        }

        return content;
    }

    /// <summary>The line's text. A carriage return is part of the line end only before a line feed.</summary>
    /// <exception cref="DecoderFallbackException">The line is not UTF-8.</exception>
    private static string DecodeLine(ReadOnlySpan<byte> bytes, bool endsInLineFeed) =>
        StrictUtf8.GetString(endsInLineFeed && bytes.EndsWith("\r"u8) ? bytes[..^1] : bytes);

    private static string WithoutTrailingBlanks(string line, GlobRules globRules) => globRules == GlobRules.Ripgrep16
        ? WithoutUnescapedTrailingSpaces(line)
        : line.EndsWith("\\ ", StringComparison.Ordinal) ? line : line.TrimEnd();

    /// <summary>The line without its trailing spaces, but with the first of them when a backslash escapes it.</summary>
    private static string WithoutUnescapedTrailingSpaces(string line)
    {
        string trimmed = line.TrimEnd(' ');
        int backslashes = trimmed.Length - trimmed.TrimEnd('\\').Length;
        bool isSpaceEscaped = trimmed.Length < line.Length && int.IsOddInteger(backslashes);
        return isSpaceEscaped ? trimmed + " " : trimmed;
    }

    private void AddLine(string line, bool caseInsensitive, GlobRules globRules)
    {
        if (line.Length == 0 || line[0] == '#')
        {
            return;
        }

        bool isWhitelist = line[0] == '!';
        GitignoreGlob glob = GitignoreGlob.Parse(isWhitelist ? line[1..] : line, caseInsensitive, globRules);
        if (globRules == GlobRules.Ripgrep16 && glob.IsBlank)
        {
            return;
        }

        _rules.Add((glob, isWhitelist));
    }
}
