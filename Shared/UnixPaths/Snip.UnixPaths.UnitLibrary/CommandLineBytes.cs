using System.Text;

namespace Snip.UnixPaths;

/// <summary>Finds the bytes of a command's arguments among the bytes the process was started with, or leaves the arguments as they are.</summary>
internal static class CommandLineBytes
{
    // What the process's own command line has before a command's arguments: the program and the command's name.
    private const int CountBeforeArguments = 2;

    private const char Replacement = '\uFFFD';

    /// <summary>Splits what Linux's <c>/proc/self/cmdline</c> holds, where a NUL ends each argument.</summary>
    /// <param name="commandLine">The file's bytes.</param>
    /// <returns>Each argument's bytes, empty ones too, or <see langword="null"/> when the last is not ended.</returns>
    public static IReadOnlyList<byte[]>? Split(byte[] commandLine)
    {
        if (commandLine is not [.., 0])
        {
            return null;
        }

        List<byte[]> arguments = [];
        for (int start = 0; start < commandLine.Length;)
        {
            int end = Array.IndexOf(commandLine, (byte)0, start);
            arguments.Add(commandLine[start..end]);
            start = end + 1;
        }

        return arguments;
    }

    /// <summary>
    /// Gives a command's arguments with the bytes that are not UTF-8 kept, as <see cref="PathBytes"/> holds them. The arguments must be the
    /// whole command line after the command's name, and every argument the process was started with must read as the text .NET gave for
    /// it; otherwise nothing is changed, because a byte put into the wrong argument would name another file.
    /// </summary>
    /// <param name="arguments">The command's arguments, as .NET read them.</param>
    /// <param name="processArguments">The process's command line as .NET gives it: the program, the command's name and the arguments.</param>
    /// <param name="startedWith">The bytes of the process's command line, which may begin with a host and its options (<c>dotnet snip.dll</c>), or <see langword="null"/> when they cannot be read.</param>
    /// <returns>The arguments with their bytes kept, or <paramref name="arguments"/> itself.</returns>
    public static IReadOnlyList<string> Restore(IReadOnlyList<string> arguments, IReadOnlyList<string> processArguments, IReadOnlyList<byte[]>? startedWith)
    {
        if (startedWith is null || !processArguments.Skip(CountBeforeArguments).SequenceEqual(arguments) || !AgreeAfterProgram(startedWith, processArguments))
        {
            return arguments;
        }

        return [.. startedWith.Skip(startedWith.Count - arguments.Count).Zip(arguments, TextOf)];
    }

    // The program may be written otherwise, or be the host; what follows it is always the end of the command line.
    private static bool AgreeAfterProgram(IReadOnlyList<byte[]> startedWith, IReadOnlyList<string> processArguments) =>
        startedWith.Count >= processArguments.Count
        && startedWith.Skip(startedWith.Count - processArguments.Count + 1).Zip(processArguments.Skip(1)).All(pair => ReadsAs(pair.First, pair.Second));

    private static string TextOf(byte[] bytes, string argument) => System.Text.Unicode.Utf8.IsValid(bytes) ? argument : PathBytes.TextOf(bytes);

    // How many U+FFFD stand for a run of bytes that are not UTF-8 differs between .NET's runtimes, so a run of them counts as one (measured).
    private static bool ReadsAs(byte[] bytes, string argument) =>
        string.Equals(WithRunsAsOne(Encoding.UTF8.GetString(bytes)), WithRunsAsOne(argument), StringComparison.Ordinal);

    private static string WithRunsAsOne(string text)
    {
        StringBuilder result = new(text.Length);
        foreach (char character in text)
        {
            if (character != Replacement || result.Length == 0 || result[^1] != Replacement)
            {
                result.Append(character);
            }
        }

        return result.ToString();
    }
}
