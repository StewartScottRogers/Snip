namespace Snip.Ripgrep.Options.Flags;

/// <summary>Applies arguments to settings the way ripgrep's lexer reads them: long flags with <c>=</c> or a
/// following value, short clusters, <c>--x</c> as <c>-x</c>, and <c>--</c> ending the flags.</summary>
internal static class RipgrepArgumentApplier
{
    /// <summary>Returns the settings with every argument applied; positionals are added as paths.</summary>
    public static RipgrepSettings Apply(RipgrepSettings settings, IReadOnlyList<string> arguments)
    {
        Queue<string> pending = new(arguments);
        while (pending.TryDequeue(out string? argument))
        {
            settings = ApplyArgument(settings, argument, pending);
        }

        return settings;
    }

    private static RipgrepSettings ApplyArgument(RipgrepSettings settings, string argument, Queue<string> pending) =>
        argument == "--" ? AddRemainingPaths(settings, pending)
        : argument.StartsWith("--", StringComparison.Ordinal) ? ApplyLong(settings, argument[2..], pending)
        : argument.Length > 1 && argument[0] == '-' ? ApplyShortCluster(settings, argument, pending)
        : AddPath(settings, argument);

    private static RipgrepSettings AddRemainingPaths(RipgrepSettings settings, Queue<string> pending)
    {
        while (pending.TryDequeue(out string? path))
        {
            settings = AddPath(settings, path);
        }

        return settings;
    }

    private static RipgrepSettings AddPath(RipgrepSettings settings, string path) =>
        settings with { PathSources = [.. settings.PathSources, new(RipgrepPathSourceKind.Path, path)] };

    private static RipgrepSettings ApplyLong(RipgrepSettings settings, string body, Queue<string> pending)
    {
        int equals = body.IndexOf('=', StringComparison.Ordinal);
        string name = equals < 0 ? body : body[..equals];
        string? inlineValue = equals < 0 ? null : body[(equals + 1)..];
        RipgrepFlag? flag = RipgrepFlagCatalogue.FindLong(name);
        if (flag is not null)
        {
            return ApplyFlag(settings, flag, "--" + name, inlineValue, pending);
        }

        RipgrepFlag? shortFlag = name.Length == 1 ? RipgrepFlagCatalogue.FindShort(name[0]) : null;
        return shortFlag is not null
            ? ApplyFlag(settings, shortFlag, "-" + name, inlineValue, pending)
            : throw new RipgrepCommandLineException($"unrecognized flag --{name}");
    }

    private static RipgrepSettings ApplyShortCluster(RipgrepSettings settings, string argument, Queue<string> pending)
    {
        for (int index = 1; index < argument.Length; index++)
        {
            char letter = argument[index];
            RipgrepFlag flag = FindShortOrThrow(letter);
            string rest = argument[(index + 1)..];
            if (flag.TakesValue || rest.StartsWith('='))
            {
                return ApplyFlag(settings, flag, "-" + letter, InlineValue(rest), pending);
            }

            settings = ApplyFlag(settings, flag, "-" + letter, null, pending);
        }

        return settings;
    }

    private static RipgrepFlag FindShortOrThrow(char letter) =>
        RipgrepFlagCatalogue.FindShort(letter) ?? throw new RipgrepCommandLineException($"unrecognized flag -{letter}");

    private static string? InlineValue(string rest) =>
        rest.Length == 0 ? null : rest.StartsWith('=') ? rest[1..] : rest;

    private static RipgrepSettings ApplyFlag(RipgrepSettings settings, RipgrepFlag flag, string written, string? inlineValue, Queue<string> pending)
    {
        if (!flag.TakesValue)
        {
            return inlineValue is null
                ? Invoke(settings, flag, written, string.Empty)
                : throw new RipgrepCommandLineException(
                    $"invalid CLI arguments: unexpected argument for option '{written}': \"{inlineValue.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)}\"");
        }

        string value = inlineValue ?? (pending.TryDequeue(out string? next)
            ? next
            : throw new RipgrepCommandLineException($"missing value for flag {written}: missing argument for option '{written}'"));
        return Invoke(settings, flag, written, value);
    }

    private static RipgrepSettings Invoke(RipgrepSettings settings, RipgrepFlag flag, string written, string value)
    {
        try
        {
            return flag.Apply(settings, value);
        }
        catch (RipgrepFlagValueException exception)
        {
            throw new RipgrepCommandLineException($"error parsing flag {written}: {exception.Message}") { Advice = exception.Advice };
        }
    }
}
