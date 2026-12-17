namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

// Expected values measured with mlr 6.24.0: mlr -n put 'end{print mapselect(...)}' and so on.
[TestClass]
public sealed class MapFunctionsTests
{
    [TestMethod]
    [DataRow("{\"a\":1,\"b\":2,\"3\":4}|\"a\"|3", "{\"a\": 1, \"3\": 4}")]
    [DataRow("{\"a\":1,\"b\":2,\"3\":4}|[\"b\",\"a\"]", "{\"a\": 1, \"b\": 2}")]
    [DataRow("{\"a\":1}", "{}")]
    [DataRow("{\"a\":1}|1.5", "(error)")]
    [DataRow("{\"a\":1}|[1.5]", "(error)")]
    [DataRow("{\"a\":1}|absent", "(error)")]
    [DataRow("{\"a\":1}|\"\"", "(error)")]
    [DataRow("1|\"a\"", "(error)")]
    [DataRow("absent|\"a\"", "(error)")]
    public void MapSelect_MapAndNames_GivesMillersAnswer(string arguments, string expected)
    {
        string result = CollectionsCalls.Run("mapselect", arguments);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("{\"a\":1,\"b\":2,\"3\":4}|\"a\"|3", "{\"b\": 2}")]
    [DataRow("{\"a\":1,\"b\":2}|[\"b\"]", "{\"a\": 1}")]
    [DataRow("{\"a\":1}", "{\"a\": 1}")]
    [DataRow("{\"a\":1}|true", "(error)")]
    [DataRow("{\"a\":1}|[true]", "(error)")]
    [DataRow("{\"a\":1}|\"\"", "(error)")]
    [DataRow("[1]|\"a\"", "(error)")]
    public void MapExcept_MapAndNames_GivesMillersAnswer(string arguments, string expected)
    {
        string result = CollectionsCalls.Run("mapexcept", arguments);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("", "{}")]
    [DataRow("{\"a\":1}|{\"a\":2,\"b\":3}", "{\"a\": 2, \"b\": 3}")]
    [DataRow("1", "1")]
    [DataRow("1|{}", "(error)")]
    [DataRow("{}|1", "(error)")]
    [DataRow("absent|{}", "(error)")]
    [DataRow("{}|absent", "(error)")]
    public void MapSum_Maps_GivesMillersAnswer(string arguments, string expected)
    {
        string result = CollectionsCalls.Run("mapsum", arguments);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("", "{}")]
    [DataRow("{\"a\":1,\"b\":2}|{\"a\":5}", "{\"b\": 2}")]
    [DataRow("{\"a\":1}|{\"b\":1}|{\"a\":1}", "{}")]
    [DataRow("1", "1")]
    [DataRow("1|{}", "(error)")]
    [DataRow("{}|[1]", "(error)")]
    public void MapDiff_Maps_GivesMillersAnswer(string arguments, string expected)
    {
        string result = CollectionsCalls.Run("mapdiff", arguments);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void MapSum_TwoMaps_LeavesTheInputsUnchanged()
    {
        MillerValue first = CollectionsCalls.Json("{\"a\":{\"x\":1}}");
        MillerValue second = CollectionsCalls.Json("{\"b\":2}");

        CollectionsCalls.Call("mapsum", first, second);

        Assert.AreEqual("{\"a\": {\"x\": 1}}", CollectionsCalls.Show(first));
    }
}
