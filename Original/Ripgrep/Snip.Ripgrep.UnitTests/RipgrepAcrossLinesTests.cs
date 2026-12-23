using System.Text;

namespace Snip.Ripgrep;

/// <summary>
/// Pins <c>-U</c> and <c>--null-data</c> as rg 16.0.0 answers them over the same files. The lines of <c>--json</c> that hold
/// times, <c>end</c> and <c>summary</c>, are left out.
/// </summary>
[TestClass]
public sealed class RipgrepAcrossLinesTests : IDisposable
{
    private readonly RipgrepFixture fixture = new();

    public RipgrepAcrossLinesTests()
    {
        fixture.Write("a.txt", "one\nbeta\ntwo one\nbeta x\nend\n");
        fixture.Write("c.txt", "x\nbar\n\n\nlast bar\nfoo");
        fixture.Write("m.txt", "one\r\nbeta\r\none\nbeta");
        fixture.Write("n.txt", "one\0two\nthree\0four\0");
        fixture.Write("u.txt", [0xFF, .. Encoding.UTF8.GetBytes(" one\nb\u00e9ta\n")]);
    }

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [DataRow("-U one\\nbeta a.txt", 0, "one\nbeta\ntwo one\nbeta x\n")]
    [DataRow("-U -n one\\nbeta a.txt", 0, "1:one\n2:beta\n3:two one\n4:beta x\n")]
    [DataRow("-U -c one\\nbeta a.txt", 0, "2\n")]
    [DataRow("-U --count-matches one\\nbeta a.txt", 0, "2\n")]
    [DataRow("-U -on one\\nbeta a.txt", 0, "1:one\n2:beta\n3:one\n4:beta\n")]
    [DataRow("-U -r <$0> one\\nbeta a.txt", 0, "<one\nbeta>\ntwo <one\nbeta> x\n")]
    [DataRow("-U -r $2-$1 (n)e\\n(b) a.txt", 0, "ob-neta\ntwo ob-neta x\n")]
    [DataRow("-U -o -r <$0> one\\nbeta a.txt", 0, "<one\nbeta>\n<one\nbeta>\n")]
    [DataRow("-U --vimgrep one\\nbeta a.txt", 0, "a.txt:1:1:one\na.txt:3:5:two one\n")]
    [DataRow("-U --json one\\nbeta a.txt", 0, "{\"type\":\"begin\",\"data\":{\"path\":{\"text\":\"a.txt\"}}}\n{\"type\":\"match\",\"data\":{\"path\":{\"text\":\"a.txt\"},\"lines\":{\"text\":\"one\\nbeta\\n\"},\"line_number\":1,\"absolute_offset\":0,\"submatches\":[{\"match\":{\"text\":\"one\\nbeta\"},\"start\":0,\"end\":8}]}}\n{\"type\":\"match\",\"data\":{\"path\":{\"text\":\"a.txt\"},\"lines\":{\"text\":\"two one\\nbeta x\\n\"},\"line_number\":3,\"absolute_offset\":9,\"submatches\":[{\"match\":{\"text\":\"one\\nbeta\"},\"start\":4,\"end\":12}]}}\n")]
    [DataRow("-U --column one\\nbeta a.txt", 0, "1:1:one\n2:1:beta\n3:1:two one\n4:1:beta x\n")]
    [DataRow("-U -ob one\\nbeta a.txt", 0, "0:one\n0:beta\n13:one\n13:beta\n")]
    [DataRow("-U -n -C1 x\\nend a.txt", 0, "3-two one\n4:beta x\n5:end\n")]
    [DataRow("-U -n -v -A1 one\\nbeta a.txt", 0, "5:end\n")]
    [DataRow("-U -v one\\nbeta a.txt", 0, "end\n")]
    [DataRow("-U -m1 -n -A1 one\\nbeta a.txt", 0, "1:one\n2:beta\n3-two one\n")]
    [DataRow("-U -l one\\nbeta a.txt", 0, "a.txt\n")]
    [DataRow("-U --files-without-match one\\nbeta a.txt", 1, "")]
    [DataRow("-U -q one\\nbeta a.txt", 0, "")]
    [DataRow("-U nomatch\\n a.txt", 1, "")]
    [DataRow("-U -x one\\nbeta a.txt", 0, "one\nbeta\n")]
    [DataRow("-U -w one\\nbeta a.txt", 0, "one\nbeta\ntwo one\nbeta x\n")]
    [DataRow("-U -n --passthru x\\nend a.txt", 0, "1-one\n2-beta\n3-two one\n4:beta x\n5:end\n")]
    [DataRow("-U --color=always one\\nbeta a.txt", 0, "\e[0m\e[1m\e[31mone\e[0m\n\e[0m\e[1m\e[31mbeta\e[0m\ntwo \e[0m\e[1m\e[31mone\e[0m\n\e[0m\e[1m\e[31mbeta\e[0m x\n")]
    [DataRow("-U --multiline-dotall -c one.*beta a.txt", 0, "1\n")]
    [DataRow("-U -c one.*beta a.txt", 1, "")]
    [DataRow("-U -c (?s)one.*?beta a.txt", 0, "2\n")]
    [DataRow("-U -o [ab\\n]* a.txt", 0, "b\na\nb\na\n")]
    [DataRow("-U --count-matches x* c.txt", 0, "19\n")]
    [DataRow("-U -B1 -n \\z a.txt", 1, "5-end\n")]
    [DataRow("-U -c \\z a.txt", 1, "")]
    [DataRow("-U -P -o (?<=one\\n)beta a.txt", 0, "beta\nbeta\n")]
    [DataRow("-U -P -o one(?=\\nbeta) a.txt", 0, "one\none\n")]
    [DataRow("-U -c a|\\n c.txt", 0, "8\n")]
    [DataRow("-U one\\nbeta m.txt", 0, "one\nbeta\n")]
    [DataRow("-U --crlf -n beta$\\sone m.txt", 1, "")]
    [DataRow("-U -o one\\nb.ta u.txt", 0, "one\nbéta\n")]
    [DataRow("-U -M3 --vimgrep e\\nb a.txt", 0, "a.txt:1:3:one\na.txt:3:7:[Omitted long line with 2 matches]\na.txt:4:1:[Omitted long line with 2 matches]\n")]
    [DataRow("-U --stop-on-nonmatch one a.txt", 0, "one\n")]
    [DataRow("-U --no-multiline one a.txt", 0, "one\ntwo one\n")]
    [DataRow("-U -v -B1 -n -o one\\nbeta a.txt", 0, "4-beta x\n5:end\n")]
    [DataRow("-U -v -B1 -n --column \\w+\\n a.txt", 1, "")]
    [DataRow("-U -v -B2 -n -r X x\\nend|two a.txt", 0, "1:one\n2:beta\n")]
    [DataRow("-U -v -B1 -n --column x\\n a.txt", 0, "1:one\n2:beta\n3:two one\n4-6-beta x\n5:end\n")]
    [DataRow("-U -v -B1 --color=always x\\n a.txt", 0, "one\nbeta\ntwo one\nbeta \e[0m\e[1m\e[31mx\e[0m\nend\n")]
    public void Run_Multiline_PrintsWhatRipgrepDoes(string arguments, int exitCode, string expected) =>
        Assert.AreEqual(new RunResult(exitCode, expected, string.Empty), WithoutTimes(fixture.Run(arguments)));

    [TestMethod]
    [DataRow("--null-data one n.txt", 0, "one\0")]
    [DataRow("--null-data -n o n.txt", 0, "1:one\02:two\nthree\03:four\0")]
    [DataRow("--null-data -c o n.txt", 0, "3\0")]
    [DataRow("--null-data --count-matches o n.txt", 0, "3\0")]
    [DataRow("--null-data -o o. n.txt", 0, "on\0ou\0")]
    [DataRow("--null-data -r X one n.txt", 0, "X\0")]
    [DataRow("--null-data -v o n.txt", 1, "")]
    [DataRow("--null-data -A1 -n one n.txt", 0, "1:one\02-two\nthree\0")]
    [DataRow("--null-data --vimgrep t n.txt", 0, "n.txt:2:1:two\nthree\0n.txt:2:5:two\nthree\0")]
    [DataRow("--null-data --json two n.txt", 0, "{\"type\":\"begin\",\"data\":{\"path\":{\"text\":\"n.txt\"}}}\n{\"type\":\"match\",\"data\":{\"path\":{\"text\":\"n.txt\"},\"lines\":{\"text\":\"two\\nthree\\u0000\"},\"line_number\":2,\"absolute_offset\":4,\"submatches\":[{\"match\":{\"text\":\"two\"},\"start\":0,\"end\":3}]}}\n")]
    [DataRow("--null-data -l one n.txt", 0, "n.txt\0")]
    [DataRow("--null-data -H one n.txt", 0, "n.txt:one\0")]
    [DataRow("--null-data --heading -H one n.txt", 0, "n.txt\0one\0")]
    [DataRow("--null-data -x four n.txt", 0, "four\0")]
    [DataRow("--null-data ^t n.txt", 0, "two\nthree\0")]
    [DataRow("--null-data -b four n.txt", 0, "14:four\0")]
    [DataRow("--null-data two\\nthree n.txt", 0, "two\nthree\0")]
    [DataRow("--null-data -M4 t n.txt", 0, "[Omitted long matching line]\0")]
    [DataRow("--null-data --color=always one n.txt", 0, "\e[0m\e[1m\e[31mone\e[0m\0")]
    [DataRow("-U --null-data one\\x00two n.txt", 0, "one\0two\nthree\0")]
    [DataRow("-U --null-data -c o n.txt", 0, "3\0")]
    [DataRow("-U --null-data -n -o two\\nthree n.txt", 0, "2:two\nthree\0")]
    [DataRow("-P --null-data ^t n.txt", 0, "two\nthree\0")]
    [DataRow("--null-data one a.txt", 0, "one\nbeta\ntwo one\nbeta x\nend\n\0")]
    [DataRow("--crlf --null-data four n.txt", 0, "four\0")]
    [DataRow("--null-data --heading --sort path -c o a.txt n.txt", 0, "a.txt:1\0n.txt:3\0")]
    [DataRow("--null-data --heading --sort path -o two a.txt n.txt", 0, "a.txt\0two\0\0n.txt\0two\0")]
    [DataRow("--null-data --crlf -n beta a.txt", 0, "2:beta\n4:beta x\n")]
    public void Run_NullData_PrintsWhatRipgrepDoes(string arguments, int exitCode, string expected) =>
        Assert.AreEqual(new RunResult(exitCode, expected, string.Empty), WithoutTimes(fixture.Run(arguments)));

    [TestMethod]
    public void Run_NullDataWithHeadingOnSeveralThreads_EndsTheSeparatorWithALineFeed()
    {
        RunResult result = fixture.Run("--null-data --heading -j2 -o two a.txt n.txt");

        CollectionAssert.Contains(new[] { "a.txt\0two\0\nn.txt\0two\0", "n.txt\0two\0\na.txt\0two\0" }, result.Output);
    }

    [TestMethod]
    [DataRow("--null-data", "\\x00", "\\0")]
    [DataRow("--no-multiline", "one\\nbeta", "\\n")]
    public void Run_PatternNamingWhatEndsALine_IsRefused(string option, string pattern, string named)
    {
        string error = $"rg: the literal \"{named}\" is not allowed in a regex\n\nConsider enabling multiline mode with the --multiline flag (or -U for short).\nWhen multiline mode is enabled, new line characters can be matched.\n";

        Assert.AreEqual(new RunResult(2, string.Empty, error), fixture.Run([option, pattern, "a.txt"]));
    }

    [TestMethod]
    public void Run_BinaryFileAcrossLines_IsReportedOrPassedOver()
    {
        fixture.Write("only/late.dat", "one\nbeta\nx\0y\none\nbeta\n");

        RunResult named = fixture.Run("-U one\\nbeta only/late.dat");
        RunResult walked = fixture.Run("-U one\\nbeta only");
        RunResult asText = fixture.Run("-U -c -a one\\nbeta only/late.dat");
        RunResult records = fixture.Run("--null-data -c one only");

        Assert.AreEqual(new RunResult(0, "binary file matches (found \"\\0\" byte around offset 10)\n", string.Empty), named);
        Assert.AreEqual(new RunResult(1, string.Empty, string.Empty), walked);
        Assert.AreEqual(new RunResult(0, "2\n", string.Empty), asText);
        Assert.AreEqual(new RunResult(0, RipgrepFixture.Native("only/late.dat:2\0"), string.Empty), records);
    }

    [TestMethod]
    public void Run_MatchThatLooksFarAhead_IsFoundButNotReplaced()
    {
        fixture.Write("far.txt", "one\n" + new string('x', 5000) + "\nend\n");

        Assert.AreEqual(new RunResult(0, "one\n", string.Empty), fixture.Run("-U -P -r X one(?=\\nx+\\nend) far.txt"));
        Assert.AreEqual(new RunResult(0, "X\n", string.Empty), fixture.Run("-U -P -r X one(?=\\nx) far.txt"));
    }

    [TestMethod]
    public void Run_LinesAfterLongTextThatIsNotAscii_AreFoundWhereTheyAre()
    {
        fixture.Write("long.txt", Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("\U0001F600\n", 600)) + "one\n\u00e9two\n"));

        Assert.AreEqual(new RunResult(0, "601:3000:one\n602:3000:\u00e9two\n", string.Empty), fixture.Run("-U -n -o -b one\\n.two long.txt"));
    }

    [TestMethod]
    public void Run_Pcre2PatternThatBacktracksWithoutEnd_IsGivenUpAsRipgrepDoes()
    {
        fixture.Write("aaa.txt", new string('a', 40) + "b\n");
        fixture.Environment = fixture.Environment with { BacktrackingLimit = TimeSpan.FromMilliseconds(50) };

        RunResult result = fixture.Run("-P (a+)+$ aaa.txt a.txt --sort path");

        Assert.AreEqual(new RunResult(2, "a.txt:beta\n", "rg: aaa.txt: PCRE2: error matching: match limit exceeded\n"), result);
    }

    [TestMethod]
    public void Run_FileTooLargeToHoldAcrossLines_IsReportedAndTheOthersSearched()
    {
        fixture.Write("large.txt", new string('a', 100));
        fixture.Environment = fixture.Environment with { WholeTextLimit = 99 };

        RunResult result = fixture.Run("-U -c e\\nb a.txt large.txt --sort path");

        Assert.AreEqual(
            new RunResult(2, "a.txt:2\n", "rg: large.txt: it holds more than 99 bytes, the most that snip can search across lines; --max-bytes searches its start\n"),
            result);
        Assert.AreEqual(0, fixture.Run("-U -c a|\\nb --max-bytes 10 large.txt").ExitCode);
    }

    [TestMethod]
    [DataRow("\n\n\n", "-o", "", "end.txt")]
    [DataRow("\n\n\n\n", "-o", "", "lf.txt")]
    [DataRow("3\n", "--count-matches", "", "end.txt")]
    [DataRow("4\n", "--count-matches", "", "lf.txt")]
    [DataRow("XeXnXd\n", "-r", "X", "", "end.txt")]
    [DataRow("XeXnXdX\n", "-r", "X", "", "lf.txt")]
    [DataRow("Xend\n", "-r", "X", "\\b", "end.txt")]
    [DataRow("XendX\n", "-r", "X", "\\b", "lf.txt")]
    [DataRow("end\n", "-o", "$", "end.txt")]
    [DataRow("\n", "-o", "$", "lf.txt")]
    [DataRow("end\n", "-r", "X", "$", "end.txt")]
    [DataRow("endX\n", "-r", "X", "$", "lf.txt")]
    [DataRow("end.txt:1:1:end\nend.txt:1:2:end\nend.txt:1:3:end\n", "--vimgrep", "", "end.txt")]
    [DataRow("lf.txt:1:1:end\nlf.txt:1:2:end\nlf.txt:1:3:end\nlf.txt:1:4:end\n", "--vimgrep", "", "lf.txt")]
    [DataRow("\n\n\n", "-P", "-o", "", "end.txt")]
    [DataRow("\n\n\n\n", "-P", "-o", "", "lf.txt")]
    [DataRow("{\"type\":\"begin\",\"data\":{\"path\":{\"text\":\"end.txt\"}}}\n{\"type\":\"match\",\"data\":{\"path\":{\"text\":\"end.txt\"},\"lines\":{\"text\":\"end\"},\"line_number\":1,\"absolute_offset\":0,\"submatches\":[{\"match\":{\"text\":\"\"},\"start\":0,\"end\":0},{\"match\":{\"text\":\"\"},\"start\":1,\"end\":1},{\"match\":{\"text\":\"\"},\"start\":2,\"end\":2}]}}\n", "--json", "", "end.txt")]
    [DataRow("{\"type\":\"begin\",\"data\":{\"path\":{\"text\":\"lf.txt\"}}}\n{\"type\":\"match\",\"data\":{\"path\":{\"text\":\"lf.txt\"},\"lines\":{\"text\":\"end\\n\"},\"line_number\":1,\"absolute_offset\":0,\"submatches\":[{\"match\":{\"text\":\"\"},\"start\":0,\"end\":0},{\"match\":{\"text\":\"\"},\"start\":1,\"end\":1},{\"match\":{\"text\":\"\"},\"start\":2,\"end\":2},{\"match\":{\"text\":\"\"},\"start\":3,\"end\":3}]}}\n", "--json", "", "lf.txt")]
    public void Run_EmptyMatchAtTheEndOfAFile_IsLeftOutWithoutALineFeed(string expected, params string[] arguments)
    {
        fixture.Write("end.txt", "end");
        fixture.Write("lf.txt", "end\n");

        Assert.AreEqual(new RunResult(0, expected, string.Empty), WithoutTimes(fixture.Run(arguments)));
    }

    private static RunResult WithoutTimes(RunResult result) => result with
    {
        Output = string.Concat(result.Output.Split('\n').Where(line => !line.StartsWith("{\"type\":\"end\"", StringComparison.Ordinal) && !line.EndsWith("\"type\":\"summary\"}", StringComparison.Ordinal)).Select((line, index) => index == 0 ? line : "\n" + line)),
    };
}
