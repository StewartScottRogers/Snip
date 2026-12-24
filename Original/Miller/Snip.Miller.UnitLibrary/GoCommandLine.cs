using System.Text;

namespace Snip.Miller;

/// <summary>Joins a program and its arguments into a Windows command line exactly as Go's <c>syscall.EscapeArg</c> does, which decides what <c>cmd.exe</c> sees.</summary>
internal static class GoCommandLine
{
    /// <summary>Joins them.</summary>
    /// <param name="arguments">The program and its arguments.</param>
    /// <returns>The command line.</returns>
    public static string Join(params string[] arguments) => string.Join(' ', arguments.Select(Escape));

    private static string Escape(string argument)
    {
        bool isQuoted = argument.Length == 0 || argument.AsSpan().IndexOfAny(' ', '\t') >= 0;
        StringBuilder escaped = new();
        int backslashes = 0;
        foreach (char character in argument)
        {
            if (character == '"')
            {
                escaped.Append('\\', backslashes + 1);
            }

            backslashes = character == '\\' ? backslashes + 1 : 0;
            escaped.Append(character);
        }

        return isQuoted ? $"\"{escaped}{new string('\\', backslashes)}\"" : escaped.ToString();
    }
}
