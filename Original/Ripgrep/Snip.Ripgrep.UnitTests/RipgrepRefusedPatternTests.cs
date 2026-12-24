using System.Text;

namespace Snip.Ripgrep;

/// <summary>Pins the patterns that rg 16.0.0 refuses before it searches, and what it matches in lines that are not UTF-8.</summary>
[TestClass]
public sealed class RipgrepRefusedPatternTests : IDisposable
{
    private const string NulRefusal =
        "rg: pattern contains \"\\0\" but it is impossible to match\n\n"
        + "Consider enabling text mode with the --text flag (or -a for short). Otherwise,\n"
        + "binary detection is enabled and matching a NUL byte is impossible.\n";

    private const string SizeRefusal = "rg: compiled regex exceeds size limit of 104857600\n";

    private readonly RipgrepFixture fixture = new();

    public RipgrepRefusedPatternTests()
    {
        fixture.Write("latin1.txt", "caf\u00E9 x\nabc\n\u00FF\u00FE\n");
        fixture.Write("nul.pat", "a\0b\n");
        fixture.Write("nuls.pat", "a\0b\nx+\n");
        fixture.Write("nul.txt", "one\0two\n");
    }

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [DataRow("a\\x00 src", NulRefusal)]
    [DataRow("--binary a\\x00 src", NulRefusal)]
    [DataRow("-uuu a\\x00 src", NulRefusal)]
    [DataRow("-a --binary a\\x00 src", NulRefusal)]
    [DataRow("-a -uuu a\\x00 src", NulRefusal)]
    [DataRow("-a --no-text a\\x00 src", NulRefusal)]
    [DataRow("-E utf-16 a\\x00 src", NulRefusal)]
    [DataRow("-U a\\x00 src", NulRefusal)]
    [DataRow("-f nuls.pat src", NulRefusal)]
    [DataRow("-i -f nul.pat src", NulRefusal)]
    [DataRow("\\w{500}{5} src", SizeRefusal)]
    [DataRow("-a \\w{500}{5} src", SizeRefusal)]
    [DataRow("--dfa-size-limit 1G \\w{500}{5} src", SizeRefusal)]
    [DataRow("--regex-size-limit 10M \\w{500} src", "rg: compiled regex exceeds size limit of 10485760\n")]
    [DataRow("--regex-size-limit 0 \\w src", "rg: compiled regex exceeds size limit of 0\n")]
    [DataRow("--regex-size-limit 0 \\w\\x00 src", NulRefusal)]
    public void Run_PatternThatRgRefuses_GivesItsErrorAndExitCode2(string arguments, string error) =>
        Assert.AreEqual(new RunResult(2, string.Empty, error), fixture.Run(arguments));

    [TestMethod]
    [DataRow("-a e\\x00t nul.txt", "one\0two\n")]
    [DataRow("--null-data -a -U e\\x00t nul.txt", "one\0two\n\0")]
    [DataRow("--binary -a -c e\\x00t nul.txt", "1\n")]
    [DataRow("--regex-size-limit 1G hello\\w* src/sub/deep.txt", "hello\n")]
    [DataRow("--regex-size-limit 0 hello src/sub/deep.txt", "hello\n")]
    [DataRow("--regex-size-limit 0 -F hello src/sub/deep.txt", "hello\n")]
    [DataRow("--regex-size-limit 0 -P hel+o src/sub/deep.txt", "hello\n")]
    [DataRow("--regex-size-limit 18446744073709551615 hel+o src/sub/deep.txt", "hello\n")]
    public void Run_PatternThatRgTakes_Searches(string arguments, string output) =>
        Assert.AreEqual(new RunResult(0, output, string.Empty), fixture.Run(arguments));

    [TestMethod]
    [DataRow("-f nul.pat src")]
    [DataRow("-F -f nul.pat src")]
    [DataRow("-P a\\x00 src")]
    [DataRow("-m0 a\\x00 src")]
    [DataRow("-m0 \\w{500}{5} src")]
    public void Run_NulThatRgDoesNotLookFor_FindsNothing(string arguments) =>
        Assert.AreEqual(new RunResult(1, string.Empty, string.Empty), fixture.Run(arguments));

    [TestMethod]
    [DataRow("-o . latin1.txt", "c\na\nf\n \nx\na\nb\nc\n")]
    [DataRow("-o -b . latin1.txt", "0:c\n1:a\n2:f\n4: \n5:x\n7:a\n8:b\n9:c\n")]
    [DataRow("-U -o . latin1.txt", "c\na\nf\n \nx\na\nb\nc\n")]
    [DataRow("-P -o . latin1.txt", "c\na\nf\n \nx\na\nb\nc\n")]
    [DataRow("-c \\S latin1.txt", "2\n")]
    [DataRow("^.*$ latin1.txt", "abc\n")]
    [DataRow("--count-matches [^a] latin1.txt", "6\n")]
    [DataRow("--count-matches --no-unicode [^a] latin1.txt", "9\n")]
    [DataRow("-c -v . latin1.txt", "1\n")]
    public void Run_LineThatIsNotUtf8_MatchesOnlyItsCharacters(string arguments, string output) =>
        Assert.AreEqual(new RunResult(0, output, string.Empty), fixture.Run(arguments));

    [TestMethod]
    public void Run_ManyPatternsPastTheLimit_AreRefused()
    {
        StringBuilder patterns = new();
        for (int number = 0; number < 5000; number++)
        {
            patterns.Append("ab").Append(number).Append("\\w+c\n");
        }

        fixture.Write("many.pat", patterns.ToString());

        Assert.AreEqual(new RunResult(2, string.Empty, SizeRefusal), fixture.Run("-f many.pat src"));
    }
}
