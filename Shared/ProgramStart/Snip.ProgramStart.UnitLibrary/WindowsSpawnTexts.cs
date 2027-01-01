using System.Collections;
using System.Text;

namespace Snip.ProgramStart;

/// <summary>The texts <c>CreateProcessW</c> takes. Starts nothing.</summary>
public static class WindowsSpawnTexts
{
    /// <summary>
    /// Puts a name and arguments into one command line as Rust's standard library does (fd 10.5.2 and rg 16.0.0, measured): the name in quotes,
    /// and each argument so that the C runtime and <c>CommandLineToArgvW</c> give the program each one as it is. Only an empty argument and one
    /// with a space or a tab gets quotes.
    /// </summary>
    /// <param name="name">The name the program sees as its own. It has no quote: the name of a file cannot.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The command line.</returns>
    /// <exception cref="ArgumentException">The name has a quote, which would end it early and make the rest of it arguments.</exception>
    public static string CommandLineOf(string name, IEnumerable<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(arguments);
        if (name.Contains('"'))
        {
            throw new ArgumentException("A program's name cannot hold a quote.", nameof(name));
        }

        StringBuilder commandLine = new StringBuilder().Append('"').Append(name).Append('"');
        foreach (string argument in arguments)
        {
            commandLine.Append(' ');
            Append(commandLine, argument);
        }

        return commandLine.ToString();
    }

    /// <summary>Writes an environment block: each variable and a NUL, in the order of the names, and a last NUL.</summary>
    /// <param name="inherited">This process's variables.</param>
    /// <param name="added">The variables set over them. Windows takes no notice of the case of a name.</param>
    /// <returns>The block.</returns>
    public static string EnvironmentBlockOf(IDictionary inherited, IReadOnlyDictionary<string, string> added)
    {
        ArgumentNullException.ThrowIfNull(inherited);
        ArgumentNullException.ThrowIfNull(added);
        SortedDictionary<string, string> variables = new(StringComparer.OrdinalIgnoreCase);
        foreach (DictionaryEntry variable in inherited)
        {
            variables[(string)variable.Key] = (string)variable.Value!;
        }

        foreach ((string name, string value) in added)
        {
            variables[name] = value;
        }

        return string.Concat(variables.Select(variable => $"{variable.Key}={variable.Value}\0")) + "\0";
    }

    private static void Append(StringBuilder commandLine, string argument)
    {
        string quote = argument.Length == 0 || argument.AsSpan().ContainsAny(' ', '\t') ? "\"" : string.Empty;
        commandLine.Append(quote);
        int backslashes = AppendEscaped(commandLine, argument);
        commandLine.Append('\\', quote.Length == 0 ? 0 : backslashes).Append(quote);
    }

    // Returns how many backslashes end the argument.
    private static int AppendEscaped(StringBuilder commandLine, string argument)
    {
        int backslashes = 0;
        foreach (char character in argument)
        {
            // Backslashes count only before a quote, the closing one included: there each is doubled, and one more keeps a quote a character.
            if (character == '"')
            {
                commandLine.Append('\\', backslashes + 1);
            }

            commandLine.Append(character);
            backslashes = character == '\\' ? backslashes + 1 : 0;
        }

        return backslashes;
    }
}
