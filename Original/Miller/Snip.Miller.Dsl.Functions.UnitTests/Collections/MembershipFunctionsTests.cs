namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

// Expected values measured with mlr 6.24.0: mlr -n put 'end{print haskey(...)}' and so on.
[TestClass]
public sealed class MembershipFunctionsTests
{
    [TestMethod]
    [DataRow("[1,2]|1", "true")]
    [DataRow("[1,2]|-2", "true")]
    [DataRow("[1,2]|-3", "false")]
    [DataRow("[1,2]|0", "false")]
    [DataRow("[1,2]|3", "false")]
    [DataRow("[1,2]|\"1\"", "false")]
    [DataRow("[1,2]|1.5", "(error)")]
    [DataRow("[1,2]|true", "(error)")]
    [DataRow("[1,2]|\"\"", "(error)")]
    [DataRow("[1,2]|absent", "(error)")]
    [DataRow("{\"a\":1,\"3\":2}|\"a\"", "true")]
    [DataRow("{\"a\":1,\"3\":2}|3", "true")]
    [DataRow("{\"a\":1,\"3\":2}|\"b\"", "false")]
    [DataRow("{\"a\":1}|1.5", "(error)")]
    [DataRow("{\"a\":1}|\"\"", "(error)")]
    [DataRow("{\"a\":1}|absent", "(error)")]
    [DataRow("1|1", "(error)")]
    [DataRow("absent|1", "(error)")]
    [DataRow("\"\"|1", "(error)")]
    public void HasKey_CollectionAndKey_GivesMillersAnswer(string arguments, string expected)
    {
        string result = CollectionsCalls.Run("haskey", arguments);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("[1,2]|1", "true")]
    [DataRow("[1,2]|\"1\"", "false")]
    [DataRow("[1,2]|1.0", "true")]
    [DataRow("[2]|1.5", "false")]
    [DataRow("[1.5]|2", "false")]
    [DataRow("{\"a\":\"x\"}|\"x\"", "true")]
    [DataRow("{\"a\":\"x\"}|\"y\"", "false")]
    [DataRow("{\"a\":[1]}|[2]", "true")]
    [DataRow("[{}]|{\"x\":1}", "true")]
    [DataRow("[\"\"]|\"\"", "true")]
    [DataRow("[1]|absent", "false")]
    [DataRow("[true]|true", "true")]
    [DataRow("[false]|true", "false")]
    [DataRow("[null]|null", "true")]
    [DataRow("[null]|\"\"", "false")]
    [DataRow("{\"a\":true}|\"true\"", "false")]
    [DataRow("{\"a\":1.5}|\"1.5\"", "false")]
    [DataRow("{\"a\":\"abc\"}|\"ABC\"", "false")]
    [DataRow("1|1", "(error)")]
    [DataRow("absent|1", "(error)")]
    public void HasValue_CollectionAndValue_GivesMillersAnswer(string arguments, string expected)
    {
        string result = CollectionsCalls.Run("hasvalue", arguments);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void HasValue_ErrorAmongErrors_IsFound()
    {
        MillerValue result = CollectionsCalls.Call("hasvalue", MillerValue.FromArray([MillerValue.Error]), MillerValue.Error);

        Assert.AreSame(MillerValue.True, result);
    }

    [TestMethod]
    public void HasValue_NaN_EqualsAnyNumber()
    {
        MillerValue result = CollectionsCalls.Call("hasvalue", MillerValue.FromArray([MillerValue.FromFloat(double.NaN)]), MillerValue.FromInt(3));

        Assert.AreSame(MillerValue.True, result);
    }

    [TestMethod]
    [DataRow("hi", "true")]
    [DataRow("hello", "false")]
    public void HasValue_BytesAmongBytes_ComparesTheBytes(string sought, string expected)
    {
        MillerValue collection = MillerValue.FromArray([MillerValue.FromBytes("hi"u8.ToArray())]);

        MillerValue result = CollectionsCalls.Call("hasvalue", collection, CollectionsCalls.Call("bytes", MillerValue.FromString(sought)));

        Assert.AreEqual(expected, result.OutputText);
    }
}
