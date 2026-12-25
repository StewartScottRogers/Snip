namespace Snip.Miller;

/// <summary><c>-S</c>, <c>-A</c> and <c>-O</c> decide the types of a whole run, wherever they are given; every answer is measured from mlr 6.24.0.</summary>
[TestClass]
public sealed class MillerTypeInferenceTests
{
    private const string Types = "print typeof($a).typeof($b)";

    [TestMethod]
    [DataRow(new[] { "-S" }, "stringstring\n")]
    [DataRow(new[] { "-A" }, "floatstring\n")]
    [DataRow(new[] { "-O" }, "intint\n")]
    [DataRow(new[] { "-S", "-A" }, "floatstring\n", DisplayName = "-A last")]
    [DataRow(new[] { "-A", "-S" }, "stringstring\n", DisplayName = "-S last")]
    [DataRow(new[] { "-S", "-O" }, "intint\n", DisplayName = "-O last")]
    public void Run_MainFlags_TheLastDecides(string[] flags, string expected) => AssertPrints(expected, [.. flags, "put", "-q", Types]);

    [TestMethod]
    [DataRow(new string[0], "stringstring\n")]
    [DataRow(new[] { "-A" }, "floatstring\n", DisplayName = "a main flag comes later")]
    public void Run_FlagInMlrrc_ComesBeforeTheMainFlags(string[] flags, string expected)
    {
        FakeMillerSystem system = new();
        system.Variables["MLRRC"] = "rc";
        system.Files.Files["rc"] = "infer-none\n";

        AssertPrints(system, expected, [.. flags, "put", "-q", Types]);
    }

    [TestMethod]
    [DataRow("stringstring\n", "put", "-q", Types, "then", "tee", "-S", "x")]
    [DataRow("stringstring\n", "-A", "put", "-q", Types, "then", "split", "-S", "-n", "1")]
    [DataRow("floatstring\n", "-S", "put", "-A", "-q", Types)]
    [DataRow("intint\n", "tee", "-S", "x", "then", "put", "-q", Types, "then", "filter", "-O", "true")]
    [DataRow("stringstring\n", "tee", "-S", "x", "then", "put", "-q", Types, "--", "-A")]
    [DataRow("intstring\n", "put", "-S", "-q", Types)]
    public void Run_VerbFlags_DecideForTheWholeRunAfterTheMainFlags(string expected, params string[] arguments) => AssertPrints(expected, arguments);

    [TestMethod]
    [DataRow("-S", "floatfloat\n", "then", "tee", "-A", "x", DisplayName = "a later verb's flag decides for the left file")]
    [DataRow("-S", "stringstring\n", DisplayName = "join's flag decides for both files")]
    public void Run_JoinFlag_DecidesForBothFiles(string joinFlag, string expected, params string[] later)
    {
        FakeMillerSystem system = new();
        system.Files.Files["left"] = "a=5,c=7\n";

        AssertPrints(system, expected, ["join", joinFlag, "-j", "a", "-f", "left", "then", "put", "-q", "print typeof($c).typeof($d)", .. later]);
    }

    /// <summary>A verb is built with the inference in force so far; without a main flag that is already the last verb's, from mlr's first reading.</summary>
    [TestMethod]
    [DataRow("intint\n", "put", "-s", "x=010", "end{print typeof(@x).typeof(splita(\"010\",\",\")[1])}", "then", "tee", "-O", "x")]
    [DataRow("stringfloat\n", "-S", "put", "-s", "x=1", "end{print typeof(@x).typeof(splita(\"1\",\",\")[1])}", "then", "tee", "-A", "x")]
    [DataRow("stringfloat\n", "tee", "-S", "x", "then", "put", "-s", "x=1", "end{print typeof(@x).typeof(splita(\"1\",\",\")[1])}", "then", "tee", "-A", "x")]
    public void Run_TextOnTheCommandLine_IsInferredAsItsVerbIsBuilt(string expected, params string[] arguments) => AssertPrints(expected, ["-n", .. arguments]);

    /// <summary>A field is never a boolean, but text in a program and a verb's argument is, also with <c>-S</c>.</summary>
    [TestMethod]
    [DataRow("-S")]
    [DataRow("-A")]
    [DataRow("-O")]
    public void Run_BooleanWord_IsABooleanInAProgramOnly(string flag) => AssertPrints(
        "bool\nbool\nbool\nstring\n",
        [flag, "put", "-q", "-s", "x=true", "print typeof(@x);print typeof(clean_whitespace(\" true \"));print typeof(splita(\"false\",\",\")[1])", "then", "put", "-q", "end{print typeof(strip(\"true\"))}"]);

    private static void AssertPrints(string expected, string[] arguments) => AssertPrints(new FakeMillerSystem(), expected, arguments);

    private static void AssertPrints(FakeMillerSystem system, string expected, string[] arguments)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, "a=5,b=010,d=2\n", arguments);

        Assert.AreEqual((0, string.Empty, expected), (exitCode, error, output));
    }
}
