namespace Snip.Eza.Options;

/// <summary>Reads eza's command line as its argument parser (clap) does: options, values, FILE arguments, then the conflicts between options.</summary>
/// <param name="programName">The program name eza's usage lines start with.</param>
/// <param name="windowsRules">True to take the options of eza's Windows build, false for its Linux and macOS build.</param>
internal sealed class EzaArgumentReader(string programName, bool windowsRules)
{
    private readonly EzaOptionTable _table = EzaOptionTable.For(windowsRules);
    private readonly EzaParsedArguments _parsed = new();
    private EzaOptionSpec? _pending;
    private bool _filesOnly;
    private bool _stopped;

    /// <summary>Reads the arguments.</summary>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <returns>What they gave; reading stops at <c>--help</c> or <c>--version</c>.</returns>
    /// <exception cref="EzaCommandLineException">eza refuses the command line.</exception>
    public EzaParsedArguments Read(IReadOnlyList<string> arguments)
    {
        foreach (string argument in arguments)
        {
            ReadArgument(argument);
            if (_stopped)
            {
                return _parsed;
            }
        }

        if (_pending is { Kind: EzaOptionKind.Value })
        {
            throw EzaUsageErrors.MissingValue(_pending);
        }

        CheckConflicts();
        return _parsed;
    }

    private string PlainUsage => $"{programName} [OPTIONS] [FILE]...";

    private void ReadArgument(string argument)
    {
        if (_filesOnly)
        {
            _parsed.AddFile(argument);
            return;
        }

        bool optionLike = argument.Length > 1 && argument[0] == '-';
        if (_pending is not null && TakePendingValue(argument, optionLike))
        {
            return;
        }

        ReadNewArgument(argument, optionLike);
    }

    private void ReadNewArgument(string argument, bool optionLike)
    {
        if (argument == "--")
        {
            _filesOnly = true;
        }
        else if (!optionLike)
        {
            _parsed.AddFile(argument);
        }
        else if (argument.StartsWith("--", StringComparison.Ordinal))
        {
            ReadLong(argument[2..]);
        }
        else
        {
            ReadShort(argument);
        }
    }

    private bool TakePendingValue(string argument, bool optionLike)
    {
        EzaOptionSpec pending = _pending!;
        if (optionLike)
        {
            _pending = null;
            if (pending.Kind == EzaOptionKind.Value)
            {
                FailOnUnknownOption(argument);
                throw EzaUsageErrors.MissingValue(pending);
            }

            return false;
        }

        if (pending.Kind == EzaOptionKind.Value)
        {
            _parsed.Use(pending);
        }

        AddValues(pending, argument);
        if (pending.Kind != EzaOptionKind.MultiValue)
        {
            _pending = null;
        }

        return true;
    }

    private void FailOnUnknownOption(string argument)
    {
        if (argument.StartsWith("--", StringComparison.Ordinal))
        {
            string name = argument[2..].Split('=')[0];
            if (name.Length > 0)
            {
                FindLong(name);
            }
        }
        else
        {
            FindShort(argument[1]);
        }
    }

    private void ReadLong(string body)
    {
        string[] parts = body.Split('=', 2);
        EzaOptionSpec spec = FindLong(parts[0]);
        if (parts.Length == 1)
        {
            ReadLongWithoutValue(spec);
        }
        else
        {
            ReadLongWithValue(spec, parts[1]);
        }
    }

    private void ReadLongWithoutValue(EzaOptionSpec spec)
    {
        UseUnlessValuePending(spec, true);
        StopOn(spec);
        if (spec.TakesValue && spec.Kind != EzaOptionKind.EqualsValue)
        {
            _pending = spec;
        }
    }

    private void ReadLongWithValue(EzaOptionSpec spec, string value)
    {
        _parsed.Use(spec);
        if (!spec.TakesValue)
        {
            throw EzaUsageErrors.UnexpectedValue(value, spec, _parsed.UsageLine(programName, [], null));
        }

        AddValues(spec, value);
    }

    // clap names a required-value option as used only once its value arrives; the others from the start.
    private void UseUnlessValuePending(EzaOptionSpec spec, bool valuePending)
    {
        if (!valuePending || spec.Kind != EzaOptionKind.Value)
        {
            _parsed.Use(spec);
        }
    }

    private void ReadShort(string argument)
    {
        for (int index = 1; index < argument.Length && !_stopped; index++)
        {
            EzaOptionSpec spec = FindShort(argument[index]);
            if (spec.TakesValue)
            {
                TakeShortValue(spec, argument[(index + 1)..]);
                return;
            }

            _parsed.Use(spec);
            StopOn(spec);
        }
    }

    private void TakeShortValue(EzaOptionSpec spec, string rest)
    {
        UseUnlessValuePending(spec, rest.Length == 0);
        if (rest.Length == 0)
        {
            _pending = spec;
        }
        else
        {
            AddValues(spec, rest.StartsWith('=') ? rest[1..] : rest);
        }
    }

    private void StopOn(EzaOptionSpec spec) =>
        _stopped = spec.Kind is EzaOptionKind.Help or EzaOptionKind.Version;

    private void AddValues(EzaOptionSpec spec, string text)
    {
        string[] values = spec.Kind == EzaOptionKind.MultiValue ? text.Split(',') : [text];
        foreach (string value in values)
        {
            EzaValueChecks.Check(spec, value);
            _parsed.AddValue(spec, value);
        }
    }

    private EzaOptionSpec FindLong(string name)
    {
        EzaOptionSpec? spec = _table.FindLong(name);
        if (spec is null)
        {
            EzaOptionSpec? suggestion = SimilarOption(name);
            string usage = suggestion is null ? PlainUsage : _parsed.UsageLine(programName, [], suggestion);
            throw EzaUsageErrors.UnknownArgument($"--{name}", suggestion, usage);
        }

        return spec;
    }

    private EzaOptionSpec FindShort(char name) =>
        _table.FindShort(name) ?? throw EzaUsageErrors.UnknownArgument($"-{name}", null, PlainUsage);

    private EzaOptionSpec? SimilarOption(string name)
    {
        string? suggestion = EzaValueChecks.Suggest(name, _table.Options.Select(spec => spec.Long));
        return suggestion is null ? null : _table.FindLong(suggestion);
    }

    private void CheckConflicts()
    {
        foreach (EzaOptionSpec spec in _parsed.Used)
        {
            List<EzaOptionSpec> others = [.. _parsed.Used.Where(other => EzaOptionTable.Conflict(spec, other))];
            if (others.Count > 0)
            {
                throw EzaUsageErrors.Conflict(spec, others, _parsed.UsageLine(programName, others, null));
            }
        }
    }
}
