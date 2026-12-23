using System.Text;

namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>
/// Miller's <c>substr</c> (an alias of <c>substr0</c>), <c>substr0</c>, <c>substr1</c>, <c>contains</c> and
/// <c>index</c>, ported from <c>pkg/bifs/strings.go</c> and <c>MillerSliceAccess</c> in
/// <c>pkg/bifs/collections.go</c>. Positions count code points; a number is sliced by its text,
/// and the <c>substr</c> functions slice a bytes value by its bytes.
/// </summary>
internal static class SubstringFunctions
{
    /// <summary>Adds the five functions to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("substr", call => Substring(call.Arguments, zeroUp: true));
        registry.Register("substr0", call => Substring(call.Arguments, zeroUp: true));
        registry.Register("substr1", call => Substring(call.Arguments, zeroUp: false));
        registry.Register("contains", call => Contains(call.Arguments[0], call.Arguments[1]));
        registry.Register("index", call => Index(call.Arguments[0], call.Arguments[1]));
    }

    private static MillerValue Substring(IReadOnlyList<MillerValue> arguments, bool zeroUp)
    {
        MillerValue input = arguments[0];
        if (MillerStringText.IsAbsentOrError(input))
        {
            return input;
        }

        if (input.Kind == MillerValueKind.Bytes)
        {
            return SliceOfBytes(input.BytesValue, arguments, zeroUp);
        }

        string? text = MillerStringText.ToText(input);
        if (text is null)
        {
            return MillerValue.Error;
        }

        Rune[] runes = MillerStringText.ToRunes(text);
        return Slice(arguments[1], arguments[2], runes.Length, zeroUp) switch
        {
            MillerValue outcome => outcome,
            ValueTuple<int, int> range => MillerValue.FromString(MillerStringText.FromRunes(runes.AsSpan(range.Item1, range.Item2 - range.Item1 + 1))),
            _ => MillerValue.Empty,
        };
    }

    private static MillerValue SliceOfBytes(ReadOnlyMemory<byte> bytes, IReadOnlyList<MillerValue> arguments, bool zeroUp) =>
        Slice(arguments[1], arguments[2], bytes.Length, zeroUp) switch
        {
            MillerValue outcome => outcome,
            ValueTuple<int, int> range => MillerValue.FromBytes(bytes.Slice(range.Item1, range.Item2 - range.Item1 + 1).ToArray()),
            _ => MillerValue.FromBytes([]),
        };

    /// <summary>
    /// Miller's <c>MillerSliceAccess</c>: the zero-based inclusive range, a value to return instead (absent
    /// or error), or <see langword="null"/> when the slice is empty.
    /// </summary>
    private static object? Slice(MillerValue lowerValue, MillerValue upperValue, int length, bool zeroUp)
    {
        if (lowerValue.Kind == MillerValueKind.Absent || upperValue.Kind == MillerValueKind.Absent)
        {
            return MillerValue.Absent;
        }

        long? lower = ReadIndex(lowerValue, 1);
        long? upper = ReadIndex(upperValue, length);
        if (lower is null || upper is null)
        {
            return MillerValue.Error;
        }

        long lowerZero = Unalias(length, OneUp(lower.Value, zeroUp));
        long upperZero = Math.Min(Unalias(length, OneUp(upper.Value, zeroUp)), length - 1);
        lowerZero = Math.Max(lowerZero, 0);
        return lowerZero > upperZero ? null : ((int)lowerZero, (int)upperZero);
    }

    private static long? ReadIndex(MillerValue value, long emptyMeans) => value.Kind switch
    {
        MillerValueKind.Int => value.IntValue,
        MillerValueKind.Empty => emptyMeans,
        _ => null,
    };

    private static long OneUp(long index, bool zeroUp) => zeroUp && index >= 0 ? index + 1 : index;

    /// <summary>Miller's <c>UnaliasArrayLengthIndex</c>: 1-up and negative (from the end) to zero-based; 0 gives -1.</summary>
    private static long Unalias(int length, long index) => index switch
    {
        >= 1 => index - 1,
        <= -1 => index + length,
        _ => -1,
    };

    private static MillerValue Contains(MillerValue input, MillerValue sought)
    {
        if (MillerStringText.IsAbsentOrError(input))
        {
            return input;
        }

        return MillerStringText.IsCollection(input) || MillerStringText.IsCollection(sought)
            ? MillerValue.Error
            : MillerValue.FromBoolean(input.OutputText.Contains(MillerStringText.ToText(sought)!, StringComparison.Ordinal));
    }

    private static MillerValue Index(MillerValue input, MillerValue sought)
    {
        if (MillerStringText.IsAbsentOrError(input))
        {
            return input;
        }

        if (MillerStringText.IsCollection(input) || MillerStringText.IsCollection(sought))
        {
            return MillerValue.Error;
        }

        string text = input.OutputText;
        int at = text.IndexOf(MillerStringText.ToText(sought)!, StringComparison.Ordinal);
        return MillerValue.FromInt(at < 0 ? -1 : MillerStringText.CountRunes(text[..at]) + 1);
    }
}
