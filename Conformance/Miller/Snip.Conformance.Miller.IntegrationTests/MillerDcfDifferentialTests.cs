namespace Snip.Conformance.Miller;

/// <summary>Compares DCF input and output with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerDcfDifferentialTests
{
    private const string Control =
        "# c\nPackage: a\nDepends: b, c ,, d\nProvides: x, y\ndepends: e, f\nBuilt-Using:\nDescription: one\n two\n .\n   three  \n\tfour\nE:\n  x\nF: 007\nG:\nb.c : 2 : 3\n\n\n\nPackage: z\nPackage: y\n";

    private const string Nested =
        "{\"a\":{\"x\":1,\"y\":{\"z\":[1,{\"q\":2}]}},\"b\":[1,\"two\",[3,4],{}],\"c\":[],\"d\":{},\"e\":\"l1\\nl2\\r\\n\",\"f\":\"\",\"g\":1.50,\"h\":true,\"i\":null,\"j\":[null,true,\"\"]}\n{}\n{\"k k\":\"v\",\"l\\nm\":\"n\",\"o.p\":1}\n";

    private const string Signed =
        "-----BEGIN PGP SIGNED MESSAGE-----\nHash: SHA256\n\nSource: x\n- -Dash: 1\n- From: y\nT: trail   \n \nB: 2\n-----BEGIN PGP SIGNATURE-----\n\nabc=\n-----END PGP SIGNATURE-----\n\nAfter: 1\n";

    private const string NotSigned = "-----BEGIN PGP SIGNED MESSAGE-----\n\nS: x\n";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(Control, "--idcf", "--ojson", "cat")]
    [DataRow(Control, "--dcf", "cat")]
    [DataRow(Control, "--idcf", "--ocsv", "head", "-n", "1")]
    [DataRow(Control, "--idcf", "--oyaml", "cat")]
    [DataRow(Control, "--idcf", "--ojson", "--no-auto-unflatten", "cat")]
    [DataRow(Control, "--idcf", "--ojson", "--no-dedupe-field-names", "cat")]
    [DataRow(Control, "--idcf", "--ojson", "--pass-comments", "cat")]
    [DataRow(Control, "--idcf", "--ojson", "put", "$t = typeof($F); $v = $F + 1; $u = $F . 1; $d = typeof($Depends[1])")]
    [DataRow(Control, "--idcf", "--ojson", "--irs", ";", "cat")]
    [DataRow(Control, "-S", "--idcf", "--ojson", "cat")]
    [DataRow("a: 1\nDepends: x, y\n", "--c2p", "--idcf", "--ocsv", "cat")]
    [DataRow("a,b.c\n1,\"x\ny\"\n", "--icsv", "--odcf", "cat")]
    [DataRow(Nested, "--ijson", "--odcf", "cat")]
    [DataRow(Nested, "--ijson", "--odcf", "--no-auto-flatten", "--jvstack", "--jvquoteall", "cat")]
    [DataRow(Nested, "--ijson", "--odcf", "flatten")]
    [DataRow(Nested, "--ijson", "--odcf", "-C", "cat")]
    [DataRow("a: \u001b[1m\u0001\n", "--dcf", "cat")]
    [DataRow("a: 1\n", "--dcf", "--ofs", ";", "--ors", "X", "--ops", "=", "cat")]
    [DataRow("", "--idcf", "--ojson", "cat")]
    [DataRow("", "--dcf", "cat")]
    [DataRow("", "--ijson", "--odcf", "cat")]
    [DataRow("a: 1", "--idcf", "--ojson", "cat")]
    [DataRow("a: 1\r\n b\r\n\r\nc: 2", "--idcf", "--ojson", "cat")]
    [DataRow("\ufeffa: 1\n", "--idcf", "--ojson", "cat")]
    [DataRow("a: \u00a0x\u00a0\n   \n\t\nb: 2\n", "--idcf", "--ojson", "cat")]
    [DataRow(Signed, "--idcf", "--ojson", "cat")]
    public async Task Cat_MatchesMlr(string input, params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, arguments)).ExitCode);

    [TestMethod]
    [DataRow("a: 1\nnocolon\nb: 2\n", "--idcf", "--ojson", "cat")]
    [DataRow("a: 1\n\nnocolon\r\n", "--idcf", "--ojson", "cat")]
    [DataRow("a: 1\n\nb: 2\n\nbad\n", "--idcf", "--ojson", "--records-per-batch", "2", "cat")]
    [DataRow("; c\na: 1\n", "--idcf", "--ojson", "--skip-comments-with", ";", "cat")]
    [DataRow(NotSigned, "--idcf", "--ojson", "cat")]
    public async Task BrokenInput_MatchesMlr(string input, params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, arguments)).ExitCode);
}
