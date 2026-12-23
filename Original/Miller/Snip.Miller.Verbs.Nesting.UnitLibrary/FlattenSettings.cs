namespace Snip.Miller.Verbs.Nesting;

/// <summary>What the flags of <c>flatten</c> and <c>unflatten</c>, which are the same, are read into.</summary>
internal sealed class FlattenSettings
{
    /// <summary>Gets the flags.</summary>
    public static IReadOnlyDictionary<string, VerbFlagHandler<FlattenSettings>> Flags { get; } = new Dictionary<string, VerbFlagHandler<FlattenSettings>>(StringComparer.Ordinal)
    {
        ["-f"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.FieldNames = names.ToHashSet(StringComparer.Ordinal)),
        ["-s"] = (settings, flag, cursor) => cursor.TakeText(flag, separator => settings.Separator = separator),
    };

    /// <summary>Gets the fields <c>-f</c> names, or <see langword="null"/> for every field.</summary>
    public IReadOnlySet<string>? FieldNames { get; private set; }

    private string Separator { get; set; } = string.Empty;

    /// <summary>Gives the separator <c>-s</c> names, or the run's own when it was not given or is empty.</summary>
    /// <param name="flattenSeparator">The run's separator (<c>--flatsep</c>).</param>
    /// <returns>The separator.</returns>
    public string SeparatorOr(string flattenSeparator) => this.Separator.Length == 0 ? flattenSeparator : this.Separator;
}
