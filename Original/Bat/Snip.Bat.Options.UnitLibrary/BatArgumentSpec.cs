namespace Snip.Bat.Options;

/// <summary>One argument of bat's clap command: its names, how it takes a value, and its rules.</summary>
/// <param name="Long">The long name without "--", which is also the argument's identity.</param>
/// <param name="Short">The short name, or null.</param>
/// <param name="Kind">How the argument takes values.</param>
internal sealed record BatArgumentSpec(string Long, char? Short, BatArgumentKind Kind)
{
    /// <summary>Gets the value name clap shows in angle brackets, or null for a flag.</summary>
    public string? ValueName { get; init; }

    /// <summary>Gets the only values the option accepts, in clap's order; empty when any value is allowed.</summary>
    public IReadOnlyList<string> PossibleValues { get; init; } = [];

    /// <summary>Gets a value indicating whether the value is a path.</summary>
    public bool IsPath { get; init; }

    /// <summary>Gets the value check: it returns clap's error text for a bad value, or null for a good one.</summary>
    public Func<string, string?>? Validate { get; init; }

    /// <summary>Gets a value indicating whether the argument is hidden from usage lines and suggestions.</summary>
    public bool Hidden { get; init; }

    /// <summary>Gets a value indicating whether the argument may be given more than once.</summary>
    public bool Repeatable { get; init; } = true;

    /// <summary>Gets a value indicating whether the parse ends as soon as the argument is given, so nothing after it is read or checked (clap's version and help actions).</summary>
    public bool EndsParse { get; init; }

    /// <summary>Gets a value indicating whether the option's value may start with '-'.</summary>
    public bool AllowHyphenValues { get; init; }

    /// <summary>Gets the visible long aliases, offered as suggestions.</summary>
    public IReadOnlyList<string> Aliases { get; init; } = [];

    /// <summary>Gets the hidden long aliases.</summary>
    public IReadOnlyList<string> HiddenAliases { get; init; } = [];

    /// <summary>Gets the arguments this one removes when it is given (clap's overrides_with).</summary>
    public IReadOnlyList<string> Overrides { get; init; } = [];

    /// <summary>Gets the arguments this one cannot be used with.</summary>
    public IReadOnlyList<string> ConflictsWith { get; init; } = [];

    /// <summary>Gets the argument that must be given with this one, unless one that cannot be used with it is given; or null.</summary>
    public string? Requires { get; init; }

    /// <summary>Gets the argument as clap names it in messages: "--name", "--name..." or "--name &lt;VALUE&gt;".</summary>
    public string Display => Kind switch
    {
        BatArgumentKind.Flag => "--" + Long,
        BatArgumentKind.Count => "--" + Long + "...",
        _ => $"--{Long} <{ValueName}>",
    };

    /// <summary>Gets a value indicating whether the argument takes a value.</summary>
    public bool TakesValue => Kind is BatArgumentKind.Value or BatArgumentKind.Append;

    /// <summary>Gets a value indicating whether clap takes an empty value for none given: for a path, and where only certain values are allowed.</summary>
    public bool RefusesEmptyValue => IsPath || PossibleValues.Count > 0;

    /// <summary>Returns whether the option's list of values allows <paramref name="value"/>.</summary>
    /// <param name="value">A value.</param>
    /// <returns>True when it is on the list or there is none.</returns>
    public bool IsPossible(string value) => PossibleValues.Count == 0 || PossibleValues.Contains(value);

    /// <summary>Returns whether the long name or one of the aliases is <paramref name="name"/>.</summary>
    /// <param name="name">A long name without "--".</param>
    /// <returns>True when the argument answers to the name.</returns>
    public bool AnswersToLong(string name) => Long == name || Aliases.Contains(name) || HiddenAliases.Contains(name);

    /// <summary>Returns whether this argument and <paramref name="other"/> cannot be used together.</summary>
    /// <param name="other">Another argument.</param>
    /// <returns>True when either names the other in its conflicts.</returns>
    public bool ConflictsWithArgument(BatArgumentSpec other) => ConflictsWith.Contains(other.Long) || other.ConflictsWith.Contains(Long);

    /// <summary>Returns whether giving this argument removes <paramref name="other"/>.</summary>
    /// <param name="other">Another argument already given.</param>
    /// <returns>True when either overrides the other.</returns>
    public bool OverridesArgument(BatArgumentSpec other) => Overrides.Contains(other.Long) || other.Overrides.Contains(Long);
}
