// Altered C# port of duff 0.5.2 src/duffutil.c read_path
// (Copyright (c) 2005 Camilla Berglund, zlib/libpng licence); not the original software.
using System.Text;

namespace Snip.Duff;

/// <summary>
/// Reads the file names on standard input as duff's <c>read_path</c> does. duff has no Windows build; on Windows a
/// line also loses what Windows programs add to it: one CR before its end, and a byte order mark before the first
/// name (ADR-0382).
/// </summary>
/// <param name="fileSystem">Tells whether a name that begins with a byte order mark is a file's own.</param>
/// <param name="isWindows">Whether names are read as on Windows.</param>
internal sealed class DuffNameInput(IDuffFileSystem fileSystem, bool isWindows)
{
    private const char ByteOrderMark = '\uFEFF';

    /// <summary>Returns the names on <paramref name="input"/>, each ended by <paramref name="terminator"/> or the end of the input.</summary>
    /// <param name="input">Standard input.</param>
    /// <param name="terminator">LF, or NUL with <c>-0</c>, whose names are never changed.</param>
    /// <returns>The names, in order.</returns>
    public IEnumerable<string> ReadNames(TextReader input, char terminator)
    {
        IEnumerable<string> names = SplitAt(terminator, input);
        if (isWindows && terminator == '\n')
        {
            names = names.Select(DropCarriageReturn).Select((name, index) => index == 0 ? DropByteOrderMark(name) : name);
        }

        return names.Select(EndAtNul);
    }

    /// <summary>Ends <paramref name="text"/> at its first NUL, where a C string ends.</summary>
    /// <param name="text">A name or an argument.</param>
    /// <returns>The text before the first NUL.</returns>
    public static string EndAtNul(string text)
    {
        int end = text.IndexOf('\0', StringComparison.Ordinal);
        return end < 0 ? text : text[..end];
    }

    private static IEnumerable<string> SplitAt(char terminator, TextReader input)
    {
        StringBuilder name = new();
        int character;
        while ((character = input.Read()) != -1)
        {
            if (character == terminator)
            {
                yield return name.ToString();
                name.Clear();
                continue;
            }

            name.Append((char)character);
        }

        if (name.Length > 0)
        {
            yield return name.ToString();
        }
    }

    // No Windows file name holds a CR.
    private static string DropCarriageReturn(string line) => line.EndsWith('\r') ? line[..^1] : line;

    // A Windows file name can begin with the mark, so it is dropped only when no such file is there.
    private string DropByteOrderMark(string line) =>
        line.StartsWith(ByteOrderMark) && !IsThere(DuffPathCollector.KillTrailingSlashes(EndAtNul(line), isWindows)) ? line[1..] : line;

    private bool IsThere(string path)
    {
        try
        {
            _ = fileSystem.GetStatus(path, followLink: false);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return true;
        }
    }
}
