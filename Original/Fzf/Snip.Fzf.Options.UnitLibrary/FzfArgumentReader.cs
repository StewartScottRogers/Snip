namespace Snip.Fzf.Options;

/// <summary>Applies one list of fzf arguments to the options, in order, as fzf's option parser reads them.</summary>
internal static class FzfArgumentReader
{
    /// <summary>Applies <paramref name="arguments"/> to <paramref name="options"/>, or fails with fzf's message.</summary>
    public static FzfOptions Apply(FzfOptions options, IReadOnlyList<string> arguments, Func<string, bool> directoryExists)
    {
        for (int i = 0; i < arguments.Count; i++)
        {
            options = ApplyArgument(options, arguments, directoryExists, ref i);
        }

        return options;
    }

    private static FzfOptions ApplyArgument(FzfOptions options, IReadOnlyList<string> arguments, Func<string, bool> directoryExists, ref int index)
    {
        string argument = arguments[index];
        if (argument == "--")
        {
            return options;
        }

        if (argument.StartsWith("--", StringComparison.Ordinal))
        {
            return ApplyLong(options, arguments, directoryExists, ref index);
        }

        if (FzfOptionTable.Short.TryGetValue(argument, out FzfOptionSpec? spec))
        {
            return ApplyWithoutAttachedValue(options, spec, arguments, directoryExists, ref index);
        }

        return ApplyShortWithAttachedValue(options, argument);
    }

    private static FzfOptions ApplyLong(FzfOptions options, IReadOnlyList<string> arguments, Func<string, bool> directoryExists, ref int index)
    {
        string argument = arguments[index];
        int equals = argument.IndexOf('=', StringComparison.Ordinal);
        string name = equals < 0 ? argument : argument[..equals];
        if (!FzfOptionTable.Long.TryGetValue(name[2..], out FzfOptionSpec? spec))
        {
            throw new FzfOptionsException($"unknown option: {name}");
        }

        if (equals < 0)
        {
            return ApplyWithoutAttachedValue(options, spec, arguments, directoryExists, ref index);
        }

        string value = argument[(equals + 1)..];
        return spec.Kind == FzfValueKind.ValueList
            ? ApplyAttachedDirectory(options, spec, value, arguments, directoryExists, ref index)
            : ApplyAttachedValue(options, spec, name, value);
    }

    /// <summary>
    /// Applies <c>--walker-root=DIR</c>: as fzf does, DIR is taken whether or not it exists, and the following
    /// arguments that name directories are taken with it.
    /// </summary>
    private static FzfOptions ApplyAttachedDirectory(FzfOptions options, FzfOptionSpec spec, string directory, IReadOnlyList<string> arguments, Func<string, bool> directoryExists, ref int index)
    {
        List<string> following = FollowingDirectories(arguments, index, directoryExists);
        index += following.Count;
        return spec.Apply(options, string.Join('\n', following.Prepend(directory)));
    }

    private static FzfOptions ApplyShortWithAttachedValue(FzfOptions options, string argument)
    {
        bool known = argument.Length > 2 && FzfOptionTable.Short.TryGetValue(argument[..2], out FzfOptionSpec? spec)
            && spec.Kind is FzfValueKind.Required or FzfValueKind.OptionalInteger;
        if (!known)
        {
            throw new FzfOptionsException($"unknown option: {argument}");
        }

        FzfOptionSpec attached = FzfOptionTable.Short[argument[..2]];
        return ApplyAttachedValue(options, attached, argument[..2], argument[2..]);
    }

    private static FzfOptions ApplyAttachedValue(FzfOptions options, FzfOptionSpec spec, string name, string value)
    {
        if (spec.Kind == FzfValueKind.Flag)
        {
            throw new FzfOptionsException($"unexpected value for {name}: {value}");
        }

        if (spec.Kind == FzfValueKind.OptionalInteger)
        {
            FzfValueChecks.ParseInteger(value);
        }

        return spec.Apply(options, value);
    }

    private static FzfOptions ApplyWithoutAttachedValue(FzfOptions options, FzfOptionSpec spec, IReadOnlyList<string> arguments, Func<string, bool> directoryExists, ref int index)
    {
        string? next = index + 1 < arguments.Count ? arguments[index + 1] : null;
        string? value = TakeValue(spec, arguments, index, next, directoryExists);
        index += CountConsumed(spec.Kind, value);
        return spec.Apply(options, value);
    }

    private static string? TakeValue(FzfOptionSpec spec, IReadOnlyList<string> arguments, int index, string? next, Func<string, bool> directoryExists) => spec.Kind switch
    {
        FzfValueKind.Required => next ?? throw new FzfOptionsException(spec.MissingMessage),
        FzfValueKind.OptionalString => OptionalString(next),
        FzfValueKind.OptionalInteger => OptionalInteger(next),
        FzfValueKind.ValueList => TakeDirectories(arguments, index, spec.MissingMessage, directoryExists),
        _ => null,
    };

    private static string? OptionalInteger(string? next) =>
        FzfValueChecks.TryParseInteger(next ?? string.Empty) is null ? null : next;

    private static string? OptionalString(string? next) =>
        next is null || next.StartsWith('-') || next.StartsWith('+') ? null : next;

    private static int CountConsumed(FzfValueKind kind, string? value) => (kind, value) switch
    {
        (_, null) => 0,
        (FzfValueKind.ValueList, _) => value.Split('\n').Length,
        _ => 1,
    };

    private static string TakeDirectories(IReadOnlyList<string> arguments, int index, string missingMessage, Func<string, bool> directoryExists)
    {
        List<string> values = FollowingDirectories(arguments, index, directoryExists);
        return values.Count > 0 ? string.Join('\n', values) : throw new FzfOptionsException(missingMessage);
    }

    private static List<string> FollowingDirectories(IReadOnlyList<string> arguments, int index, Func<string, bool> directoryExists)
    {
        List<string> directories = [];
        for (int i = index + 1; i < arguments.Count && directoryExists(arguments[i]); i++)
        {
            directories.Add(arguments[i]);
        }

        return directories;
    }
}
