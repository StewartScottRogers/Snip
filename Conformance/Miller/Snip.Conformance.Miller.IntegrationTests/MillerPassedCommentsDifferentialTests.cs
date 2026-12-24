using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares where <c>--pass-comments</c> puts comment lines with the pinned mlr 6.24.0. Left out, as KnownDifferences.txt says: comments in the
/// left file of <c>join -s</c> and in an XTAB left file, where mlr crashes, bytes that are not UTF-8, and more than a batch after <c>head</c>, where
/// mlr's own output differs from run to run.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerPassedCommentsDifferentialTests
{
    private const string LongComment = "long";

    private static readonly FixtureTreeBuilder Files = new FixtureTreeBuilder()
        .AddFile("f.csv", "#first\na,b\n#h\n1,2\n#x\n#y\n3,4\n#last\n")
        .AddFile("f.tsv", "#first\na\tb\n#h\n1\t2\n#x\n#y\n3\t4\n#last\n")
        .AddFile("f.dkvp", "#first\na=1,b=2\n#x\n#y\na=3,b=4\n#last\n")
        .AddFile("f.nidx", "#first\n1 2\n#x\n#y\n3 4\n#last\n")
        .AddFile("f.pprint", "#first\na b\n#h\n1 2\n#x\n#y\n3 4\n#last\n")
        .AddFile("f.md", "#first\n| a | b |\n| --- | --- |\n#h\n| 1 | 2 |\n#x\n#y\n| 3 | 4 |\n#last\n")
        .AddFile("f.xtab", "#first\na 1\n#in\nb 2\n#x\n\n#y\na 3\nb 4\n#last\n")
        .AddFile("f.json", "#first\n{\"a\":1,\"b\":2}\n#x\n#y\n{\"a\":3,\"b\":4}\n#last\n")
        .AddFile("array.json", "#first\n[\n#h\n{\"a\":1,\n#in\n\"b\":2},\n#x\n{\"a\":3,\"b\":4}\n]\n#last\n")
        .AddFile("bad.json", "{\"a\":1,\"b\":2}\n#x\n{\"a\":3,\"b\":")
        .AddFile("only.txt", "#only\n#two\n")
        .AddFile("unended.txt", "#only")
        .AddFile("crlf.csv", "a,b\r\n1,2\r\n#x\r\n3,4\r\n#z\r\n")
        .AddFile("escapes.csv", "a,b\n1,2\n#\u001b[31mred\u001b[0m\ta\\tb\n3,4\n")
        .AddFile("lead.csv", "a,b\n1,2\n   #x,y\n")
        .AddFile("percent.dkvp", "%%c1\na=1\n%%c2\na=3\n")
        .AddFile("badleft.csv", "a,b\n1,2\n3\n")
        .AddFile(LongComment, "a=1\n#" + new string('z', 300_000) + "\na=2\n")
        .AddFile("many.csv", Many("a,b\n", number => $"{number},x\n"))
        .AddFile("many.json", Many(string.Empty, number => $"{{\"a\":{number}}}\n"));

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--icsv", "f.csv")]
    [DataRow("--icsvlite", "f.csv")]
    [DataRow("--itsv", "f.tsv")]
    [DataRow("--idkvp", "f.dkvp")]
    [DataRow("--inidx --ifs space", "f.nidx")]
    [DataRow("--ipprint", "f.pprint")]
    [DataRow("--imd", "f.md")]
    [DataRow("--ixtab", "f.xtab")]
    [DataRow("--ijson", "f.json")]
    [DataRow("--ijson", "array.json")]
    [DataRow("--ijsonl", "f.json")]
    public async Task Data_EachInputFormat_MatchesMlr(string format, string file)
    {
        foreach (string rest in new[]
        {
            "--ojson cat", "--ojson --records-per-batch 1 cat", "--opprint cat", "--oxtab tac", "--ocsv head -n 1 then put $z=NR", "--ojsonl nothing",
            "--ojsonl cat then seqgen --stop 2",
        })
        {
            await this.CompareAsync([.. format.Split(' '), .. rest.Split(' '), file]);
        }

        await this.CompareAsync([.. format.Split(' '), "--ojson", "cat", "only.txt", file, "unended.txt", file]);
    }

    [TestMethod]
    [DataRow("--ojson", "put", "print NR")]
    [DataRow("--ojson", "put", "-q", "emit mapsum($*,{\"n\":NR})")]
    [DataRow("--ojson", "put", "print > stdout, NR")]
    [DataRow("--ojson", "put", "-q", "tee > \"t_\".NR, $*")]
    [DataRow("--ojson", "tee", "copy", "then", "put", "$z=1")]
    [DataRow("--ojson", "split", "-n", "1", "--prefix", "part")]
    [DataRow("--ojson", "-n", "put", "end{print 1}")]
    [DataRow("--ojson", "join", "-j", "a", "-f", "f.csv")]
    [DataRow("--ojson", "join", "--np", "--ul", "--ur", "-j", "a", "-f", "only.txt")]
    [DataRow("--ojson", "join", "-j", "a", "-f", "nosuch", "then", "put", "end{print \"e\"}")]
    [DataRow("--ojson", "join", "-j", "a", "-f", "badleft.csv", "then", "put", "end{print \"e\"}")]
    [DataRow("--ojson", "put", "NR==2{$z=asserting_null($a)}")]
    [DataRow("--ocsv", "put", "NR==2{unset $a}")]
    [DataRow("--ojson", "tee", "copy", "then", "put", "NR==2{$z=asserting_null($a)}")]
    [DataRow("--ojson", "tee", "nosuch/x")]
    public Task Data_VerbsOverCsv_MatchesMlr(params string[] arguments) => this.CompareAsync(["--icsv", .. arguments, "f.csv"]);

    [TestMethod]
    [DataRow("--icsv", "--ojson", "cat", "crlf.csv")]
    [DataRow("--icsvlite", "--ojson", "cat", "crlf.csv")]
    [DataRow("--icsv", "--ojson", "cat", "escapes.csv")]
    [DataRow("--ojson", "cat", LongComment)]
    [DataRow("--icsv", "--ojsonl", "--csv-trim-leading-space", "cat", "lead.csv", "f.csv")]
    [DataRow("--icsv", "--ojsonl", "--csv-trim-leading-space", "join", "-j", "a", "-f", "lead.csv", "f.csv")]
    [DataRow("--ijson", "--ojson", "cat", "bad.json")]
    [DataRow("--ijson", "--ojson", "--records-per-batch", "1", "cat", "bad.json")]
    [DataRow("--ijson", "--ojson", "cat", "bad.json", "f.json")]
    [DataRow("--pass-comments-with", "%%", "--ojson", "cat", "percent.dkvp")]
    public Task Data_ParticularComments_MatchesMlr(params string[] arguments) => this.CompareAsync(arguments);

    [TestMethod]
    [DataRow("--icsv", "many.csv")]
    [DataRow("--ijson", "many.json")]
    public async Task Data_CommentsOverManyBatches_MatchesMlr(string format, string file)
    {
        foreach (string batchSize in new[] { "1", "7", "500" })
        {
            await this.CompareAsync([format, "--ojsonl", "--records-per-batch", batchSize, "cat", file]);
        }
    }

    private static string Many(string header, Func<int, string> record)
    {
        StringBuilder text = new(header);
        for (int number = 1; number <= 1600; number++)
        {
            text.Append(record(number)).Append(number % 7 == 0 ? $"#c{number}\n" : string.Empty);
        }

        return text.ToString();
    }

    private Task CompareAsync(string[] arguments) =>
        MillerComparer.AssertMatchesOnFilesAsync(TestContext, Files, [], ["--pass-comments", .. arguments]);
}
