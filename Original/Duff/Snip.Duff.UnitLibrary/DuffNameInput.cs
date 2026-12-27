// Altered C# port of duff 0.5.2 src/duffutil.c read_path
// (Copyright (c) 2005 Camilla Berglund, zlib/libpng licence); not the original software.
using System.Diagnostics.CodeAnalysis;
using System.Text;

using Snip.StandardStreams;
using Snip.UnixPaths;

namespace Snip.Duff;

/// <summary>
/// Reads the file names on standard input as duff's <c>read_path</c> does. duff has no Windows build; on Windows a
/// line also loses what Windows programs add to it: one CR before its end, and a byte order mark before the first
/// name (ADR-0382). Off Windows a name is read by its bytes, where the reader has a stream to give them (ADR-0467).
/// </summary>
/// <param name="fileSystem">Tells whether a name that begins with a byte order mark is a file's own.</param>
/// <param name="isWindows">Whether names are read as on Windows.</param>
internal sealed class DuffNameInput(IDuffFileSystem fileSystem, bool isWindows)
{
    private const char ByteOrderMark = '\uFEFF';

    private const int BufferSize = 4096;

    /// <summary>Returns the names on <paramref name="input"/>, each ended by <paramref name="terminator"/> or the end of the input.</summary>
    /// <param name="input">Standard input, of which nothing has been read.</param>
    /// <param name="terminator">LF, or NUL with <c>-0</c>, whose names are never changed.</param>
    /// <returns>The names, in order.</returns>
    public IEnumerable<string> ReadNames(TextReader input, char terminator)
    {
        Stream? bytes = isWindows ? null : BytesOf(input);
        IEnumerable<string> names = bytes is null ? SplitAt(terminator, input) : SplitAt((byte)terminator, bytes);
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

    // A reader of text has no bytes: the .NET API and the MCP server give one, and a byte they lost is U+FFFD.
    private static Stream? BytesOf(TextReader input) =>
        input is StreamReader { CurrentEncoding: UTF8Encoding } reader ? reader.BaseStream : TerminalInput(input);

    [ExcludeFromCodeCoverage(Justification = "Only off Windows, where a terminal gives bytes; coverage is measured on Windows only.")]
    private static Stream? TerminalInput(TextReader input) =>
        !OperatingSystem.IsWindows() && ReferenceEquals(input, Console.In) ? ProcessStandardStreams.OpenInput() : null;

    private static IEnumerable<string> SplitAt(byte terminator, Stream input)
    {
        List<byte> name = [];
        byte[] buffer = new byte[BufferSize];
        int count;
        while ((count = input.Read(buffer, 0, buffer.Length)) > 0)
        {
            for (int index = 0; index < count; index++)
            {
                if (buffer[index] == terminator)
                {
                    yield return PathBytes.TextOf(name.ToArray());
                    name.Clear();
                    continue;
                }

                name.Add(buffer[index]);
            }
        }

        if (name.Count > 0)
        {
            yield return PathBytes.TextOf(name.ToArray());
        }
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
