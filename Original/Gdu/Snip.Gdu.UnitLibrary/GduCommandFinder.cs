namespace Snip.Gdu;

/// <summary>
/// cobra's <c>Find</c> over gdu's command tree: the first word of the command line that is not a
/// flag or a flag's value names a subcommand (<c>help</c>, <c>completion</c> and its shells, the
/// hidden <c>__complete</c>), which is taken out of the arguments; anything else runs gdu itself.
/// </summary>
internal static class GduCommandFinder
{
    // At the time cobra looks for a subcommand, gdu's own flags are defined but -h/--help is not yet:
    // a flag that is not boolean (unknown ones too) takes the next argument as its value.
    private static readonly HashSet<string> RootBooleanFlags = new(StringComparer.Ordinal)
    {
        "archive-browsing", "collapse-path", "ctrl-c-quits", "enable-profiling", "exclusive-size",
        "follow-symlinks", "interactive", "mouse", "no-color", "no-confirm-quit", "no-cross", "no-delete",
        "no-hidden", "no-prefix", "no-progress", "no-spawn-shell", "no-unicode", "no-view-file",
        "non-interactive", "read-from-storage", "reverse-sort", "self-update", "sequential",
        "show-annexed-size", "show-apparent-size", "show-disks", "show-in-kib", "show-item-count",
        "show-mtime", "show-relative-size", "show-symlink-target", "si", "summarize", "version", "web",
        "web-open", "write-config",
    };

    private const string RootBooleanShorthands = "LcxHpunrAadkCMBsv";

    private static readonly Dictionary<string, GduCommandKind> Subcommands = new(StringComparer.Ordinal)
    {
        ["help"] = GduCommandKind.Help,
        ["completion"] = GduCommandKind.Completion,
        ["__complete"] = GduCommandKind.DynamicCompletion,
        ["__completeNoDesc"] = GduCommandKind.DynamicCompletionWithoutDescriptions,
    };

    /// <summary>Finds the command <paramref name="arguments"/> run and the arguments left for it.</summary>
    /// <param name="arguments">The arguments after <c>snip disk</c>.</param>
    public static GduCommandTarget Find(IReadOnlyList<string> arguments)
    {
        string? name = FirstCommandWord(arguments, RootBooleanFlags, RootBooleanShorthands);
        if (name is null || !Subcommands.TryGetValue(name, out GduCommandKind kind))
        {
            return new GduCommandTarget(GduCommandKind.Root, null, arguments);
        }

        IReadOnlyList<string> rest = WithoutFirst(arguments, name, RootBooleanFlags, RootBooleanShorthands);
        return kind == GduCommandKind.Completion ? FindShell(rest) : new GduCommandTarget(kind, null, rest);
    }

    private static GduCommandTarget FindShell(IReadOnlyList<string> arguments)
    {
        string? shell = FirstCommandWord(arguments, [], string.Empty);
        if (shell is null || !GduHelpTexts.Shells.Contains(shell, StringComparer.Ordinal))
        {
            return new GduCommandTarget(GduCommandKind.Completion, null, arguments);
        }

        return new GduCommandTarget(GduCommandKind.CompletionShell, shell, WithoutFirst(arguments, shell, [], string.Empty));
    }

    private static string? FirstCommandWord(IReadOnlyList<string> arguments, HashSet<string> booleanFlags, string booleanShorthands)
    {
        int position = CommandWordPositions(arguments, booleanFlags, booleanShorthands).DefaultIfEmpty(-1).First();
        return position < 0 ? null : arguments[position];
    }

    private static List<string> WithoutFirst(IReadOnlyList<string> arguments, string word, HashSet<string> booleanFlags, string booleanShorthands)
    {
        int position = CommandWordPositions(arguments, booleanFlags, booleanShorthands).First(index => arguments[index] == word);
        List<string> rest = [.. arguments];
        rest.RemoveAt(position);
        return rest;
    }

    // cobra's stripFlags: "--" ends the flags; "--name" and "-x" without "=" skip the next argument
    // unless the flag is boolean; any other word not starting with "-" is a command word.
    private static List<int> CommandWordPositions(IReadOnlyList<string> arguments, HashSet<string> booleanFlags, string booleanShorthands)
    {
        List<int> positions = [];
        for (int index = 0; index < arguments.Count && arguments[index] != "--"; index++)
        {
            string argument = arguments[index];
            if (TakesNextArgument(argument, booleanFlags, booleanShorthands))
            {
                index++;
            }
            else if (argument.Length > 0 && argument[0] != '-')
            {
                positions.Add(index);
            }
        }

        return positions;
    }

    private static bool TakesNextArgument(string argument, HashSet<string> booleanFlags, string booleanShorthands)
    {
        if (!argument.StartsWith('-') || argument.Contains('=', StringComparison.Ordinal))
        {
            return false;
        }

        if (argument.StartsWith("--", StringComparison.Ordinal))
        {
            return !booleanFlags.Contains(argument[2..]);
        }

        return argument.Length == 2 && !booleanShorthands.Contains(argument[1], StringComparison.Ordinal);
    }
}
