using static Snip.Miller.Dsl.Functions.StatsFunctions.StatsCalls;

namespace Snip.Miller.Dsl.Functions.StatsFunctions;

/// <summary>
/// Every stats function given an array or a map that holds bytes. Expected types and texts measured with
/// <c>mlr -n put 'end{v=...;print typeof(v);print v}'</c> on the pinned mlr 6.24.0, except where a test says otherwise.
/// </summary>
[TestClass]
public sealed class BytesElementTests
{
    private static readonly MillerValue TwoBytes = Array(Bytes("hi"), Bytes("a"));

    private static readonly MillerValue IntAndBytes = Array(Number("1"), Bytes("hi"));

    [TestMethod]
    [DataRow("antimode", "bytes 6869", "int 1")]
    [DataRow("count", "int 2", "int 2")]
    [DataRow("distinct_count", "int 2", "int 2")]
    [DataRow("maxlen", "int 4", "int 4")]
    [DataRow("mean", "error (error)", "error (error)")]
    [DataRow("median", "bytes 6869", "bytes 6869")]
    [DataRow("minlen", "int 2", "int 1")]
    [DataRow("mode", "bytes 6869", "int 1")]
    [DataRow("null_count", "int 0", "int 0")]
    [DataRow("sort_collection", "array [\"61\", \"6869\"]", "array [1, \"6869\"]")]
    [DataRow("sparkline", "error (error)", "error (error)")]
    [DataRow("sum", "error (error)", "error (error)")]
    [DataRow("sum2", "error (error)", "error (error)")]
    [DataRow("sum3", "error (error)", "error (error)")]
    [DataRow("sum4", "error (error)", "error (error)")]
    public void Function_CollectionHoldingBytes_GivesMillersAnswer(string name, string forTwoBytes, string forIntAndBytes)
    {
        Assert.AreEqual(forTwoBytes, TypeAndText(name, TwoBytes));
        Assert.AreEqual(forTwoBytes, TypeAndText(name, Map(("x", Bytes("hi")), ("y", Bytes("a")))));
        Assert.AreEqual(forIntAndBytes, TypeAndText(name, IntAndBytes));
        Assert.AreEqual(forIntAndBytes, TypeAndText(name, Map(("x", Number("1")), ("y", Bytes("hi")))));
    }

    /// <summary>mlr stops with <c>Internal coding error detected at file stats.go</c> and exit code 1 here; snip gives an error value (ADR-0102, ADR-0108).</summary>
    [TestMethod]
    [DataRow("kurtosis")]
    [DataRow("meaneb")]
    [DataRow("skewness")]
    [DataRow("stddev")]
    [DataRow("variance")]
    public void Function_BytesWhereMillerStopsWithACodingError_GivesError(string name)
    {
        Assert.AreSame(MillerValue.Error, Call(name, TwoBytes));
        Assert.AreSame(MillerValue.Error, Call(name, Map(("x", Bytes("hi")), ("y", Bytes("a")))));
        Assert.AreSame(MillerValue.Error, Call(name, IntAndBytes));
        Assert.AreSame(MillerValue.Error, Call(name, Map(("x", Number("1")), ("y", Bytes("hi")))));
    }

    [TestMethod]
    public void SkewnessAndKurtosis_BytesAlone_GiveEmpty()
    {
        Assert.AreSame(MillerValue.Empty, Call("skewness", Array(Bytes("hi"))));
        Assert.AreSame(MillerValue.Empty, Call("kurtosis", Array(Bytes("hi"))));
    }

    [TestMethod]
    public void Percentile_CollectionHoldingBytes_PicksAnElementAndCannotInterpolate()
    {
        MillerValue interpolate = Map(("interpolate_linearly", MillerValue.True));

        Assert.AreEqual("bytes 6869", TypeAndText("percentile", TwoBytes, Number("50")));
        Assert.AreEqual("bytes 6869", TypeAndText("percentile", IntAndBytes, Number("50")));
        Assert.AreEqual("error (error)", TypeAndText("percentile", TwoBytes, Number("25"), interpolate));
        Assert.AreEqual("error (error)", TypeAndText("percentile", IntAndBytes, Number("25"), interpolate));
    }

    [TestMethod]
    [DataRow("", "{\n  \"25\": \"61\",\n  \"75\": \"6869\"\n}", "{\n  \"25\": 1,\n  \"75\": \"6869\"\n}")]
    [DataRow("array_is_sorted", "{\n  \"25\": \"6869\",\n  \"75\": \"61\"\n}", "{\n  \"25\": 1,\n  \"75\": \"6869\"\n}")]
    [DataRow("interpolate_linearly", "{\n  \"25\": (error),\n  \"75\": (error)\n}", "{\n  \"25\": (error),\n  \"75\": (error)\n}")]
    [DataRow("output_array_not_map", "[\"61\", \"6869\"]", "[1, \"6869\"]")]
    public void Percentiles_CollectionHoldingBytesWithOption_GivesMillersAnswer(string option, string forTwoBytes, string forIntAndBytes)
    {
        MillerValue options = option.Length == 0 ? Map() : Map((option, MillerValue.True));

        Assert.AreEqual(forTwoBytes, Print("percentiles", TwoBytes, Numbers("25", "75"), options));
        Assert.AreEqual(forIntAndBytes, Print("percentiles", IntAndBytes, Numbers("25", "75"), options));
    }

    [TestMethod]
    public void SortCollection_BytesBesideEveryKind_SortAfterStringsAndBeforeCollections() =>
        Assert.AreEqual(
            "[\n  1,\n  true,\n  \"\",\n  \"x\",\n  \"\",\n  \"61\",\n  \"6869\",\n  \"6869\",\n  [1],\n  {}\n]",
            Print("sort_collection", Array(Bytes("hi"), Number("1"), Bytes("a"), Text("x"), Bytes(""), MillerValue.True, Text(""), Numbers("1"), Map(), Bytes("hi"))));

    [TestMethod]
    public void SortCollection_BytesOfDifferentLengths_SortByteByByte() =>
        Assert.AreEqual("[\"\", \"6162\", \"616263\", \"62\"]", Print("sort_collection", Array(Bytes("abc"), Bytes("ab"), Bytes("b"), Bytes(""))));

    [TestMethod]
    public void CountingFunctions_BytesAndTheirHexText_AreOneValue()
    {
        Assert.AreEqual("int 1", TypeAndText("distinct_count", Array(Bytes("hi"), Bytes("hi"), Text("6869"))));
        Assert.AreEqual("bytes 6869", TypeAndText("mode", Array(Number("1"), Bytes("hi"), Bytes("hi"))));
        Assert.AreEqual("string 6869", TypeAndText("mode", Array(Text("6869"), Bytes("hi"), Number("1"))));
    }

    [TestMethod]
    public void NoBytes_HaveNoLengthAndAreNotNull()
    {
        Assert.AreEqual("int 1", TypeAndText("null_count", Array(Bytes(""), Text(""))));
        Assert.AreEqual("int 0", TypeAndText("minlen", Array(Bytes(""), Number("1"))));
    }

    private static MillerValue Bytes(string text) => MillerValue.FromBytes(System.Text.Encoding.UTF8.GetBytes(text));

    private static string TypeAndText(string name, params MillerValue[] arguments) =>
        $"{Call(name, arguments).TypeName} {Print(name, arguments)}";
}
