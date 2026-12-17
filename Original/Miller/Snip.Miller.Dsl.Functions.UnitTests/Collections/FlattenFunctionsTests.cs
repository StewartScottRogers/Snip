namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

// Expected values measured with mlr 6.24.0: mlr -n put 'end{print flatten(...)}' and so on.
[TestClass]
public sealed class FlattenFunctionsTests
{
    [TestMethod]
    [DataRow("{\"a\":{\"b\":1,\"c\":[2,{}]},\"d\":[]}|\".\"", "{\"a.b\": 1, \"a.c.1\": 2, \"a.c.2\": \"{}\", \"d\": \"[]\"}")]
    [DataRow("\"p\"|\".\"|{\"a\":{\"b\":1},\"c\":{}}", "{\"p.a.b\": 1, \"p.c\": \"{}\"}")]
    [DataRow("\"\"|\":\"|[1,[2]]", "{\"1\": 1, \"2:1\": 2}")]
    [DataRow("\"p\"|\".\"|3", "3")]
    [DataRow("3|\".\"", "3")]
    [DataRow("\"p\"|\".\"|{}", "{\"p\": \"{}\"}")]
    [DataRow("\"p\"|\".\"|[]", "{\"p\": \"[]\"}")]
    [DataRow("{}|\".\"", "{}")]
    [DataRow("[]|\".\"", "{}")]
    [DataRow("\"\"|\".\"|{}", "{}")]
    [DataRow("\"\"|\".\"|{\"a\":{}}", "{\"a\": \"{}\"}")]
    [DataRow("1|\".\"|{\"a\":1}", "(error)")]
    [DataRow("\"p\"|1|{\"a\":1}", "(error)")]
    [DataRow("\"p\"|\"\"|{\"a\":{\"b\":1}}", "(error)")]
    [DataRow("{\"a\":{\"b\":1}}|1", "(error)")]
    [DataRow("absent|\".\"|{\"a\":{\"b\":1}}", "(error)")]
    [DataRow("\"p\"|\".\"|absent", "(absent)")]
    public void Flatten_Arguments_GivesMillersAnswer(string arguments, string expected)
    {
        string result = CollectionsCalls.Run("flatten", arguments);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("{\"a.b\":1,\"a.c\":2,\"d\":\"{}\",\"e\":\"[]\"}|\".\"", "{\"a\": {\"b\": 1, \"c\": 2}, \"d\": {}, \"e\": []}")]
    [DataRow("{\"x.1\":1,\"x.2\":2}|\".\"", "{\"x\": [1, 2]}")]
    [DataRow("{\"x.1\":1,\"x.3\":2}|\".\"", "{\"x\": {\"1\": 1, \"3\": 2}}")]
    [DataRow("{\"a\":1,\"a.b\":2}|\".\"", "{\"a\": {\"b\": 2}}")]
    [DataRow("{\"a.b\":2,\"a\":1}|\".\"", "{\"a\": 1}")]
    [DataRow("{\"a..b\":1,\".c\":2,\"d.\":3}|\".\"", "{\"a..b\": 1, \".c\": 2, \"d.\": 3}")]
    [DataRow("{\"1.1\":5}|\".\"", "{\"1\": [5]}")]
    [DataRow("{\"a.1.b\":5,\"a.2\":6}|\".\"", "{\"a\": [{\"b\": 5}, 6]}")]
    [DataRow("{\"a:b\":1}|\":\"", "{\"a\": {\"b\": 1}}")]
    [DataRow("{\"a.b\":\"{}\"}|\".\"", "{\"a\": {\"b\": {}}}")]
    [DataRow("{\"a.b\":[1,2]}|\".\"", "{\"a\": {\"b\": [1, 2]}}")]
    [DataRow("{\"a.b.c\":1,\"a.b\":2}|\".\"", "{\"a\": {\"b\": 2}}")]
    [DataRow("{\"a\":[1],\"a.1\":5}|\".\"", "{\"a\": [1]}")]
    [DataRow("{\"a\":\"x\",\"a.1\":5}|\".\"", "{\"a\": [5]}")]
    [DataRow("{\"a.1\":5,\"a.x\":6}|\".\"", "{\"a\": {\"1\": 5, \"x\": 6}}")]
    [DataRow("3|\".\"", "3")]
    [DataRow("absent|\".\"", "(absent)")]
    [DataRow("{\"a.b\":1}|1", "(error)")]
    [DataRow("{\"a.b\":1}|\"\"", "(error)")]
    public void Unflatten_Arguments_GivesMillersAnswer(string arguments, string expected)
    {
        string result = CollectionsCalls.Run("unflatten", arguments);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void Unflatten_ErrorValue_KeepsItInPlace()
    {
        MillerMap input = new();
        input.Put("a.b", MillerValue.Error);

        MillerValue result = CollectionsCalls.Call("unflatten", MillerValue.FromMap(input), MillerValue.FromString("."));

        Assert.AreSame(MillerValue.Error, result.MapValue.Get("a").MapValue.Get("b"));
    }
}
