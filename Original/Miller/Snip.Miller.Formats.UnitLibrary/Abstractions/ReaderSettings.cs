using System.Globalization;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>A line-oriented reader's options with the format's defaults filled in and its separators compiled.</summary>
internal sealed class ReaderSettings
{
    private readonly bool leadingZeroIsOctal;
    private readonly bool dedupeFieldNames;

    private ReaderSettings(RecordReaderOptions options, FormatSeparatorDefaults defaults)
    {
        this.Fields = FieldSplitter(options, defaults);
        this.Pairs = options.PairSeparatorRegex is not null
            ? SeparatorSplitter.AtRegex(options.PairSeparatorRegex)
            : SeparatorSplitter.AtText(options.PairSeparator ?? defaults.PairSeparator, allowRepeat: false);
        this.RecordSeparator = options.RecordSeparator ?? defaults.RecordSeparator;
        this.Comments = options.Comments;
        this.CommentPrefix = options.CommentPrefix;
        this.leadingZeroIsOctal = options.LeadingZeroIsOctal;
        this.dedupeFieldNames = options.DedupeFieldNames;
    }

    /// <summary>Gets the splitter between fields.</summary>
    public SeparatorSplitter Fields { get; }

    /// <summary>Gets the splitter between a field's name and value.</summary>
    public SeparatorSplitter Pairs { get; }

    /// <summary>Gets the record separator.</summary>
    public string RecordSeparator { get; }

    /// <summary>Gets what happens to comment lines.</summary>
    public CommentHandling Comments { get; }

    /// <summary>Gets the prefix that marks a comment line.</summary>
    public string CommentPrefix { get; }

    /// <summary>Fills in the format's defaults and compiles the separators.</summary>
    /// <param name="options">The options.</param>
    /// <param name="defaults">The format's defaults.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="MillerFormatException">A separator regular expression does not parse.</exception>
    public static ReaderSettings Resolve(RecordReaderOptions options, FormatSeparatorDefaults defaults)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(defaults);
        return new ReaderSettings(options, defaults);
    }

    /// <summary>Gives a field's position from 1 as its name, for a field with no name.</summary>
    /// <param name="index">The field's index from 0.</param>
    /// <returns>The name.</returns>
    public static string PositionalName(int index) => (index + 1).ToString(CultureInfo.InvariantCulture);

    /// <summary>Infers a field's value from its text, as Miller does for data from files.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The value.</returns>
    public MillerValue InferValue(string text) => MillerValue.InferFromText(text, this.leadingZeroIsOctal);

    /// <summary>Adds a field to a record; a name already there gets the first free <c>_2</c>, <c>_3</c>... suffix, or is overwritten in place when field names are not deduplicated.</summary>
    /// <param name="record">The record.</param>
    /// <param name="name">The field name.</param>
    /// <param name="value">The value.</param>
    public void PutField(MillerMap record, string name, MillerValue value)
    {
        string unique = name;
        for (int suffix = 2; this.dedupeFieldNames && record.Contains(unique); suffix++)
        {
            unique = string.Concat(name, "_", suffix.ToString(CultureInfo.InvariantCulture));
        }

        record.Put(unique, value);
    }

    /// <summary>Chooses the field splitter: the regular expression when one is given, else the format's default regular expression when neither a separator nor <c>--repifs</c> is given, else the literal separator.</summary>
    private static SeparatorSplitter FieldSplitter(RecordReaderOptions options, FormatSeparatorDefaults defaults)
    {
        string? pattern = options.FieldSeparatorRegex ?? DefaultFieldSeparatorRegex(options, defaults);
        return pattern is not null
            ? SeparatorSplitter.AtRegex(pattern)
            : SeparatorSplitter.AtText(options.FieldSeparator ?? defaults.FieldSeparator, options.AllowRepeatFieldSeparator ?? defaults.AllowRepeatFieldSeparator);
    }

    /// <summary>Gives the format's default field separator regular expression when the options give neither a field separator nor <c>--repifs</c>.</summary>
    private static string? DefaultFieldSeparatorRegex(RecordReaderOptions options, FormatSeparatorDefaults defaults) =>
        options.FieldSeparator is null && options.AllowRepeatFieldSeparator is null ? defaults.FieldSeparatorRegex : null;
}
