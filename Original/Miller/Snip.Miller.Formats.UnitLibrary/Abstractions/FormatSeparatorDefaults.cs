namespace Snip.Miller.Formats.Abstractions;

/// <summary>One format's default separators, used where the options name none.</summary>
/// <param name="FieldSeparator">The default field separator.</param>
/// <param name="PairSeparator">The default pair separator.</param>
/// <param name="RecordSeparator">The default record separator.</param>
/// <param name="AllowRepeatFieldSeparator">Whether runs of the field separator count as one by default.</param>
/// <param name="FieldSeparatorRegex">The field separator regular expression a reader uses when the options give no field separator, no <c>--repifs</c> and no regular expression; <see langword="null"/> when there is none.</param>
public sealed record FormatSeparatorDefaults(
    string FieldSeparator,
    string PairSeparator,
    string RecordSeparator,
    bool AllowRepeatFieldSeparator,
    string? FieldSeparatorRegex = null);
