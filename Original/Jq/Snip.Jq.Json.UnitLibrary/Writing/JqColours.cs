using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Writing;

/// <summary>
/// The SGR escape sequences jq-1.8.2 colours <c>-C</c> output with, one per kind of value and one for
/// object keys, and the parsing of <c>JQ_COLORS</c> (<c>jq_set_colors</c> in <c>src/jv_print.c</c>).
/// </summary>
public sealed class JqColours
{
    /// <summary>The sequence jq writes after each coloured piece of output.</summary>
    public const string Reset = "\u001b[0m";

    private const string SelectGraphicRenditionCharacters = "0123456789;";

    private static readonly string[] DefaultCodes = ["0;90", "0;39", "0;39", "0;39", "0;32", "1;39", "1;39", "1;34"];

    private readonly string[] sequences;

    private JqColours(string[] codes)
    {
        sequences = [.. codes.Select(code => "\u001b[" + code + "m")];
    }

    /// <summary>Gets jq-1.8.2's default colours: null <c>0;90</c>, false, true and numbers <c>0;39</c>, strings <c>0;32</c>, arrays and objects <c>1;39</c>, object keys <c>1;34</c>.</summary>
    public static JqColours Default { get; } = new(DefaultCodes);

    /// <summary>Gets the sequence for <c>null</c>.</summary>
    public string Null => sequences[0];

    /// <summary>Gets the sequence for <c>false</c>.</summary>
    public string False => sequences[1];

    /// <summary>Gets the sequence for <c>true</c>.</summary>
    public string True => sequences[2];

    /// <summary>Gets the sequence for numbers.</summary>
    public string Number => sequences[3];

    /// <summary>Gets the sequence for strings.</summary>
    public string String => sequences[4];

    /// <summary>Gets the sequence for an array's brackets and commas.</summary>
    public string Array => sequences[5];

    /// <summary>Gets the sequence for an object's braces, colons and commas.</summary>
    public string Object => sequences[6];

    /// <summary>Gets the sequence for object keys.</summary>
    public string ObjectKey => sequences[7];

    /// <summary>
    /// Reads a <c>JQ_COLORS</c> value as jq-1.8.2 does: up to eight colon-separated fields of digits
    /// and semicolons, in the order null, false, true, numbers, strings, arrays, objects, object keys,
    /// any length and empty allowed; fields left out keep their default and fields past the eighth are
    /// ignored. Any other character makes the whole value invalid, and jq then writes
    /// <c>Failed to set $JQ_COLORS</c> and keeps every default.
    /// </summary>
    /// <param name="specification">The value of <c>JQ_COLORS</c>, or <see langword="null"/> when it is not set.</param>
    /// <param name="colours">The colours to use: the parsed ones, or the defaults when the value is unset or invalid.</param>
    /// <returns><see langword="false"/> when the value is invalid.</returns>
    public static bool TryParse(string? specification, out JqColours colours)
    {
        colours = Default;
        if (specification is null)
        {
            return true;
        }

        string[] codes = [.. DefaultCodes];
        int position = 0;
        for (int index = 0; index < codes.Length && position < specification.Length; index++)
        {
            int end = specification.IndexOf(':', position);
            end = end < 0 ? specification.Length : end;
            string code = specification[position..end];
            if (code.AsSpan().IndexOfAnyExcept(SelectGraphicRenditionCharacters) >= 0)
            {
                return false;
            }

            codes[index] = code;
            position = end + 1;
        }

        colours = new JqColours(codes);
        return true;
    }

    /// <summary>Gives the sequence jq colours <paramref name="value"/> with.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The sequence for the value's kind.</returns>
    public string For(JqValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value switch
        {
            JqBoolean boolean => boolean.Value ? True : False,
            _ => sequences[KindIndex(value.Kind)],
        };
    }

    private static int KindIndex(JqValueKind kind)
    {
        return kind switch
        {
            JqValueKind.Null => 0,
            JqValueKind.Number => 3,
            JqValueKind.String => 4,
            JqValueKind.Array => 5,
            _ => 6,
        };
    }
}
