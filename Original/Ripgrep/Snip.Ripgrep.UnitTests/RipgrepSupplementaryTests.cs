using System.Text;

namespace Snip.Ripgrep;

/// <summary>Pins what <c>snip search</c> prints for a file with a character past U+FFFF. Every expected text was measured on rg 16.0.0.</summary>
[TestClass]
public sealed class RipgrepSupplementaryTests : IDisposable
{
    private readonly RipgrepFixture fixture = new();

    public RipgrepSupplementaryTests() => fixture.Write("emoji.txt", Encoding.UTF8.GetBytes("hello \U0001F600\nhello\n"));

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [DataRow("12\n", "--count-matches", ".")]
    [DataRow("0:h\n1:e\n2:l\n3:l\n4:o\n5: \n6:\U0001F600\n11:h\n12:e\n13:l\n14:l\n15:o\n", "-o", "-b", ".")]
    [DataRow("1\n", "-c", "^hello [^a]$")]
    [DataRow("[h][e][l][l][o][ ][\U0001F600]\n[h][e][l][l][o]\n", "-r", "[$0]", ".")]
    [DataRow("hello[ ][\U0001F600][\n]hello[\n]\n", "-U", "-r", "[$0]", "[^a-z]")]
    [DataRow("6:\U0001F600\n", "-U", "-o", "-b", "\\W\\n")]
    [DataRow("o \U0001F600\n", "-o", "-i", "[\U0001F601-\U0001F603]|O \U0001F600")]
    public void Run_CharacterPastTheBasicPlane_IsOne(string expected, params string[] arguments) =>
        Assert.AreEqual(new RunResult(0, expected, string.Empty), fixture.Run([.. arguments, "emoji.txt"]));

    [TestMethod]
    public void Run_Json_GivesTheCharacterOneSubmatch()
    {
        string output = fixture.Run(["--json", ".", "emoji.txt"]).Output;

        StringAssert.Contains(output, "{\"match\":{\"text\":\" \"},\"start\":5,\"end\":6},{\"match\":{\"text\":\"\U0001F600\"},\"start\":6,\"end\":10}]}}\n");
    }
}
