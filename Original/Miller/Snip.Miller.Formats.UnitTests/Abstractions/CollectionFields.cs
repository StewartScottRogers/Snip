using Snip.Miller.Records;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>
/// One record with map and array fields, empty ones included, for the writers of formats without nesting. Each
/// expected output was measured with mlr 6.24.0 on the input <c>a=1</c>: <c>mlr [output flags] put -q '$m = {"p|q":"│","y":[1,{"z":0x1F}]};
/// $r = [1,"b,c"]; $e = {}; $f = []; tee > stdout, $*'</c>, since <c>tee</c> does not flatten.
/// </summary>
internal static class CollectionFields
{
    /// <summary>Writes the record with a writer, through the end of the stream.</summary>
    /// <param name="writer">The writer.</param>
    /// <returns>The written text.</returns>
    public static string Write(IRecordWriter writer)
    {
        MillerMap inner = new();
        inner.Put("z", MillerValue.InferFromText("0x1F"));
        MillerMap map = new();
        map.Put("p|q", MillerValue.FromString("│"));
        map.Put("y", MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.FromMap(inner)]));
        MillerMap record = new();
        record.Put("a", MillerValue.InferFromText("1"));
        record.Put("m", MillerValue.FromMap(map));
        record.Put("r", MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.FromString("b,c")]));
        record.Put("e", MillerValue.FromMap(new MillerMap()));
        record.Put("f", MillerValue.FromArray([]));
        using StringWriter output = new();
        writer.WriteRecord(record, output);
        writer.EndOfStream(output);
        return output.ToString();
    }
}
