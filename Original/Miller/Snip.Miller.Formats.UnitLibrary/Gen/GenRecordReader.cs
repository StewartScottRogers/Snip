using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Gen;

/// <summary>
/// Generates records in place of reading them, as Miller's <c>pseudo_reader_gen.go</c> does: one field that counts from
/// the start value by the step until it passes the stop value. A step that never passes it, such as 0, generates
/// without end, so the caller must stop asking.
/// </summary>
/// <param name="options">The field name and the three values.</param>
/// <param name="inferType">How the text of each of the three becomes a value, which mlr's <c>-S</c>, <c>-A</c> and <c>-O</c> decide.</param>
public sealed class GenRecordReader(GenReaderOptions options, Func<string, MillerValue> inferType) : IRecordReader
{
    /// <summary>The input format name that chooses this reader.</summary>
    public const string FormatName = "gen";

    /// <summary>The input name (<c>FILENAME</c>) its records have, as mlr gives no file's.</summary>
    public const string InputName = "(gen-pseudo-reader)";

    /// <inheritdoc/>
    /// <remarks>Reads nothing from <paramref name="input"/> and passes no comments.</remarks>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput)
    {
        MillerValue value = this.ParseNumber("start", options.Start);
        MillerValue step = this.ParseNumber("step", options.Step);
        MillerValue stop = this.ParseNumber("stop", options.Stop);
        bool countsDown = ToDouble(step) < 0;
        while (!(countsDown ? IsGreater(stop, value) : IsGreater(value, stop)))
        {
            MillerMap record = new();
            record.Put(options.FieldName, value);
            yield return record;
            value = Add(value, step);
        }
    }

    private static bool IsGreater(MillerValue left, MillerValue right) => BothInts(left, right)
        ? left.IntValue > right.IntValue
        : ToDouble(left) > ToDouble(right);

    /// <summary>Adds as Miller's <c>+</c> does: two ints give an int, or a float when the sum overflows.</summary>
    private static MillerValue Add(MillerValue left, MillerValue right)
    {
        if (!BothInts(left, right))
        {
            return MillerValue.FromFloat(ToDouble(left) + ToDouble(right));
        }

        Int128 sum = (Int128)left.IntValue + right.IntValue;
        return sum == (long)sum ? MillerValue.FromInt((long)sum) : MillerValue.FromFloat(ToDouble(left) + ToDouble(right));
    }

    private static bool BothInts(MillerValue left, MillerValue right) => left.Kind == MillerValueKind.Int && right.Kind == MillerValueKind.Int;

    private static double ToDouble(MillerValue number) => number.Kind == MillerValueKind.Int ? number.IntValue : number.FloatValue;

    private MillerValue ParseNumber(string name, string text)
    {
        MillerValue value = inferType(text);
        return value.IsNumeric ? value : throw new MillerFormatException($"mlr: gen: {name} \"{text}\" is not parseable as number");
    }
}
