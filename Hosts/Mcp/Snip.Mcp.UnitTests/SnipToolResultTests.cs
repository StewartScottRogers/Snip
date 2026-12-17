using System.Text.Json;

namespace Snip.Mcp;

[TestClass]
public sealed class SnipToolResultTests
{
    [TestMethod]
    public void ToJson_WritesTheExitCodeAndBothStreams()
    {
        SnipToolResult result = new(1, "<é>\n", "say \"no\"", IsError: false);

        Assert.AreEqual("""{"exitCode":1,"standardOutput":"<é>\n","standardError":"say \"no\""}""", result.ToJson());
    }

    [TestMethod]
    public void ToJson_LoneSurrogateInAStream_WritesTheReplacementCharacter()
    {
        SnipToolResult result = new(0, "a\ud800b", string.Empty, IsError: false);

        JsonElement json = JsonElement.Parse(result.ToJson());

        Assert.AreEqual("a\ufffdb", json.GetProperty("standardOutput").GetString());
    }
}
