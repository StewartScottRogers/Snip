using System.Text;

namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>
/// Miller's <c>strlen</c>, <c>truncate</c>, <c>leftpad</c> and <c>rightpad</c>, ported from
/// <c>pkg/bifs/strings.go</c>. Lengths count code points, except
/// that <c>strlen</c> of a bytes value counts its bytes.
/// </summary>
internal static class LengthFunctions
{
    /// <summary>Adds the four length functions to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("strlen", call => StringLength(call.Arguments[0]));
        registry.Register("truncate", call => Truncate(call.Arguments[0], call.Arguments[1]));
        registry.Register("leftpad", call => Pad(call.Arguments, padLeft: true));
        registry.Register("rightpad", call => Pad(call.Arguments, padLeft: false));
    }

    private static MillerValue StringLength(MillerValue input) => input.Kind switch
    {
        MillerValueKind.String or MillerValueKind.Empty => MillerValue.FromInt(MillerStringText.CountRunes(input.OutputText)),
        MillerValueKind.Bytes => MillerValue.FromInt(input.BytesValue.Length),
        _ => MillerValue.Error,
    };

    private static MillerValue Truncate(MillerValue input, MillerValue length)
    {
        MillerValue? passedThrough = FirstAbsentOrError(input, length);
        if (passedThrough is not null)
        {
            return passedThrough;
        }

        if (!MillerStringText.IsStringOrEmpty(input) || length.Kind != MillerValueKind.Int || length.IntValue < 0)
        {
            return MillerValue.Error;
        }

        Rune[] runes = MillerStringText.ToRunes(input.OutputText);
        return runes.Length <= length.IntValue ? input : MillerValue.FromString(MillerStringText.FromRunes(runes.AsSpan(0, (int)length.IntValue)));
    }

    private static MillerValue Pad(IReadOnlyList<MillerValue> arguments, bool padLeft)
    {
        MillerValue? passedThrough = FirstAbsentOrError(arguments[0], arguments[1], arguments[2]);
        if (passedThrough is not null)
        {
            return passedThrough;
        }

        string? input = MillerStringText.ToText(arguments[0]);
        string? pad = MillerStringText.ToText(arguments[2]);
        if (arguments[1].Kind != MillerValueKind.Int || input is null || pad is null)
        {
            return MillerValue.Error;
        }

        string padding = Padding(MillerStringText.CountRunes(input), pad, arguments[1].IntValue);
        return MillerValue.FromString(padLeft ? padding + input : input + padding);
    }

    /// <summary>
    /// Repeats <paramref name="pad"/> while the result still fits <paramref name="target"/>. An empty pad
    /// never fits: mlr 6.24.0 loops forever on one, and snip pads with nothing instead.
    /// </summary>
    private static string Padding(long length, string pad, long target)
    {
        int padLength = MillerStringText.CountRunes(pad);
        StringBuilder padding = new();
        for (long output = length; padLength > 0 && output + padLength <= target; output += padLength)
        {
            padding.Append(pad);
        }

        return padding.ToString();
    }

    private static MillerValue? FirstAbsentOrError(params MillerValue[] arguments) =>
        Array.Find(arguments, MillerStringText.IsAbsentOrError);
}
