using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>
/// Miller's <c>format</c>, <c>unformat</c> and <c>unformatx</c>, ported from <c>pkg/bifs/strings.go</c>.
/// <c>format</c> fills <c>{}</c> placeholders in turn and <c>{n}</c> by 1-up position; <c>unformat</c>
/// pulls the pieces back out as an array, inferring each piece's type, and <c>unformatx</c> keeps them
/// strings.
/// </summary>
internal static class FormatFunctions
{
    private static readonly Regex Placeholder = new(@"\{[0-9]*\}", RegexOptions.CultureInvariant);

    /// <summary>Adds the three format functions to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("format", call => Format(call.Arguments));
        registry.Register("unformat", call => Unformat(call.Arguments[0], call.Arguments[1], inferTypes: true));
        registry.Register("unformatx", call => Unformat(call.Arguments[0], call.Arguments[1], inferTypes: false));
    }

    private static MillerValue Format(IReadOnlyList<MillerValue> arguments)
    {
        if (arguments.Count == 0)
        {
            return MillerValue.Empty;
        }

        if (!MillerStringText.IsStringOrEmpty(arguments[0]))
        {
            return MillerValue.Error;
        }

        StringBuilder output = new();
        int position = 1;
        int end = 0;
        string format = arguments[0].OutputText;
        foreach (Match placeholder in Placeholder.Matches(format))
        {
            output.Append(format, end, placeholder.Index - end);
            end = placeholder.Index + placeholder.Length;
            string? text = FillPlaceholder(placeholder.Value, arguments, ref position);
            if (text is null)
            {
                return MillerValue.Error;
            }

            output.Append(text);
        }

        return MillerValue.FromString(output.Append(format, end, format.Length - end).ToString());
    }

    /// <summary>
    /// The text for one placeholder: the next argument for <c>{}</c>, the argument at <c>{n}</c>, nothing past
    /// the last argument, or <see langword="null"/> for <c>{0}</c> or a position that does not fit an int.
    /// </summary>
    private static string? FillPlaceholder(string placeholder, IReadOnlyList<MillerValue> arguments, ref int position)
    {
        int index = placeholder.Length == 2 ? position++ : ParsePosition(placeholder);
        if (index < 1)
        {
            return null;
        }

        return index < arguments.Count ? MillerStringText.ToText(arguments[index]) : string.Empty;
    }

    /// <summary>Reads <c>{n}</c>'s position, or 0 when it does not fit an int (Go's <c>strconv.Atoi</c> fails).</summary>
    private static int ParsePosition(string placeholder) =>
        int.TryParse(placeholder.AsSpan(1, placeholder.Length - 2), NumberStyles.None, CultureInfo.InvariantCulture, out int position) ? position : 0;

    private static MillerValue Unformat(MillerValue templateValue, MillerValue inputValue, bool inferTypes)
    {
        if (!MillerStringText.IsStringOrEmpty(templateValue) || !MillerStringText.IsStringOrEmpty(inputValue))
        {
            return MillerValue.Error;
        }

        string[] pieces = templateValue.OutputText.Split("{}");
        string input = inputValue.OutputText;
        return input.StartsWith(pieces[0], StringComparison.Ordinal)
            ? ReadPieces(pieces, input[pieces[0].Length..], inferTypes)
            : MillerValue.Error;
    }

    /// <summary>Reads the text before each template piece after the first, or gives error when a piece is missing.</summary>
    private static MillerValue ReadPieces(string[] pieces, string remaining, bool inferTypes)
    {
        List<MillerValue> output = [];
        for (int i = 1; i < pieces.Length; i++)
        {
            string piece = pieces[i];
            int index = FindPiece(remaining, piece, isLast: i == pieces.Length - 1);
            if (index < 0)
            {
                return MillerValue.Error;
            }

            string found = remaining[..index];
            output.Add(inferTypes ? MillerValue.InferFromText(found) : MillerValue.FromString(found));
            remaining = remaining[(index + piece.Length)..];
        }

        return MillerValue.FromArray(output);
    }

    /// <summary>Finds <paramref name="piece"/>; an empty last piece takes the rest of the text.</summary>
    private static int FindPiece(string remaining, string piece, bool isLast) =>
        isLast && piece.Length == 0 ? remaining.Length : remaining.IndexOf(piece, StringComparison.Ordinal);
}
