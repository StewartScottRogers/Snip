namespace Snip.Bat.Wildcards;

/// <summary>Splits a command line of Windows into arguments as bat does (<c>CommandLineWParser</c> of the crate wild 2.2.1, src/parser.rs, MIT),
/// which knows for each character whether it was quoted. In a few odd places it splits otherwise than .NET does, and bat's way counts.</summary>
/// <param name="line">The command line, from the first argument on.</param>
internal sealed class WindowsCommandLineReader(string line)
{
    private int position;

    /// <summary>Reads the next argument.</summary>
    /// <returns>The argument, or <see langword="null"/> at the end.</returns>
    public CommandLineArgument? Next()
    {
        SkipBlanks();
        if (position == line.Length)
        {
            return null;
        }

        CommandLineArgument argument = new();
        bool? isQuoted = false;
        while (isQuoted is bool quoted && position < line.Length)
        {
            isQuoted = Read(argument, quoted);
        }

        return argument;
    }

    private void SkipBlanks()
    {
        while (IsAt(' ') || IsAt('\t'))
        {
            position++;
        }
    }

    private bool IsAt(char character) => position < line.Length && line[position] == character;

    // This and each of the three below gives whether what follows is quoted, or null at the end of the argument.
    private bool? Read(CommandLineArgument argument, bool isQuoted) => line[position] switch
    {
        '\\' => ReadBackslashes(argument, isQuoted),
        '"' => ReadQuote(argument, isQuoted),
        _ => ReadOther(argument, isQuoted),
    };

    private bool? ReadOther(CommandLineArgument argument, bool isQuoted)
    {
        char character = line[position++];
        if (!isQuoted && character is ' ' or '\t')
        {
            return null;
        }

        argument.Add(character, isQuoted);
        return isQuoted;
    }

    private bool? ReadQuote(CommandLineArgument argument, bool isQuoted)
    {
        position++;
        if (!isQuoted)
        {
            return true;
        }

        if (IsAt('"') || IsAt('\\'))
        {
            argument.Add(line[position], isQuoted: true); // A doubled quote is one, and ends the quoted part. A backslash here escapes nothing.
            position++;
        }

        return false;
    }

    private bool? ReadBackslashes(CommandLineArgument argument, bool isQuoted)
    {
        int start = position;
        while (IsAt('\\'))
        {
            position++;
        }

        int count = position - start;
        if (!IsAt('"'))
        {
            AddBackslashes(argument, count, isQuoted);
            return isQuoted;
        }

        AddBackslashes(argument, count / 2, isQuoted);
        position++;
        if (count % 2 == 1)
        {
            argument.Add('"', isQuoted);
            return isQuoted;
        }

        return isQuoted ? null : false; // wild ends the argument at a closing quote behind paired backslashes, whatever follows.
    }

    private static void AddBackslashes(CommandLineArgument argument, int count, bool isQuoted)
    {
        for (int i = 0; i < count; i++)
        {
            argument.Add('\\', isQuoted);
        }
    }
}
