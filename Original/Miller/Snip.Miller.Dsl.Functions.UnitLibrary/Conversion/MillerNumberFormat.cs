namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// One of Miller's <c>fmtnum</c> formats, chosen as <c>pkg/mlrval/mlrval_format.go</c>'s
/// <c>newFormatter</c> chooses it from the verb after the one <c>%</c>: C's <c>l</c> and <c>ll</c>
/// modifiers are dropped, <c>%i</c>, <c>%u</c>, <c>%U</c> and <c>%D</c> become <c>%d</c>, <c>%_d</c> and
/// <c>%_f</c> group thousands, and any other verb formats the number's text with Go's string verbs.
/// </summary>
internal sealed class MillerNumberFormat
{
    private const string FormatSpecifierCharacters = "+-# 0123456789.";
    private const string ModifiedVerbs = "diuUDxXoObeEfFgG";
    private const string DecimalSynonyms = "iuUD";

    private static readonly Dictionary<char, MillerNumberFormatKind> UnseparatedKinds = new()
    {
        ['d'] = MillerNumberFormatKind.Int,
        ['x'] = MillerNumberFormatKind.Int,
        ['X'] = MillerNumberFormatKind.Int,
        ['o'] = MillerNumberFormatKind.Int,
        ['O'] = MillerNumberFormatKind.Int,
        ['b'] = MillerNumberFormatKind.Int,
        ['f'] = MillerNumberFormatKind.Float,
        ['F'] = MillerNumberFormatKind.Float,
        ['e'] = MillerNumberFormatKind.Float,
        ['E'] = MillerNumberFormatKind.Float,
        ['g'] = MillerNumberFormatKind.Float,
        ['G'] = MillerNumberFormatKind.Float,
    };

    private readonly MillerNumberFormatKind kind;
    private readonly string goFormat;

    private MillerNumberFormat(MillerNumberFormatKind kind, string goFormat)
    {
        this.kind = kind;
        this.goFormat = goFormat;
    }

    /// <summary>Chooses the format for <paramref name="userFormat"/>, which must have exactly one <c>%</c>.</summary>
    /// <param name="userFormat">The format as the program gave it.</param>
    /// <returns>The format, or <see langword="null"/> when the text has no <c>%</c> or more than one.</returns>
    public static MillerNumberFormat? TryCreate(string userFormat)
    {
        if (userFormat.Count(character => character == '%') != 1)
        {
            return null;
        }

        int percentAt = userFormat.IndexOf('%', StringComparison.Ordinal);
        string rest = userFormat[(percentAt + 1)..];
        int specifierLength = SpecifierLength(rest);

        string specifier = rest[..specifierLength];
        rest = rest[specifierLength..];
        bool separated = rest.StartsWith('_');
        rest = NormalizeVerb(separated ? rest[1..] : rest);
        MillerNumberFormatKind kind = KindOf(rest, separated);
        return kind == MillerNumberFormatKind.Text
            ? new(kind, userFormat)
            : new(kind, userFormat[..(percentAt + 1)] + specifier + rest);
    }

    /// <summary>Says why <see cref="TryCreate"/> refuses a format, in the line Miller prints for it.</summary>
    /// <param name="userFormat">A format with no <c>%</c> or more than one.</param>
    /// <returns>The line, without its line feed.</returns>
    public static string DescribeUnhandled(string userFormat)
    {
        string reason = userFormat.Contains('%', StringComparison.Ordinal) ? "needs no \"%\" after the first" : "no leading \"%\"";
        return $"mlr: unhandled format string \"{userFormat}\": {reason}";
    }

    /// <summary>
    /// Gets the longest that this format can make a number on its own account: the length of the format, or a width or precision in it.
    /// Zero for a format that is not a number's, of which <see cref="FormatFloat"/> takes nothing.
    /// </summary>
    public int LongestPart
    {
        get
        {
            if (this.kind == MillerNumberFormatKind.Text)
            {
                return 0;
            }

            GoFormatDirective directive = GoFormatDirective.Parse(this.goFormat, this.goFormat.IndexOf('%', StringComparison.Ordinal) + 1, out _);
            return Math.Max(this.goFormat.Length, Math.Max(directive.Width.GetValueOrDefault(), directive.Precision.GetValueOrDefault()));
        }
    }

    /// <summary>Formats an int or a float; the result is typed as Miller infers it from the formatted text.</summary>
    /// <param name="number">An int or a float.</param>
    /// <returns>The formatted value.</returns>
    public MillerValue Format(MillerValue number) => this.kind switch
    {
        MillerNumberFormatKind.Int or MillerNumberFormatKind.GroupedInt => IntegerResult(GoSprintf.FormatInteger(this.goFormat, AsInteger(number), this.kind == MillerNumberFormatKind.GroupedInt, number.Kind == MillerValueKind.Int ? "int64" : "int")),
        MillerNumberFormatKind.Float or MillerNumberFormatKind.GroupedFloat => FloatResult(GoSprintf.FormatFloat(this.goFormat, AsFloat(number), this.kind == MillerNumberFormatKind.GroupedFloat)),
        _ => MillerValue.FromString(GoSprintf.FormatString(this.goFormat, MillerValueText.Format(number))),
    };

    /// <summary>
    /// Formats a float as <c>--ofmt</c> does: as <see cref="Format"/> does, but a format that is not a number's gives only the float's
    /// shortest digits, with an exponent for a large or small one (Go's <c>strconv.FormatFloat(f, 'g', -1, 64)</c>).
    /// </summary>
    /// <param name="number">The float.</param>
    /// <returns>The text.</returns>
    public string FormatFloat(double number) => this.kind switch
    {
        MillerNumberFormatKind.Int or MillerNumberFormatKind.GroupedInt => GoSprintf.FormatInteger(this.goFormat, TypeCastFunctions.TruncateToInt(number), this.kind == MillerNumberFormatKind.GroupedInt, "int"),
        MillerNumberFormatKind.Float or MillerNumberFormatKind.GroupedFloat => GoSprintf.FormatFloat(this.goFormat, number, this.kind == MillerNumberFormatKind.GroupedFloat),
        _ => GoNumberDirectives.FormatFloat(number, 'g', new GoFormatDirective(), grouped: false),
    };

    private static int SpecifierLength(string rest)
    {
        int length = 0;
        while (length < rest.Length && FormatSpecifierCharacters.Contains(rest[length], StringComparison.Ordinal))
        {
            length++;
        }

        return length;
    }

    private static string NormalizeVerb(string rest)
    {
        string unmodified = rest.TrimStart('l');
        bool modifierDropped = unmodified != rest && unmodified.Length > 0 && ModifiedVerbs.Contains(unmodified[0], StringComparison.Ordinal);
        return SynonymToD(modifierDropped ? unmodified : rest);
    }

    private static string SynonymToD(string rest) =>
        rest.Length > 0 && DecimalSynonyms.Contains(rest[0], StringComparison.Ordinal) ? "d" + rest[1..] : rest;

    private static MillerNumberFormatKind KindOf(string rest, bool separated)
    {
        string verb = rest.Length == 0 ? string.Empty : rest[..1];
        if (separated)
        {
            return verb switch
            {
                "d" => MillerNumberFormatKind.GroupedInt,
                "f" => MillerNumberFormatKind.GroupedFloat,
                _ => MillerNumberFormatKind.Text,
            };
        }

        return verb.Length == 0 ? MillerNumberFormatKind.Text : UnseparatedKinds.GetValueOrDefault(verb[0], MillerNumberFormatKind.Text);
    }

    private static long AsInteger(MillerValue number) =>
        number.Kind == MillerValueKind.Int ? number.IntValue : TypeCastFunctions.TruncateToInt(number.FloatValue);

    private static double AsFloat(MillerValue number) =>
        number.Kind == MillerValueKind.Int ? number.IntValue : number.FloatValue;

    /// <summary>Miller's <c>TryFromIntString</c>: an int when Go reads the text as one, otherwise a string.</summary>
    private static MillerValue IntegerResult(string text) =>
        MillerIntegerText.TryParse(text, out _) ? MillerValue.InferFromText(text, leadingZeroIsOctal: true) : MillerValue.FromString(text);

    /// <summary>
    /// Miller's <c>TryFromFloatString</c>: a float when Go reads the text as one, otherwise a string. Text
    /// that inference would call an int (<c>4</c>, <c>+Inf</c>) is a float when it is how a float prints.
    /// </summary>
    private static MillerValue FloatResult(string text)
    {
        if (!MillerFloatText.TryParse(text, out double value))
        {
            return MillerValue.FromString(text);
        }

        MillerValue inferred = MillerValue.InferFromText(text);
        return inferred.Kind != MillerValueKind.Float && MillerNumberFormatter.FormatFloat(value) == text
            ? MillerValue.FromFloat(value)
            : inferred;
    }
}
