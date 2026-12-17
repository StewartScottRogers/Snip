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

    /// <summary>Parses an ignore file, adding one error for each line that is not a valid glob.</summary>
    /// <param name="path">The file's path, as errors name it.</param>
    /// <param name="content">The file's bytes. Lines from the first one that is not UTF-8 on are dropped, as ripgrep drops them.</param>
    /// <param name="caseInsensitive">Whether ASCII letters match in either case.</param>
    /// <param name="errors">Receives the errors.</param>
    public static IgnoreRules Parse(string path, ReadOnlySpan<byte> content, bool caseInsensitive, List<IgnoreFileError> errors)
    {
        IgnoreRules rules = new();
        ReadOnlySpan<byte> remaining = content.StartsWith(Encoding.UTF8.Preamble) ? content[Encoding.UTF8.Preamble.Length..] : content;
        int lineNumber = 0;
        foreach (Range range in remaining.Split((byte)'\n'))
        {
            lineNumber++;
            if (DecodeLine(remaining[range]) is not string line)
            {
                break;
            }

            try
            {
                rules.AddLine(line, caseInsensitive);
            }
            catch (GlobSyntaxException exception)
            {
                errors.Add(new IgnoreFileError(path, lineNumber, line, exception));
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

    /// <summary>The line without its trailing blanks, or null when it is not UTF-8. A line ending in an escaped blank keeps it.</summary>
    private static string? DecodeLine(ReadOnlySpan<byte> bytes)
    {
        try
        {
            string line = StrictUtf8.GetString(bytes.EndsWith("\r"u8) ? bytes[..^1] : bytes);
            return line.EndsWith("\\ ", StringComparison.Ordinal) ? line : line.TrimEnd();
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    private void AddLine(string line, bool caseInsensitive)
    {
        if (line.Length == 0 || line[0] == '#')
        {
            return;
        }

        bool isWhitelist = line[0] == '!';
        _rules.Add((GitignoreGlob.Parse(isWhitelist ? line[1..] : line, caseInsensitive), isWhitelist));
    }
}
