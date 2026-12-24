using System.Globalization;
using System.Text;
using Snip.Command.Abstractions;

namespace Snip.Miller;

/// <summary>
/// How far inputs are read once <c>head</c> ignores every further record: to their end or 10,000 records on, whichever comes first (ADR-0345).
/// What is said of mlr 6.24.0 was measured; past some 2,000 records the place where it stops one input differs from run to run.
/// </summary>
[TestClass]
public sealed class MillerEarlyStopTests
{
    private const string Count = "@c+=1;end{print @c}";

    /// <summary>The number of records of an input that is stopped as early as one can be: 500 in the batch in which head is done, and 10,000.</summary>
    private const int StoppedAt = 10_500;

    [TestMethod]
    [Timeout(60_000)]
    [DataRow("dkvp", "", "a=1\n")]
    [DataRow("nidx", "", "1\n")]
    [DataRow("csv", "a\n", "1\n")]
    [DataRow("csvlite", "a\n", "1\n")]
    [DataRow("tsv", "a\n", "1\n")]
    [DataRow("pprint", "a\n", "1\n")]
    [DataRow("markdown", "| a |\n| --- |\n", "| 1 |\n")]
    [DataRow("xtab", "", "a 1\n\n")]
    [DataRow("json", "", "{\"a\":1}\n")]
    [DataRow("yaml", "", "a: 1\n---\n")]
    public void Run_StandardInputNeverEndsIntoHead_Ends(string format, string start, string repeated)
    {
        using StreamReader input = Endless(start, repeated);

        (int, string, string) result = RunOn(input, "-i", format, "--onidx", "head", "-n", "1");

        Assert.AreEqual((0, "1\n", string.Empty), result);
    }

    [TestMethod]
    [Timeout(60_000)]
    [DataRow(new[] { "put", "-q", "emit $*;@c+=1;end{emit @c}", "then", "head", "-n", "1" }, "a=1\n", DisplayName = "put before head")]
    [DataRow(new[] { "head", "-n", "2", "then", "tac" }, "a=1\na=1\n", DisplayName = "tac after head")]
    [DataRow(new[] { "head", "-n", "0" }, "", DisplayName = "head -n 0")]
    [DataRow(new[] { "head", "-n", "1", "then", "nothing" }, "", DisplayName = "nothing after head")]
    [DataRow(new[] { "head", "-n", "4", "then", "tee", "x", "then", "head", "-n", "1" }, "a=1\n", DisplayName = "tee after the first head")]
    [DataRow(new[] { "--records-per-batch", "1", "head", "-n", "1" }, "a=1\n", DisplayName = "batches of one")]
    [DataRow(new[] { "head", "-n", "1", "then", "put", "-q", "end{print NR.\":\".FNR}" }, "10500:10500\n", DisplayName = "NR after head")]
    public void Run_StandardInputNeverEndsIntoAChainWithHead_Ends(string[] arguments, string expected)
    {
        using StreamReader input = Endless(string.Empty, "a=1\n");

        Assert.AreEqual((0, expected, string.Empty), RunOn(input, arguments));
    }

    /// <summary>mlr reads inputs of up to 5,000 such records whole in nearly every run, and of 10,000 in most.</summary>
    [TestMethod]
    [Timeout(60_000)]
    [DataRow(501, 501)]
    [DataRow(5_000, 5_000)]
    [DataRow(10_000, 10_000)]
    [DataRow(StoppedAt - 1, StoppedAt - 1)]
    [DataRow(100_000, StoppedAt)]
    public void Run_PutCountsBeforeHead_CountsAllThatIsRead(int records, int expected)
    {
        (int, string, string) result = FakeMillerSystem.RunWith(new FakeMillerSystem(), Records(records), "put", Count, "then", "head", "-n", "1");

        Assert.AreEqual((0, $"a=1\n{expected}\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_HeadIsDoneLate_ReadsOnFromThere()
    {
        (_, string output, _) = FakeMillerSystem.RunWith(new FakeMillerSystem(), Records(20_000), "put", "-q", "emit $*;" + Count, "then", "head", "-n", "3000", "then", "put", "-q", "false");

        Assert.AreEqual("13500\n", output);
    }

    [TestMethod]
    public void Run_PutWritesAFileBeforeHead_WritesAllThatIsRead()
    {
        FakeMillerSystem system = new();

        FakeMillerSystem.RunWith(system, Records(5_000), "put", "-q", "tee > \"x\", $*; emit $*", "then", "head", "-n", "1");

        Assert.AreEqual(Records(5_000), system.Files.Files["x"]);
    }

    /// <summary>mlr reads these to the end always, for <c>split</c> see ADR-0255.</summary>
    [TestMethod]
    [DataRow(new[] { "tee", "x", "then", "head", "-n", "1" }, DisplayName = "tee")]
    [DataRow(new[] { "tee", "-p", "x", "then", "head", "-n", "1" }, DisplayName = "tee -p")]
    [DataRow(new[] { "split", "-n", "20000", "-e", "then", "head", "-n", "1" }, DisplayName = "split")]
    [DataRow(new[] { "head", "-n", "1", "-g", "b" }, DisplayName = "grouped head")]
    [DataRow(new[] { "head", "-n", "-1", "then", "nothing" }, DisplayName = "all but the last")]
    [DataRow(new[] { "nothing" }, DisplayName = "nothing")]
    public void Run_NoVerbEndsTheReading_ReadsToTheEnd(string[] verbs)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(new FakeMillerSystem(), Records(20_000), ["put", "-q", "emit $*;" + Count, "then", .. verbs]);

        Assert.AreEqual((0, string.Empty), (exitCode, error));
        StringAssert.EndsWith(output, "20000\n");
    }

    [TestMethod]
    public void Run_TeeBeforeHead_GivesItsFileEveryRecord()
    {
        FakeMillerSystem system = new();

        FakeMillerSystem.RunWith(system, Records(20_000), "tee", "x", "then", "head", "-n", "1");

        Assert.AreEqual(Records(20_000), system.Files.Files["x"]);
    }

    /// <summary>A <c>head</c> that is done stops one input in mlr, and the next one is read whole.</summary>
    [TestMethod]
    [DataRow(new[] { "head", "-n", "1" }, "50500:20000:3\n", DisplayName = "one head stops one file")]
    [DataRow(new[] { "head", "-n", "4", "then", "head", "-n", "1" }, "31000:20000:3\n", DisplayName = "two heads stop two files")]
    [DataRow(new[] { "head", "-n", "1", "then", "head", "-n", "1" }, "50500:20000:3\n", DisplayName = "the second head gets no more than it wants")]
    public void Run_SeveralFiles_StopsOneForEachHead(string[] heads, string expected)
    {
        FakeMillerSystem system = new();
        system.Files.Files["x"] = Records(20_000);

        (_, string output, _) = FakeMillerSystem.RunWith(system, string.Empty, [.. heads, "then", "put", "-q", "end{print NR.\":\".FNR.\":\".FILENUM}", "x", "x", "x"]);

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public void Run_SmallFilesBeforeALargeOne_StopsTheLargeOne()
    {
        FakeMillerSystem system = new();
        system.Files.Files["small"] = Records(3);
        system.Files.Files["large"] = Records(20_000);

        (_, string output, _) = FakeMillerSystem.RunWith(system, string.Empty, "head", "-n", "1", "then", "put", "-q", "end{print NR.\":\".FNR}", "small", "large", "small");

        Assert.AreEqual("10506:3\n", output);
    }

    /// <summary>mlr looks whether to stop only after 500 records of a file, so files with fewer are all read.</summary>
    [TestMethod]
    public void Run_ManyFilesSmallerThanABatch_AreAllRead()
    {
        FakeMillerSystem system = new();
        system.Files.Files["x"] = Records(499);

        (_, string output, _) = FakeMillerSystem.RunWith(system, string.Empty, ["head", "-n", "1", "then", "put", "-q", "end{print NR}", .. Enumerable.Repeat("x", 40)]);

        Assert.AreEqual("19960\n", output);
    }

    /// <summary>After one stop mlr opens no further file of these formats, so not even a missing one is an error.</summary>
    [TestMethod]
    [DataRow(new[] { "--icsv" }, DisplayName = "csv")]
    [DataRow(new[] { "--icsvlite" }, DisplayName = "csvlite")]
    [DataRow(new[] { "--itsv" }, DisplayName = "tsv")]
    [DataRow(new[] { "--ipprint" }, DisplayName = "pprint")]
    public void Run_SeveralFilesWithAHeaderLine_AreAllLeftOnceOneIsStopped(string[] format)
    {
        FakeMillerSystem system = new();
        system.Files.Files["x"] = "a\n" + Lines("1\n", 20_000);

        (int, string, string) result = FakeMillerSystem.RunWith(system, string.Empty, [.. format, "head", "-n", "1", "then", "put", "-q", "end{print NR.\":\".FILENUM}", "x", "missing"]);

        Assert.AreEqual((0, "10500:1\n", string.Empty), result);
        CollectionAssert.AreEqual(new[] { "x" }, system.Files.OpenedInputs);
    }

    [TestMethod]
    public void Run_SeveralBarredPprintFiles_StopsOne()
    {
        FakeMillerSystem system = new();
        system.Files.Files["x"] = "+---+\n| a |\n+---+\n" + Lines("| 1 |\n", 20_000) + "+---+\n";

        (_, string output, _) = FakeMillerSystem.RunWith(system, string.Empty, "--ipprint", "--barred-input", "head", "-n", "1", "then", "put", "-q", "end{print NR.\":\".FILENUM}", "x", "x");

        Assert.AreEqual("30500:2\n", output);
    }

    /// <summary>mlr reads a list whole before its first record, so it counts every record of one, and stops in the next file.</summary>
    [TestMethod]
    [DataRow("json", "[{\"a\":1}", ",{\"a\":1}", "]", "{\"a\":1}\n", DisplayName = "json")]
    [DataRow("yaml", "- a: 1\n", "- a: 1\n", "", "a: 1\n---\n", DisplayName = "yaml")]
    public void Run_ListOfRecords_IsReadWhole(string format, string first, string others, string end, string outsideAList)
    {
        FakeMillerSystem system = new();
        system.Files.Files["list"] = first + Lines(others, 19_999) + end;
        system.Files.Files["records"] = Lines(outsideAList, 20_000);
        string[] arguments = ["-i", format, "--ojsonl", "head", "-n", "1", "then", "put", "-q", "end{print NR}"];

        (_, string list, _) = FakeMillerSystem.RunWith(system, string.Empty, [.. arguments, "list"]);
        (_, string both, _) = FakeMillerSystem.RunWith(system, string.Empty, [.. arguments, "list", "records"]);

        Assert.AreEqual(("20000\n", "20500\n"), (list, both));
    }

    /// <summary>mlr reports an error in the part it reads.</summary>
    [TestMethod]
    [DataRow(1_000, 1, "mlr: CSV header/data length mismatch 1 != 2 at filename x row 1002\n")]
    [DataRow(20_000, 0, "")]
    public void Run_ErrorInTheInput_IsReportedWhenItIsRead(int recordsBeforeIt, int expectedExitCode, string expectedError)
    {
        FakeMillerSystem system = new();
        system.Files.Files["x"] = "a\n" + Lines("1\n", recordsBeforeIt) + "1,2\n";

        (int, string, string) result = FakeMillerSystem.RunWith(system, string.Empty, "--icsv", "--ojsonl", "head", "-n", "1", "x");

        Assert.AreEqual((expectedExitCode, "{\"a\": 1}\n", expectedError), result);
    }

    /// <summary>A file that is rewritten is read whole, whatever its size.</summary>
    [TestMethod]
    [DataRow(new[] { "put", "-q", "@c+=1;emit $*;end{emit > stdout, @c}", "then", "head", "-n", "1" }, "a=1\n", DisplayName = "head keeps one record")]
    [DataRow(new[] { "head", "-n", "1", "then", "put", "-q", "end{print NR}" }, "20000\n", DisplayName = "the end block sees every record")]
    public void Run_InPlace_ReadsTheFileToItsEnd(string[] verbs, string expected)
    {
        FakeMillerSystem system = new();
        system.Files.Files["x"] = Records(20_000);
        system.Files.Files["y"] = Records(20_000);

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, ["-I", .. verbs, "x", "y"]);

        Assert.AreEqual((0, string.Empty), (exitCode, error));
        Assert.AreEqual((expected, expected), (system.Files.Files["x"], system.Files.Files["y"]));
        Assert.AreEqual(verbs[0] == "put" ? "c=20000\nc=20000\n" : string.Empty, output);
    }

    /// <summary>With <c>head</c> last, what replaces the file holds each record <c>head</c> passes on and nothing is cut off.</summary>
    [TestMethod]
    public void Run_InPlaceHeadKeepsMoreThanIsReadOn_KeepsThem()
    {
        FakeMillerSystem system = new();
        system.Files.Files["x"] = Records(20_000);

        FakeMillerSystem.RunWith(system, string.Empty, "-I", "head", "-n", "19000", "then", "put", "-q", "tee > \"copy\", $*; emit $*", "x");

        Assert.AreEqual((Records(19_000), Records(19_000)), (system.Files.Files["x"], system.Files.Files["copy"]));
    }

    private static string Records(int count) => Lines("a=1\n", count);

    private static string Lines(string line, int count) => new StringBuilder().Insert(0, line, count).ToString();

    private static StreamReader Endless(string start, string repeated) => new(new EndlessBytes(start, Lines(repeated, 500)));

    private static (int ExitCode, string Output, string Error) RunOn(TextReader input, params string[] arguments)
    {
        FakeMillerSystem system = new();
        using StringWriter output = new(CultureInfo.InvariantCulture);
        using StringWriter error = new(CultureInfo.InvariantCulture);
        int exitCode = new MillerCommand(system.System, system.PortedVerbs).Run(new SnipInvocation(arguments, input, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }

    /// <summary>
    /// Bytes that repeat without end, as <c>yes</c> writes them. They fail the test, rather than run for ever, when far more is read than any case needs.
    /// </summary>
    private sealed class EndlessBytes(string start, string repeated) : MemoryStream
    {
        private const int MostRepeats = 1_000;
        private byte[] given = Encoding.UTF8.GetBytes(start + repeated);
        private int position;
        private int repeats;

        public override int Read(byte[] buffer, int offset, int count) => this.Read(buffer.AsSpan(offset, count));

        public override int Read(Span<byte> buffer)
        {
            if (this.position == this.given.Length)
            {
                Assert.IsLessThan(MostRepeats, this.repeats++, "The input is read without end.");
                this.given = Encoding.UTF8.GetBytes(repeated);
                this.position = 0;
            }

            int count = Math.Min(buffer.Length, this.given.Length - this.position);
            this.given.AsSpan(this.position, count).CopyTo(buffer);
            this.position += count;
            return count;
        }
    }
}
