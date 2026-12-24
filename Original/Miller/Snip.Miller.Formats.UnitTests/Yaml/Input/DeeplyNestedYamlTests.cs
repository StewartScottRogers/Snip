using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Flatten;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>
/// YAML nested as deeply as mlr 6.24.0 reads it, and deeper through aliases. Each test reads and writes on a thread whose
/// stack is small, as a host's may be: a step that calls itself once per level would end the test run.
/// </summary>
[TestClass]
public sealed class DeeplyNestedYamlTests
{
    private const int SmallStackBytes = 256 * 1024;

    // The most collections of one style that the parser lets hold one another.
    private const int ParserLevels = 10_000;

    private static string Repeat(string text, int count) => string.Concat(Enumerable.Repeat(text, count));

    private static MillerMap Read(string yaml)
    {
        using StringReader input = new(yaml);
        return new YamlRecordReader(500).ReadRecords(input, TextWriter.Null).Single();
    }

    private static string Written(MillerMap record, string format)
    {
        using StringWriter output = new();
        IRecordWriter writer = RecordWriterCatalogue.Create(format, new OutputFormatSettings());
        writer.WriteRecord(record, output);
        writer.EndOfStream(output);
        return output.ToString();
    }

    private static T OnSmallStack<T>(Func<T> function)
    {
        T? result = default;
        Exception? failure = null;
        Thread thread = new(
            () =>
            {
                try
                {
                    result = function();
                }
                catch (Exception exception)
                {
                    // Rethrown below: left on this thread it would end the test run.
                    failure = exception;
                }
            },
            SmallStackBytes);
        thread.Start();
        thread.Join();
        return failure is null ? result! : throw new InvalidOperationException("The call on the small stack failed.", failure);
    }

    [TestMethod]
    [DataRow("[", "]", "[", "]")]
    [DataRow("{k: ", "}", "{\"k\": ", "}")]
    public void ReadRecords_AsManyLevelsAsTheParserAllows_GivesTheRecord(string open, string close, string jsonOpen, string jsonClose)
    {
        string written = OnSmallStack(() => Written(Read("a: " + Repeat(open, ParserLevels) + "1" + Repeat(close, ParserLevels)), "jsonl"));

        Assert.IsTrue(written == "{\"a\": " + Repeat(jsonOpen, ParserLevels) + "1" + Repeat(jsonClose, ParserLevels) + "}\n", "The record was not read as it was nested.");
    }

    [TestMethod]
    public void ReadRecords_OneLevelMore_IsMillersError()
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(
            () => Read("a: " + Repeat("[", ParserLevels + 1) + "1" + Repeat("]", ParserLevels + 1)));

        Assert.AreEqual("mlr: yaml: exceeded max depth of 10000", exception.Message);
    }

    /// <summary>The parser counts the levels of each value it reads, not those an alias adds, so a record can nest ten times as deep.</summary>
    [TestMethod]
    public void ReadRecords_LevelsAddedByAliases_AreFlattenedAndUnflattened()
    {
        const int levels = 9_990;
        string yaml = $"a0: &a0 {Repeat("[", levels)}7{Repeat("]", levels)}\n" + string.Concat(Enumerable.Range(1, 9).Select(
            index => $"a{index}: &a{index} {Repeat("[", levels)}*a{index - 1} {Repeat("]", levels)}\n"));

        (string name, string value, string unflattened) = OnSmallStack(() =>
        {
            MillerMap record = Read(yaml);
            MillerMap deepest = new();
            deepest.Put("a", record.Get("a9").DeepCopy());
            MillerMap flattened = RecordFlattener.Flatten(deepest, ".");
            MillerMap nested = new RecordUnflattener(".", TextWriter.Null).Unflatten(flattened);
            return (flattened.Names.Single(), flattened.First().Value.OutputText, Written(nested, "jsonl"));
        });

        Assert.IsTrue(name == "a" + Repeat(".1", 10 * levels), "The flattened name does not hold every level.");
        Assert.AreEqual("7", value);
        Assert.IsTrue(unflattened == "{\"a\": " + Repeat("[", 10 * levels) + "7" + Repeat("]", 10 * levels) + "}\n", "The record was not nested again as it was.");
    }

    [TestMethod]
    public void WriteRecord_DeepRecordFlattened_EveryFormatWritesIt()
    {
        string yaml = "a: " + Repeat("[{k: ", ParserLevels / 2) + "7" + Repeat("}]", ParserLevels / 2);

        foreach (string format in RecordWriterCatalogue.PortedFormatNames)
        {
            Assert.Contains("7", OnSmallStack(() => Written(RecordFlattener.Flatten(Read(yaml), "."), format)), format);
        }
    }

    /// <summary>Without flattening, some formats indent each level, so their output grows with the square of the depth and this goes less deep.</summary>
    [TestMethod]
    public void WriteRecord_DeepRecordNotFlattened_EveryFormatWritesIt()
    {
        string yaml = "a: " + Repeat("[{k: ", 2_500) + "7" + Repeat("}]", 2_500);

        foreach (string format in RecordWriterCatalogue.PortedFormatNames)
        {
            Assert.IsTrue(OnSmallStack(() => Written(Read(yaml), format)).Contains('7', StringComparison.Ordinal), format);
        }
    }
}
