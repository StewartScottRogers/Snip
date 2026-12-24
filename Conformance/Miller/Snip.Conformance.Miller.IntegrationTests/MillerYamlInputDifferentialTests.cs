using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>Compares YAML input with the pinned mlr 6.24.0. No timestamp has an offset a computer is likely to have as its own, which mlr would name.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerYamlInputDifferentialTests
{
    private const string Collections = "a: 1\nb: {x: [1, {y: ~, z: {}}, []], w: \"t,u\"}\n---\n- a: 3\n  b: [p, [q, 5]]\n- {a: 4, b: {x: s}}\n";

    public TestContext TestContext { get; set; } = null!;

    // The exit code is checked for JSON only: mlr refuses to write some of these records as CSV, whose fields differ.
    private async Task AssertMatchesInEveryFormatAsync(string yaml, int exitCode)
    {
        foreach (string format in new[] { "--ojson", "--ocsv", "--odkvp" })
        {
            ProcessResult result = await MillerComparer.AssertMatchesWithInputAsync(TestContext, yaml, "--iyaml", format, "cat");
            Assert.IsTrue(format != "--ojson" || result.ExitCode == exitCode, $"exit code {result.ExitCode}");
        }
    }

    [TestMethod]
    [DataRow("", DisplayName = "empty")]
    [DataRow("# only a comment\n", DisplayName = "comment")]
    [DataRow("[]", DisplayName = "empty list")]
    [DataRow("{}", DisplayName = "empty record")]
    [DataRow("a: 1\nb: x y\n", DisplayName = "one record")]
    [DataRow("- a: 1\n- {a: 2}\n---\na: 3\n...\n---\n- a: 4\n", DisplayName = "several documents")]
    [DataRow(Collections, DisplayName = "nested collections")]
    [DataRow("\uFEFFa: \u00e9\U0001F600\n", DisplayName = "byte order mark")]
    public Task Documents_Cat_MatchesMlr(string yaml) => this.AssertMatchesInEveryFormatAsync(yaml, 0);

    [TestMethod]
    [DataRow("a: 0x1F\nb: 0o17\nc: 017\nd: 08\ne: 0b11\nf: 0b-1\ng: -0o7\nh: 1_000\ni: +5\nj: -0\nk: 1:30\nl: 0x\n", DisplayName = "whole numbers")]
    [DataRow("a: 9223372036854775807\nb: 9223372036854775808\nc: -9223372036854775808\nd: -9223372036854775809\ne: 18446744073709551616\n", DisplayName = "whole numbers around 64 bits")]
    [DataRow("a: 1e3\nb: .5\nc: 5.\nd: 1.e2\ne: 1e999\nf: 1e-999\ng: -0.0\nh: .inf\ni: -.INF\nj: .NaN\nk: .5_0\nl: 0.1\nm: 0x1.8p1\n", DisplayName = "floats")]
    [DataRow("a: ~\nb: null\nc:\nd: true\ne: FALSE\nf: yes\ng: tRue\nh: \"\"\ni: <<\n", DisplayName = "words")]
    [DataRow("a: \"7\"\nb: '0x1F'\nc: |\n  one\n  two\nd: >\n  one\n  two\ne: \"x\\ty\"\n", DisplayName = "quoted and block text")]
    [DataRow("a: 2020-01-01\nb: 2020-1-2t3:4:5.120Z\nc: 2020-1-2  3:4:5\nd: 2020-01-02T03:04:05+05:17\ne: 2020-02-30\nf: 2020-01-02 03:04:05Z\ng: 0000-1-1\n", DisplayName = "timestamps")]
    [DataRow("a: !!str 3\nb: !!int \"5\"\nc: !!float 3\nd: !!binary aGk=\ne: !foo 12\nf: ! 12\ng: !!set {x, y}\nh: !!timestamp \"2020-01-01\"\n", DisplayName = "tags")]
    [DataRow("1: a\n0x10: b\n1.5: c\n1e6: d\n~: e\ntrue: f\n2020-01-01: g\n18446744073709551615: h\n", DisplayName = "keys")]
    public Task Scalars_Cat_MatchesMlr(string yaml) => this.AssertMatchesInEveryFormatAsync(yaml, 0);

    [TestMethod]
    [DataRow("a: &b {x: 1}\nc: *b\n---\nd: *b\n", DisplayName = "aliases")]
    [DataRow("a: 1\n<<: {q: 2}\n", DisplayName = "merge")]
    [DataRow("a: &a {k: 1, l: {m: 1, n: 2}}\nb: {<<: *a, l: 5}\nc: {l: 5, <<: [{q: 1, k: 9}, *a]}\nd: {<<: {<<: {y: 1, k: 1}, k: 2}, a: 1}\n", DisplayName = "merges in merges")]
    [DataRow("x: 1\n<<: {0x1F: 1, 31: {z: 1, a: 2}, ~: 2, true: 3, \"\": 7, b: 9}\n", DisplayName = "numbers merged among text keys")]
    [DataRow("a: {5: 5, <<: {1: {k: 1, j: 2}, 0x1: {j: 1}}}\n", DisplayName = "keys that are the same number")]
    public Task AliasesAndMerges_Cat_MatchesMlr(string yaml) => this.AssertMatchesInEveryFormatAsync(yaml, 0);

    [TestMethod]
    [DataRow("a: *b\n", DisplayName = "unknown anchor")]
    [DataRow("a: 1\na: 2\n", DisplayName = "repeated key")]
    [DataRow("{a: 1, b: {c: 1, c: 2}, a: 3, a: 4}\n", DisplayName = "repeated keys")]
    [DataRow("x\n", DisplayName = "text")]
    [DataRow("---\n", DisplayName = "null")]
    [DataRow("a: 1\n---\n- 3\n", DisplayName = "record, then a list of an int")]
    [DataRow("a: 1\n---\na: [\n", DisplayName = "record, then text that is not YAML")]
    [DataRow("a: &a [*a]\n", DisplayName = "alias inside its anchor")]
    [DataRow("a: 1\n<<: 3\n", DisplayName = "merge of an int")]
    [DataRow("? [1, {b: ~, a: 1.5}, \"x\\u200b\"]\n: 1\n", DisplayName = "list as key")]
    [DataRow("1: 1\n<<: {? [1]: 2}\n", DisplayName = "merged list as key")]
    [DataRow("x: 1\n<<: {? [1]: 2}\n", DisplayName = "list merged among text keys")]
    [DataRow("a: !!int foo\n", DisplayName = "text that is not what its tag says")]
    [DataRow("a: !!binary \"@\"\n", DisplayName = "bad base64")]
    public Task Errors_Cat_MatchesMlr(string yaml) => this.AssertMatchesInEveryFormatAsync(yaml, 1);

    [TestMethod]
    public async Task NineLevelsOfNineAliases_Cat_MatchesMlr()
    {
        StringBuilder yaml = new("a0: &a0 [x,x,x,x,x,x,x,x,x]\n");
        for (int level = 1; level < 9; level++)
        {
            yaml.Append($"a{level}: &a{level} [{string.Join(',', Enumerable.Repeat($"*a{level - 1}", 9))}]\n");
        }

        ProcessResult result = await MillerComparer.AssertMatchesWithInputAsync(TestContext, yaml.ToString(), "--iyaml", "--ojson", "cat");

        Assert.AreEqual((1, "mlr: yaml: document contains excessive aliasing\n"), (result.ExitCode, Encoding.UTF8.GetString(result.StandardError.Span)));
    }

    [TestMethod]
    public async Task ErrorAfterFullBatches_Cat_MatchesMlr() => Assert.AreEqual(
        1,
        (await MillerComparer.AssertMatchesWithInputAsync(TestContext, "a: 1\n---\n- a: 2\n- 3\n", "--iyaml", "--ojson", "--records-per-batch", "1", "cat")).ExitCode);

    [TestMethod]
    [DataRow("--y2j", "cat")]
    [DataRow("--y2c", "cut", "-f", "a")]
    [DataRow("--iyaml", "--oyaml", "cat")]
    [DataRow("-i", "yaml", "--oxtab", "put", "$c = $a . \"x\"")]
    [DataRow("--iyaml", "--ojson", "--pass-comments", "cat")]
    [DataRow("--c2j", "join", "-i", "yaml", "-j", "a", "-f", "left.yaml", "in.csv")]
    [DataRow("--c2p", "join", "--np", "--ul", "-i", "yaml", "-j", "a", "-f", "left.yaml", "in.csv")]
    [DataRow("--iyaml", "--ojson", "put", "$f = FILENAME . FNR", "left.yaml", "left.yaml")]
    public async Task Flags_ReadYaml_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, "# c\n- a: 1\n  k: {x: 5}\n- a: 3\n  k: ~\n", arguments)).ExitCode);

    /// <summary>Lists only at mlr's deepest: maps that deep take it minutes. JSON Lines, since its indented JSON of a deep value does too.</summary>
    [TestMethod]
    [DataRow("[", "]", 10_000, 0, "--ojsonl", "cat")]
    [DataRow("[", "]", 10_001, 1, "--ojsonl", "cat")]
    [DataRow("[", "]", 10_000, 0, "--oyaml", "cat")]
    [DataRow("[", "]", 10_000, 0, "--ocsv", "cat")]
    [DataRow("[", "]", 10_000, 0, "--oxtab", "cat")]
    [DataRow("[", "]", 10_000, 0, "--ojsonl", "flatten", "then", "unflatten")]
    [DataRow("[", "]", 10_000, 0, "--ojsonl", "put", "$b = $a; $c = depth($a)")]
    [DataRow("{k: ", "}", 1_500, 0, "--ojsonl", "cat")]
    [DataRow("{k: ", "}", 1_500, 0, "--ocsv", "cat")]
    [DataRow("{k: ", "}", 1_500, 0, "--ojsonl", "flatten", "then", "unflatten")]
    public async Task DeeplyNested_Verbs_MatchMlr(string open, string close, int levels, int exitCode, string format, params string[] verb)
    {
        string yaml = "a: " + string.Concat(Enumerable.Repeat(open, levels)) + "7" + string.Concat(Enumerable.Repeat(close, levels)) + "\n";

        Assert.AreEqual(exitCode, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, yaml, ["--iyaml", format, .. verb])).ExitCode);
    }
}
