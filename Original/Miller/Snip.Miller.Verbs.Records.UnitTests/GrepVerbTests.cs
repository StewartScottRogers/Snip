using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Records;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0, unless a test says otherwise.</summary>
[TestClass]
public sealed class GrepVerbTests
{
    [TestMethod]
    [DataRow(new[] { "^a=1,b=x$" }, "a=1,b=x\n", DisplayName = "names and values")]
    [DataRow(new[] { "-v", "x" }, "a=2,b=Y\n", DisplayName = "inverted")]
    [DataRow(new[] { "-i", "y" }, "a=2,b=Y\n", DisplayName = "case ignored")]
    [DataRow(new[] { "-a", "^1,x$" }, "a=1,b=x\n", DisplayName = "values only, joined with commas")]
    [DataRow(new[] { "-a", "a" }, "", DisplayName = "values only, no names")]
    [DataRow(new[] { "-i", "-v", "-a", "X" }, "a=2,b=Y\n", DisplayName = "all flags")]
    [DataRow(new[] { "\"a=1\"" }, "", DisplayName = "quotes are part of the regex")]
    [DataRow(new[] { "" }, "a=1,b=x\na=2,b=Y\n", DisplayName = "empty regex")]
    public void Run_Flags_PassesAsMiller(string[] arguments, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(GrepVerb.Entry).Run("a=1,b=x\na=2,b=Y\n", arguments));

    [TestMethod]
    [DataRow(new[] { "(" }, "mlr grep: invalid regex \"(\": error parsing regexp: missing closing ): `(`\n")]
    [DataRow(new[] { "-i", "(" }, "mlr grep: invalid regex \"(?i)(\": error parsing regexp: missing closing ): `(?i)(`\n")]
    [DataRow(new[] { "(?=a)" }, "mlr grep: invalid regex \"(?=a)\": error parsing regexp: invalid or unsupported Perl syntax: `(?=`\n")]
    [DataRow(new[] { @"\1" }, "mlr grep: invalid regex \"\\1\": error parsing regexp: invalid escape sequence: `\\1`\n")]
    public void Parse_RegexGoRefuses_IsRefusedInGosWords(string[] arguments, string expected)
    {
        VerbParseResult result = new VerbTestRun(GrepVerb.Entry).Parse(arguments);

        Assert.AreEqual((1, expected), (result.ExitCode, result.StandardError));
    }

    /// <summary>.NET refuses the first two, reads the last as a reference to the tenth group, and matches otherwise with the rest.</summary>
    [TestMethod]
    [DataRow(@"\p{Greek}", "x=α\nx=a\n", "x=α\n")]
    [DataRow(@"\Q=*\E", "x=*\nx=a\n", "x=*\n")]
    [DataRow("=[[:alpha:]]", "x=1\nx=a\nx=:\n", "x=a\n")]
    [DataRow(@"=\d", "x=\u0663\nx=3\n", "x=3\n")]
    [DataRow(@"=\w", "x=é\nx=e\n", "x=e\n")]
    [DataRow(@"(?<a>)(?<b>)(?<c>)(?<d>)(?<e>)(?<f>)(?<g>)(?<h>)(?<i>)(?<j>)\10", "x=1\n", "")]
    public void Run_RegexDotNetReadsOtherwise_PassesAsGoReadsIt(string pattern, string input, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(GrepVerb.Entry).Run(input, pattern));

    /// <summary>With backtracking this takes longer than the test run ever could: 2 to the 5000th steps.</summary>
    [TestMethod]
    public void Run_NestedRepetitionThatAlmostMatches_Ends() =>
        Assert.AreEqual(string.Empty, new VerbTestRun(GrepVerb.Entry).Run("x=" + new string('a', 5000) + "!\n", "(a+)+$"));

    [TestMethod]
    [DataRow(new[] { "^m=\\{\n  \"x\": 1\n\\},n=2$" }, 1, DisplayName = "a map is JSON over several lines")]
    [DataRow(new[] { "-a", "^\\{\n  \"x\": 1\n\\},2$" }, 1, DisplayName = "values only")]
    [DataRow(new[] { "m.x=1" }, 0, DisplayName = "not flattened")]
    public void TransformRecord_MapField_MatchesItsJson(string[] arguments, int expectedCount)
    {
        VerbTestRun run = new(GrepVerb.Entry);
        MillerMap inner = new();
        inner.Put("x", MillerValue.FromInt(1));
        MillerMap record = new();
        record.Put("m", MillerValue.FromMap(inner));
        record.Put("n", MillerValue.FromInt(2));
        RecordListSink sink = new();

        run.Parse(arguments).Construct(run.Surroundings())
            .TransformRecord(record, new RecordContext { RecordNumber = 1, FileRecordNumber = 1, FileName = "(stdin)", FileNumber = 1 }, sink);

        Assert.HasCount(expectedCount, sink.Records);
    }
}
