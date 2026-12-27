using System.Globalization;
using System.Text;
using Snip.UnixPaths;

namespace Snip.ProgramStart;

/// <summary>
/// Hands a program on Linux and macOS arguments that are not UTF-8 (ADR-0469, ADR-0473). .NET can only start a program with UTF-8 text, and writes
/// U+FFFD, the name of another file, for every other byte. So <c>/bin/sh</c> is started with each such argument spelled in ASCII; it
/// turns the spelling back into the bytes and replaces itself with the program.
/// </summary>
public static class ByteKeepingCommandLine
{
    /// <summary>The shell that rebuilds the arguments.</summary>
    public const string Shell = "/bin/sh";

    /// <summary>
    /// Takes each argument marked <c>b</c> back to its bytes and each marked <c>x</c> as it is, then runs the first with the rest. A command
    /// substitution drops the newlines a text ends with, so a dot is printed after them and taken off again.
    /// </summary>
    public const string Script =
        """
        snip_i=0
        snip_w=
        for snip_a do
          snip_i=$((snip_i+1))
          case $snip_a in
            b*) eval "snip_v$snip_i=\$(printf '%b.' \"\${snip_a#b}\"); snip_v$snip_i=\${snip_v$snip_i%.}"; snip_w="$snip_w \"\$snip_v$snip_i\"" ;;
            *) snip_w="$snip_w \"\${$snip_i#x}\"" ;;
          esac
        done
        eval "exec $snip_w"
        """;

    /// <summary>Tells whether a command line holds bytes that .NET would not hand on.</summary>
    /// <param name="commandLine">The program and its arguments.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool IsNeededFor(IEnumerable<string> commandLine) => commandLine.Any(PathBytes.HasByteOutsideUtf8);

    /// <summary>The arguments to start <see cref="Shell"/> with so that it runs the command line.</summary>
    /// <param name="commandLine">The program and its arguments.</param>
    /// <returns>The shell's arguments.</returns>
    public static IReadOnlyList<string> ShellArgumentsFor(IEnumerable<string> commandLine) =>
        ["-c", Script.ReplaceLineEndings("\n"), "sh", .. commandLine.Select(Spell)];

    private static string Spell(string argument)
    {
        if (!PathBytes.HasByteOutsideUtf8(argument))
        {
            return "x" + argument;
        }

        StringBuilder spelled = new("b");
        foreach (byte value in PathBytes.Of(argument))
        {
            if (value < 0x80 && value != '\\')
            {
                spelled.Append((char)value);
            }
            else
            {
                // printf's %b reads \0 and up to three octal digits as one byte.
                spelled.Append(CultureInfo.InvariantCulture, $"\\0{Convert.ToString(value, 8).PadLeft(3, '0')}");
            }
        }

        return spelled.ToString();
    }
}
