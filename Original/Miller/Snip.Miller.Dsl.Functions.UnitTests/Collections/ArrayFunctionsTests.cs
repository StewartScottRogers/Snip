namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

// Expected values measured with mlr 6.24.0: mlr -n put 'end{print append(...)}' and so on.
[TestClass]
public sealed class ArrayFunctionsTests
{
    [TestMethod]
    [DataRow("[1]|2", "[1, 2]")]
    [DataRow("[1]|[2]", "[1, [2]]")]
    [DataRow("1|2", "(error)")]
    [DataRow("absent|2", "(error)")]
    public void Append_ArrayAndValue_GivesMillersAnswer(string arguments, string expected)
    {
        string result = CollectionsCalls.Run("append", arguments);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void Append_Absent_KeepsAbsentAsTheLastElement()
    {
        MillerValue result = CollectionsCalls.Call("append", MillerValue.FromArray([]), MillerValue.Absent);

        Assert.AreSame(MillerValue.Absent, result.ArrayValue[0]);
    }

    [TestMethod]
    [DataRow("", "[]")]
    [DataRow("1", "[1]")]
    [DataRow("[]", "[]")]
    [DataRow("[1]|2|[3,[4]]", "[1, 2, 3, [4]]")]
    [DataRow("\"\"|{\"a\":1}", "[\"\", {\"a\": 1}]")]
    [DataRow("error", "[(error)]")]
    public void Concat_Values_GivesMillersAnswer(string arguments, string expected)
    {
        string result = CollectionsCalls.Run("concat", arguments);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("{\"a\":1,\"b\":2}", "[\"a\", \"b\"]")]
    [DataRow("[7,8]", "[1, 2]")]
    [DataRow("{}", "[]")]
    [DataRow("1", "(error)")]
    [DataRow("absent", "(error)")]
    public void GetKeys_Value_GivesMillersAnswer(string argument, string expected)
    {
        string result = CollectionsCalls.Run("get_keys", argument);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("{\"a\":1,\"b\":{\"c\":2}}", "[1, {\"c\": 2}]")]
    [DataRow("[7,8]", "[7, 8]")]
    [DataRow("\"\"", "(error)")]
    public void GetValues_Value_GivesMillersAnswer(string argument, string expected)
    {
        string result = CollectionsCalls.Run("get_values", argument);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("{\"1\":2,\"2\":3}", "[2, 3]")]
    [DataRow("{\"1\":2,\"3\":3}", "{\"1\": 2, \"3\": 3}")]
    [DataRow("{\"a\":{\"1\":2,\"2\":{\"1\":5}}}", "{\"a\": [2, [5]]}")]
    [DataRow("[{\"1\":1}]", "[[1]]")]
    [DataRow("{}", "{}")]
    [DataRow("{\"2\":1,\"1\":2}", "{\"2\": 1, \"1\": 2}")]
    [DataRow("3", "3")]
    [DataRow("absent", "(absent)")]
    [DataRow("error", "(error)")]
    public void Arrayify_Value_GivesMillersAnswer(string argument, string expected)
    {
        string result = CollectionsCalls.Run("arrayify", argument);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void Arrayify_Map_LeavesTheInputUnchanged()
    {
        MillerValue input = CollectionsCalls.Json("{\"1\":{\"1\":2}}");

        CollectionsCalls.Call("arrayify", input);

        Assert.AreEqual("{\"1\": {\"1\": 2}}", CollectionsCalls.Show(input));
    }
}
