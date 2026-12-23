using System.Buffers.Binary;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.StandardStreams;

/// <summary>The name of a Windows named pipe, as <c>GetFileInformationByHandleEx</c> gives it: <c>\name</c>.</summary>
internal static class WindowsPipeName
{
    /// <summary>The size of the buffer the system writes the name to. A longer name is not an MSYS terminal's, and mlr reads no more.</summary>
    public const int LongestInformation = LengthSize + (260 * sizeof(char));

    private const int LengthSize = sizeof(uint);

    private static readonly Regex MsysTerminalName =
        new(@"^\\(Device\\NamedPipe\\)?(msys|cygwin)-[^-]+-pty[^-]*-(from|to)-master(-|\z)", RegexOptions.CultureInvariant);

    /// <summary>Reads the name out of a <c>FILE_NAME_INFO</c>: its length in bytes, then UTF-16 text that nothing terminates.</summary>
    /// <param name="information">The structure, and whatever follows it.</param>
    /// <returns>The name, or <see langword="null"/> when the length is odd or more than is there.</returns>
    public static string? Read(ReadOnlySpan<byte> information)
    {
        if (!BinaryPrimitives.TryReadUInt32LittleEndian(information, out uint length))
        {
            return null;
        }

        ReadOnlySpan<byte> text = information[LengthSize..];
        return length <= text.Length && length % sizeof(char) == 0 ? Encoding.Unicode.GetString(text[..(int)length]) : null;
    }

    /// <summary>
    /// Tells whether MSYS2, Git Bash or Cygwin gave the pipe to a program as its terminal: <c>\msys-1888ae32e00d56aa-pty0-to-master</c>,
    /// with <c>cygwin</c> for <c>msys</c>, and perhaps more after another hyphen, as in <c>-nat</c>. Exactly the names mlr 6.24.0 was
    /// measured to take for a terminal (ADR-0298).
    /// </summary>
    /// <param name="name">The pipe's name.</param>
    /// <returns><see langword="true"/> for a terminal's name.</returns>
    public static bool IsMsysTerminal(string name) => MsysTerminalName.IsMatch(name);
}
