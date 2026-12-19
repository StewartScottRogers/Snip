using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Locales;

namespace Snip.Csvkit.Agate.Types.Values;

/// <summary>agate's <c>Number</c> data type (<c>agate/data_types/number.py</c>), casting to <see cref="PythonDecimal"/>.</summary>
public sealed class AgateNumber : AgateDataType
{
    /// <summary>
    /// Ports <c>Number.__init__</c> (number.py, lines 35-52): the locale is always parsed, so an unknown one
    /// fails even when both symbols are given; the group and decimal symbols are the locale's unless given (an empty one counts as not given, as Python's <c>or</c> reads it).
    /// </summary>
    /// <param name="locale">The locale whose symbols are used, <c>en_US</c> by default.</param>
    /// <param name="groupSymbol">The group symbol, overriding the locale's.</param>
    /// <param name="decimalSymbol">The decimal symbol, overriding the locale's.</param>
    /// <param name="currencySymbols">The currency symbols stripped, or <see langword="null"/> for <see cref="DefaultCurrencySymbols"/>.</param>
    /// <param name="noLeadingZeroes">Whether a leading zero is refused (<c>no_leading_zeroes</c>).</param>
    /// <param name="nullValues">The null values, or <see langword="null"/> for <see cref="AgateNullValues.Default"/>.</param>
    public AgateNumber(
        string locale = AgateNumberLocale.Default,
        string? groupSymbol = null,
        string? decimalSymbol = null,
        IEnumerable<string>? currencySymbols = null,
        bool noLeadingZeroes = false,
        IEnumerable<string>? nullValues = null)
        : base(nullValues)
    {
        CurrencySymbols = [.. currencySymbols ?? DefaultCurrencySymbols];
        NoLeadingZeroes = noLeadingZeroes;
        BabelNumberSymbols symbols = AgateNumberLocale.NumberSymbolsOf(locale);
        GroupSymbol = string.IsNullOrEmpty(groupSymbol) ? symbols.Group : groupSymbol;
        DecimalSymbol = string.IsNullOrEmpty(decimalSymbol) ? symbols.Decimal : decimalSymbol;
    }

    /// <summary>Gets <c>DEFAULT_CURRENCY_SYMBOLS</c> (number.py, lines 10-11).</summary>
    public static IReadOnlyList<string> DefaultCurrencySymbols { get; } =
        ["\u060B", "$", "\u0192", "\u17DB", "\u00A5", "\u20A1", "\u20B1", "\u00A3", "\u20AC", "\u00A2", "\uFDFC", "\u20AA", "\u20A9", "\u20AD", "\u20AE", "\u20A6", "\u0E3F", "\u20A4", "\u20AB"];

    /// <summary>Gets the currency symbols stripped from both ends.</summary>
    public IReadOnlyList<string> CurrencySymbols { get; }

    /// <summary>Gets a value indicating whether a leading zero is refused.</summary>
    public bool NoLeadingZeroes { get; }

    /// <summary>Gets the group symbol removed from a number.</summary>
    public string GroupSymbol { get; }

    /// <summary>Gets the decimal symbol read as a point.</summary>
    public string DecimalSymbol { get; }

    /// <summary>
    /// Ports <c>Number.cast</c> for a string (number.py, lines 54-106): strip; a null value is <c>None</c>;
    /// strip <c>%</c>; take one leading <c>-</c> as the sign; strip each currency symbol; remove the group
    /// symbol; read the decimal symbol as a point; then <c>Decimal(d) * sign</c>.
    /// </summary>
    /// <param name="value">The value, <see langword="null"/> for <c>None</c>.</param>
    /// <returns>A <see cref="PythonDecimal"/>, or <see langword="null"/> for <c>None</c>.</returns>
    /// <exception cref="AgateCastException">The text is not a number.</exception>
    /// <exception cref="PythonException"><c>decimal.Overflow</c>, which agate does not catch, past <c>Emax</c>.</exception>
    public override object? Cast(string? value)
    {
        if (value is null)
        {
            return null;
        }

        string text = PythonStrings.Strip(value);
        return IsNullValue(PythonStrings.Lower(text)) ? null : CastNumber(PythonStrings.Strip(text, "%"));
    }

    private PythonDecimal CastNumber(string text)
    {
        bool negative = text.Length > 0 && text[0] == '-';
        text = ReadSymbols(negative ? text[1..] : text);
        RequireNoLeadingZero(text);
        return MultiplyBySign(PythonDecimal.TryParse(text), negative)
            ?? throw new AgateCastException($"Can not parse value \"{text}\" as Decimal.");
    }

    /// <summary>Lines 90-94: strips each currency symbol, removes the group symbol and reads the decimal symbol as a point.</summary>
    private string ReadSymbols(string text)
    {
        foreach (string symbol in CurrencySymbols)
        {
            text = PythonStrings.Strip(text, symbol);
        }

        return text.Replace(GroupSymbol, string.Empty, StringComparison.Ordinal).Replace(DecimalSymbol, ".", StringComparison.Ordinal);
    }

    /// <summary>Lines 96-97: with <c>no_leading_zeroes</c>, a <c>0</c> followed by anything but a point is refused.</summary>
    private void RequireNoLeadingZero(string text)
    {
        if (NoLeadingZeroes && text.Length > 1 && text[0] == '0' && text[1] != '.')
        {
            throw new AgateCastException($"Can not parse value \"{text}\" as Decimal without leading zeroes");
        }
    }

    /// <summary>
    /// <c>Decimal(d) * sign</c> inside <c>except (InvalidOperation, ValueError)</c>: a syntax error or a
    /// signalling NaN gives <see langword="null"/>; an overflow is not caught.
    /// </summary>
    private static PythonDecimal? MultiplyBySign(PythonDecimal? parsed, bool negative)
    {
        if (parsed is null || parsed.Kind == PythonDecimalKind.SignalingNaN)
        {
            return null;
        }

        return parsed.MultiplyBySign(negative);
    }
}
