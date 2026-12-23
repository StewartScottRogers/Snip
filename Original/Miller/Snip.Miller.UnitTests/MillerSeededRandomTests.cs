namespace Snip.Miller;

/// <summary><c>snip data --seed</c>, against output measured from mlr 6.24.0 with the same command lines.</summary>
[TestClass]
public sealed class MillerSeededRandomTests
{
    [TestMethod]
    public void Run_SeedOneAndUrandint_GivesMlrsBytes()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--icsv", "--ojson", "--seed", "1", "put", "$r = urandint(1,1000)", "in.csv");

        Assert.AreEqual((0, "[\n{\n  \"a\": 1,\n  \"b\": 2,\n  \"r\": 605\n},\n{\n  \"a\": 3,\n  \"b\": 4,\n  \"r\": 941\n}\n]\n", string.Empty), (exitCode, output, error));
    }

    [TestMethod]
    [DataRow("0", "0.9451961492941164\n1052117029\n656\n-1.592421203002247\nc\n")]
    [DataRow("-5", "0.1964231528691937\n2061878183\n21\n1.0254222414788265\na\n")]
    [DataRow("0x10", "0.9740130734617235\n3582022838\n753\n0.9504284056798804\nd\n")]
    [DataRow("0xffffffffffffffff", "0.3951876009960174\n256193504\n336\n2.2166947729945923\nc\n")]
    [DataRow("9223372036854775807", "0.6046602879796196\n4039455774\n665\n1.2828564039023513\nc\n")]
    public void Run_SeedAndEveryRandomFunction_DrawsInMlrsOrder(string seed, string expected)
    {
        const string Program = "end{print urand(); print urand32(); print urandint(1,1000); print urandrange(-2,5.5); print urandelement([\"a\",\"b\",\"c\",\"d\",\"e\"])}";

        (int exitCode, string output, string error) = FakeMillerSystem.Run("-n", "--seed", seed, "put", Program);

        Assert.AreEqual((0, expected, string.Empty), (exitCode, output, error));
    }
}
