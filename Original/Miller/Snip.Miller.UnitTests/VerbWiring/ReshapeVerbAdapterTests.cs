namespace Snip.Miller.VerbWiring;

[TestClass]
public sealed class ReshapeVerbAdapterTests
{
    [TestMethod]
    [DataRow(new[] { "-O" }, "8", DisplayName = "-O reads a leading zero as octal")]
    [DataRow(new string[0], "\"010\"", DisplayName = "a leading zero stays text")]
    public void Build_TypeInference_FollowsTheMainFlags(string[] flags, string expected)
    {
        FakeMillerSystem system = new();
        system.Files.Files["oct.csv"] = "a,b\n010,2\n";

        (int exitCode, string output, _) = FakeMillerSystem.RunWith(system, string.Empty, [.. flags, "--icsv", "--ojson", "reshape", "-i", "a,b", "-o", "k,v", "oct.csv"]);

        Assert.AreEqual((0, $"[\n{{\n  \"k\": \"a\",\n  \"v\": {expected}\n}},\n{{\n  \"k\": \"b\",\n  \"v\": 2\n}}\n]\n"), (exitCode, output));
    }

    [TestMethod]
    [DataRow(new[] { "--icsv", "reshape", "-q" }, "mlr reshape: option \"-q\" not recognized\n", DisplayName = "unknown flag")]
    [DataRow(new[] { "--icsv", "--ojson", "reshape", "-r", "(", "-o", "k,v", "in.csv" }, "mlr reshape: cannot compile regex [(]\n", DisplayName = "bad regex")]
    public void Build_BadArguments_GivesMillersMessage(string[] arguments, string expected)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((1, string.Empty, expected), (exitCode, output, error));
    }

    [TestMethod]
    public void Scan_Help_PrintsTheUsage()
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("reshape", "--help");

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, "Usage: mlr reshape [options]\nWide-to-long options:\n");
    }

    [TestMethod]
    [DataRow(new[] { "-O" }, "8", DisplayName = "-O")]
    [DataRow(new string[0], "\"010\"", DisplayName = "default")]
    public void Build_LongToWide_InfersTheNewFieldsAsTheMainFlagsSay(string[] flags, string expected)
    {
        FakeMillerSystem system = new();
        system.Files.Files["kv.csv"] = "k,v\nx,010\n";

        (int exitCode, string output, _) = FakeMillerSystem.RunWith(system, string.Empty, [.. flags, "--icsv", "--ojson", "reshape", "-s", "k,v", "kv.csv"]);

        Assert.AreEqual((0, $"[\n{{\n  \"x\": {expected}\n}}\n]\n"), (exitCode, output));
    }

    [TestMethod]
    [DataRow(new[] { "-O" }, "8", DisplayName = "-O")]
    [DataRow(new string[0], "\"010\"", DisplayName = "default")]
    public void Build_FillValue_IsInferredAsTheMainFlagsSay(string[] flags, string expected)
    {
        FakeMillerSystem system = new();
        system.Files.Files["emp.csv"] = "a,b\n,2\n";

        (int exitCode, string output, _) = FakeMillerSystem.RunWith(system, string.Empty, [.. flags, "--icsv", "--ojson", "fill-empty", "-v", "010", "emp.csv"]);

        Assert.AreEqual((0, $"[\n{{\n  \"a\": {expected},\n  \"b\": 2\n}}\n]\n"), (exitCode, output));
    }
}
