namespace Snip.Miller;

[TestClass]
public sealed class MillerCollectionTextTests
{
    [TestMethod]
    [DataRow("$m = {\"x\":[1,{\"y\":2}]}", "a 1\nb 2\nm {\n  \"x\": [\n    1,\n    {\n      \"y\": 2\n    }\n  ]\n}\n\na 3\nb 4\nm {\n  \"x\": [\n    1,\n    {\n      \"y\": 2\n    }\n  ]\n}\n", DisplayName = "map")]
    [DataRow("$m = [1,{\"y\":2}]", "a 1\nb 2\nm [\n  1,\n  {\n    \"y\": 2\n  }\n]\n\na 3\nb 4\nm [\n  1,\n  {\n    \"y\": 2\n  }\n]\n", DisplayName = "array")]
    public void Render_CollectionFieldWithoutFlatten_WritesItsMultiLineJson(string program, string expected)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--icsv", "--oxtab", "--no-auto-flatten", "put", program, "in.csv");

        Assert.AreEqual((0, expected, string.Empty), (exitCode, output, error));
    }
}
