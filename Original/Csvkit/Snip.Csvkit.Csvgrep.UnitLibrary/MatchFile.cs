using System.Text;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvgrep;

/// <summary>
/// csvgrep's <c>-f</c>/<c>--file</c>: argparse's <c>FileType('r')</c> opens the file while parsing (standard input
/// for <c>-</c>), and <c>main</c> later reads it as the set of its lines, each stripped of trailing whitespace
/// (<c>{line.rstrip() for line in self.args.matchfile}</c>, csvgrep.py line 68).
/// </summary>
public sealed class MatchFile
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private readonly Func<string> readText;

    private MatchFile(Func<string> readText) => this.readText = readText;

    /// <summary>Opens the file as <c>FileType('r')</c> does.</summary>
    /// <param name="path">The <c>-f</c> value.</param>
    /// <param name="standardInput">Standard input, read for <c>-</c>.</param>
    /// <param name="openFile">Opens a file for reading.</param>
    /// <returns>The opened file.</returns>
    /// <exception cref="MatchFileOpenException">The file cannot be opened; the message is <c>FileType</c>'s.</exception>
    public static MatchFile Open(string path, TextReader standardInput, Func<string, Stream> openFile)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(standardInput);
        ArgumentNullException.ThrowIfNull(openFile);
        if (path == "-")
        {
            return new MatchFile(standardInput.ReadToEnd);
        }

        byte[] bytes = ReadBytes(path, openFile);
        return new MatchFile(() => StrictUtf8.GetString(bytes));
    }

    /// <summary>Reads the lines, each with trailing Python whitespace stripped, as a set.</summary>
    /// <returns>The set of stripped lines.</returns>
    /// <exception cref="DecoderFallbackException">The file is not UTF-8 (<c>UnicodeDecodeError</c>).</exception>
    public IReadOnlySet<string> ReadStrippedLines()
    {
        string text = readText().ReplaceLineEndings("\n");
        List<string> lines = [.. text.Split('\n')];
        if (lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        return lines.Select(StripEnd).ToHashSet(StringComparer.Ordinal);
    }

    private static string StripEnd(string line)
    {
        int end = line.Length;
        while (end > 0 && PythonStrings.IsSpace(line[end - 1]))
        {
            end--;
        }

        return line[..end];
    }

    private static byte[] ReadBytes(string path, Func<string, Stream> openFile)
    {
        if (path.Contains('\0'))
        {
            // open's ValueError, which FileType does not catch: argparse reports the value itself (Lib/argparse.py, _get_value).
            throw new MatchFileOpenException($"invalid FileType('r') value: {PythonStrings.Repr(path)}");
        }

        try
        {
            using Stream stream = openFile(path);
            using MemoryStream buffer = new();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw CannotOpen(path, error);
        }
        catch (ArgumentException)
        {
            // .NET takes an empty name, and on Windows a blank one, for no path; the system finds no such file (ADR-0300).
            throw CannotOpen(path, new FileNotFoundException());
        }
    }

    /// <summary>CPython 3.14 <c>FileType.__call__</c>'s message: <c>can't open '%(filename)s': %(error)s</c>.</summary>
    private static MatchFileOpenException CannotOpen(string path, Exception error) =>
        new($"can't open '{path}': {PythonOpenError.From(error, path).Message}");
}
