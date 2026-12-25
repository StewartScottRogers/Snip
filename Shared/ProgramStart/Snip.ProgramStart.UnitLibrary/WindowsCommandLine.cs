using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.ProgramStart;

/// <summary>
/// The command line this process was started with, as one text with its quotes. <see cref="Environment.CommandLine"/> puts it together again from
/// the arguments, so the quotes are not the ones that were typed.
/// </summary>
public static class WindowsCommandLine
{
    /// <summary>Reads the command line of this process.</summary>
    /// <returns>The text, the program included; without one outside Windows, where a process has none.</returns>
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    public static string OfThisProcess() =>
        OperatingSystem.IsWindows() ? Marshal.PtrToStringUni(GetCommandLine())! : string.Empty;

    /// <summary>Gives the part of a command line that its last arguments are read from.</summary>
    /// <param name="commandLine">The command line, the program included.</param>
    /// <param name="count">How many arguments.</param>
    /// <returns>The text from the first of these arguments on; the whole command line when it has fewer.</returns>
    public static string LastArguments(string commandLine, int count)
    {
        ArgumentNullException.ThrowIfNull(commandLine);
        List<int> starts = [];
        int position = 0;
        while (position < commandLine.Length)
        {
            starts.Add(position);
            position = EndOfArgument(commandLine, position, hasEscapes: starts.Count > 1);
            while (position < commandLine.Length && IsBlank(commandLine[position]))
            {
                position++;
            }
        }

        starts.Add(commandLine.Length);
        return commandLine[starts[Math.Max(0, starts.Count - 1 - count)]..];
    }

    /// <summary>Finds the first blank outside double quotes. A backslash escapes a quote, but not in the program's own name.</summary>
    private static int EndOfArgument(string commandLine, int start, bool hasEscapes)
    {
        bool isQuoted = false;
        int position = start;
        while (position < commandLine.Length && (isQuoted || !IsBlank(commandLine[position])))
        {
            isQuoted ^= commandLine[position] == '"';
            position += hasEscapes && IsEscape(commandLine.AsSpan(position)) ? 2 : 1;
        }

        return position;
    }

    /// <summary>Tells whether a text starts with a backslash and what it may escape. Pairs of backslashes count so that the one before a quote is known.</summary>
    private static bool IsEscape(ReadOnlySpan<char> text) => text.StartsWith("\\\"") || text.StartsWith("\\\\");

    private static bool IsBlank(char character) => character is ' ' or '\t';

    [DllImport("kernel32.dll", EntryPoint = "GetCommandLineW")]
    private static extern nint GetCommandLine();
}
