namespace Snip.Fzf.Terminal.Screen;

/// <summary>
/// One control sequence (CSI, <c>ESC [</c>) split into its parts: <c>ESC[?1049h</c> is prefix <c>?</c>,
/// parameters <c>[1049]</c>, no intermediates and final <c>h</c>. An omitted parameter is 0, so
/// <c>ESC[;1m</c> has parameters <c>[0, 1]</c>.
/// </summary>
internal sealed class ControlSequence
{
    /// <summary>The largest parameter kept; larger numbers are held at this value.</summary>
    public const int MaximumParameter = 65535;

    private const string PrefixBytes = "<=>?";

    private static readonly char[] IntermediateBytes = [.. Enumerable.Range(' ', 16).Select(value => (char)value)];

    private ControlSequence(char prefix, int[] parameters, string intermediates, char final)
    {
        Prefix = prefix;
        Parameters = parameters;
        Intermediates = intermediates;
        Final = final;
    }

    /// <summary>The private marker <c>?</c>, <c>&lt;</c>, <c>=</c> or <c>&gt;</c> before the parameters, or <c>'\0'</c>.</summary>
    public char Prefix { get; }

    /// <summary>The numeric parameters, in order.</summary>
    public IReadOnlyList<int> Parameters { get; }

    /// <summary>The bytes 0x20 to 0x2F after the parameters, as in <c>ESC[?2004$p</c>.</summary>
    public string Intermediates { get; }

    /// <summary>The final byte, 0x40 to 0x7E.</summary>
    public char Final { get; }

    /// <summary>
    /// Splits the bytes between <c>ESC [</c> and the final byte (each 0x20 to 0x3F, as
    /// <see cref="AnsiSequenceDecoder"/> collects them); returns null when they are not a
    /// prefix, digits and semicolons, then intermediates (a colon or a misplaced marker, say).
    /// </summary>
    /// <param name="body">The bytes between <c>ESC [</c> and the final byte.</param>
    /// <param name="final">The final byte.</param>
    /// <returns>The sequence, or null when it is malformed.</returns>
    public static ControlSequence? Parse(string body, char final)
    {
        char prefix = PrefixOf(body);
        int parametersStart = prefix == '\0' ? 0 : 1;
        int intermediatesStart = body.IndexOfAny(IntermediateBytes, parametersStart);
        if (intermediatesStart < 0)
        {
            intermediatesStart = body.Length;
        }

        string intermediates = body[intermediatesStart..];
        int[]? parameters = ParseParameters(body[parametersStart..intermediatesStart]);
        return parameters is null || !intermediates.All(IsIntermediate)
            ? null
            : new ControlSequence(prefix, parameters, intermediates, final);
    }

    /// <summary>The parameter at <paramref name="index"/>, or <paramref name="fallback"/> when it is missing or 0.</summary>
    /// <param name="index">The parameter's position, from zero.</param>
    /// <param name="fallback">The value a missing or zero parameter stands for.</param>
    /// <returns>The parameter or the fallback.</returns>
    public int ParameterOr(int index, int fallback)
    {
        int value = index < Parameters.Count ? Parameters[index] : 0;
        return value == 0 ? fallback : value;
    }

    private static char PrefixOf(string body) => body.Length > 0 && PrefixBytes.Contains(body[0]) ? body[0] : '\0';

    private static bool IsIntermediate(char value) => value < '0';

    private static int[]? ParseParameters(string text)
    {
        if (text.Length == 0)
        {
            return [];
        }

        string[] pieces = text.Split(';');
        return pieces.All(piece => piece.All(char.IsAsciiDigit)) ? [.. pieces.Select(ParseParameter)] : null;
    }

    private static int ParseParameter(string digits)
    {
        int value = 0;
        foreach (char digit in digits)
        {
            value = Math.Min((value * 10) + (digit - '0'), MaximumParameter);
        }

        return value;
    }
}
