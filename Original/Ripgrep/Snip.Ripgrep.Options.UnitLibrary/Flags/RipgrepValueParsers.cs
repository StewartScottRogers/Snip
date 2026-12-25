using System.Globalization;
using Snip.Ripgrep.Printer.Colours;
using Snip.Ripgrep.Searcher.Search;

namespace Snip.Ripgrep.Options.Flags;

/// <summary>Parses flag values the way ripgrep 16.0.0 does, with its error texts.</summary>
internal static class RipgrepValueParsers
{
    private const string SizeFormat = "which should be a non-empty sequence of digits followed by an optional 'K', 'M' or 'G' suffix";

    /// <summary>Parses an unsigned number as Rust's <c>u64::from_str</c> does: digits with an optional leading <c>+</c>.</summary>
    public static ulong Number(string value)
    {
        if (value.Length == 0)
        {
            throw new RipgrepFlagValueException("value is not a valid number: cannot parse integer from empty string");
        }

        string digits = value.StartsWith('+') ? value[1..] : value;
        if (!IsDigits(digits))
        {
            throw new RipgrepFlagValueException("value is not a valid number: invalid digit found in string");
        }

        return ParseDigits(digits)
            ?? throw new RipgrepFlagValueException("value is not a valid number: number too large to fit in target type");
    }

    /// <summary>Parses a size: digits with an optional <c>K</c>, <c>M</c> or <c>G</c> suffix (powers of 1024).</summary>
    public static ulong Size(string value)
    {
        int suffixPower = SuffixPower(value);
        string digits = suffixPower == 0 ? value : value[..^1];
        if (!IsDigits(digits))
        {
            throw new RipgrepFlagValueException($"invalid size: invalid format for size '{value}', {SizeFormat}");
        }

        ulong number = ParseDigits(digits)
            ?? throw new RipgrepFlagValueException($"invalid size: invalid integer found in size '{value}': number too large to fit in target type");
        UInt128 size = number * ((UInt128)1 << (10 * suffixPower));
        return size <= ulong.MaxValue
            ? (ulong)size
            : throw new RipgrepFlagValueException($"invalid size: size too big in '{value}'");
    }

    /// <summary>Looks a value up among a flag's choices.</summary>
    public static T Choice<T>(string value, IReadOnlyDictionary<string, T> choices) =>
        choices.TryGetValue(value, out T? choice)
            ? choice
            : throw new RipgrepFlagValueException($"choice '{value}' is unrecognized");

    /// <summary>Checks an <c>--encoding</c>: <c>auto</c>, <c>none</c> or a label ripgrep knows.</summary>
    public static string Encoding(string value)
    {
        try
        {
            _ = SearchEncoding.FromLabel(value);
            return value;
        }
        catch (UnknownEncodingException unknown)
        {
            throw new RipgrepFlagValueException(unknown.ErrorText);
        }
    }

    /// <summary>Checks a <c>--path-separator</c>: empty, or exactly one byte in UTF-8.</summary>
    public static string PathSeparator(string value)
    {
        int bytes = System.Text.Encoding.UTF8.GetByteCount(value);
        return bytes <= 1
            ? value
            : throw new RipgrepFlagValueException(
                $"A path separator must be exactly one byte, but the given separator is {bytes} bytes: {value}")
            {
                Advice = "In some shells on Windows '/' is automatically expanded. Use '//' instead.",
            };
    }

    /// <summary>Checks a <c>--colors</c> value as rg does while parsing, and returns it as given.</summary>
    public static string ColourSpec(string value)
    {
        try
        {
            UserColourSpec.Parse(value);
            return value;
        }
        catch (ColourSpecFormatException exception)
        {
            throw new RipgrepFlagValueException(exception.Message);
        }
    }

    /// <summary>Checks a <c>--hyperlink-format</c> value as rg does while parsing, and returns it as given.</summary>
    public static string HyperlinkFormat(string value)
    {
        try
        {
            Printer.Colours.HyperlinkFormat.Parse(value, OperatingSystem.IsWindows());
            return value;
        }
        catch (HyperlinkFormatException exception)
        {
            throw new RipgrepFlagValueException(exception.Message);
        }
    }

    /// <summary>Parses <c>--engine</c>.</summary>
    public static RipgrepEngineChoice Engine(string value) => value switch
    {
        "default" => RipgrepEngineChoice.Default,
        "pcre2" => RipgrepEngineChoice.Pcre2,
        "auto" => RipgrepEngineChoice.Auto,
        _ => throw new RipgrepFlagValueException($"unrecognized regex engine '{value}'"),
    };

    private static bool IsDigits(string text) => text.Length > 0 && !text.AsSpan().ContainsAnyExceptInRange('0', '9');

    private static ulong? ParseDigits(string digits) =>
        ulong.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out ulong number) ? number : null;

    private static int SuffixPower(string value) => value.EndsWith('K') ? 1
        : value.EndsWith('M') ? 2
        : value.EndsWith('G') ? 3
        : 0;
}
