using System.Text;
using Snip.Command.Abstractions;

namespace Snip.Miller;

/// <summary>What a run keeps of input with errors in it: whole batches are lost, never the run (ADR-0455). Measured with mlr 6.24.0.</summary>
[TestClass]
public sealed class MillerInputErrorTests
{
    private const string EndNumbers = "$n=NR.\":\".FNR;end{print NR.\":\".FNR}";

    private const string WrongRows = "a,b\n1,2\n3\n4,5\n6,7\n8\n9,10\n";

    [TestMethod]
    [DataRow("500", "a=1,b=2,n=1:1\n1:1\n", 3)]
    [DataRow("3", "a=1,b=2,n=1:1\na=4,b=5,n=2:2\na=6,b=7,n=3:3\na=9,b=10,n=4:4\n4:4\n", 6)]
    [DataRow("2", "a=1,b=2,n=1:1\na=6,b=7,n=2:2\na=9,b=10,n=3:3\n3:3\n", 5)]
    public void Run_WrongRows_LoseTheirBatchesAndTheLastIsReported(string batchSize, string expected, int lastRow)
    {
        (int, string, string) result = FakeMillerSystem.RunWith(new FakeMillerSystem(), WrongRows, "--icsv", "--odkvp", "--records-per-batch", batchSize, "put", EndNumbers);

        Assert.AreEqual((1, expected, $"mlr: CSV header/data length mismatch 2 != 1 at filename (stdin) row {lastRow}\n"), result);
    }

    /// <summary>Records that are lost are counted, and the next file is read.</summary>
    [TestMethod]
    [DataRow("json", "{\"a\":1}\n{\"a\":2}\n{\"a\":", "500", "a=9,n=3:1\n3:1\n", "mlr: JSON parser: unexpected premature EOF\n")]
    [DataRow("json", "{\"a\":1}\n{\"a\":2}\n{\"a\":", "1", "a=1,n=1:1\na=2,n=2:2\na=9,n=3:1\n3:1\n", "mlr: JSON parser: unexpected premature EOF\n")]
    [DataRow("json", "[{\"a\":1},{\"a\":2},{\"a\":3},4]", "2", "a=1,n=1:1\na=2,n=2:2\na=9,n=4:1\n4:1\n", "mlr: valid but unmillerable JSON. Expected map (JSON object); got int\n")]
    [DataRow("yaml", "a: 1\n---\na: 2\n---\n3\n", "500", "a=9,n=3:1\n3:1\n", "mlr: valid but unmillerable YAML: expected map (object); got int\n")]
    public void Run_JsonOrYamlEndsInAnError_LosesTheBatchInHand(string format, string text, string batchSize, string expected, string expectedError)
    {
        FakeMillerSystem system = new();
        system.Files.Files["bad"] = text;
        system.Files.Files["good"] = "{\"a\":9}\n";

        (int, string, string) result = FakeMillerSystem.RunWith(system, string.Empty, "-i", format, "--odkvp", "--records-per-batch", batchSize, "put", EndNumbers, "bad", "good");

        Assert.AreEqual((1, expected, expectedError), result);
    }

    /// <summary>mlr reads the left file a record at a time and stops at the first error.</summary>
    [TestMethod]
    [DataRow("500")]
    [DataRow("1")]
    public void Run_JoinsLeftFileHasSeveralWrongRows_ReportsTheFirst(string batchSize)
    {
        FakeMillerSystem system = new();
        system.Files.Files["left"] = "a,b\n1,2\n3\n4,5,6\n";

        (int, string, string) result = FakeMillerSystem.RunWith(system, "a,c\n1,x\n4,y\n", "--icsv", "--ojsonl", "--records-per-batch", batchSize, "join", "--ul", "--ur", "-j", "a", "-f", "left");

        Assert.AreEqual((1, string.Empty, "mlr: CSV header/data length mismatch 2 != 1 at filename left row 3\n"), result);
    }

    /// <summary>A batch ends at its error, so what came before is written although fewer records than a batch have been read since.</summary>
    [TestMethod]
    public void Run_WrongRowInInputThatGoesOn_WritesWhatCameBefore()
    {
        using StringWriter output = new();
        string? writtenBefore = null;
        using WatchedInput input = new("a,b\n1,2\n3\n", "4,5\n", () => writtenBefore = output.ToString());

        new MillerCommand(new FakeMillerSystem().System, new FakeMillerSystem().PortedVerbs)
            .Run(new SnipInvocation(["--icsv", "--ojsonl", "cat"], input, output, TextWriter.Null, CancellationToken.None));

        Assert.AreEqual("{\"a\": 1, \"b\": 2}\n", writtenBefore);
    }

    /// <summary>Only the last error is kept, and the time grows in line with the rows.</summary>
    [TestMethod]
    [Timeout(60_000)]
    public void Run_EveryRowIsWrong_ReportsOnlyTheLast()
    {
        const int Rows = 50_000;
        string input = "a,b\n" + string.Concat(Enumerable.Repeat("1\n", Rows));

        (int, string, string) result = FakeMillerSystem.RunWith(new FakeMillerSystem(), input, "--icsv", "--ojsonl", "--records-per-batch", "1", "cat");

        Assert.AreEqual((1, string.Empty, $"mlr: CSV header/data length mismatch 2 != 1 at filename (stdin) row {Rows + 1}\n"), result);
    }

    /// <summary>As in mlr, <c>head</c> is done only when it has been given a record more than it wants, so the input has two.</summary>
    [TestMethod]
    [Timeout(60_000)]
    [DataRow("500")]
    [DataRow("1")]
    public void Run_WrongRowsWithoutEndIntoHead_Ends(string batchSize)
    {
        using WatchedInput input = new("a,b\n1,2\n3,4\n", null, () => { });

        Assert.AreEqual((1, "{\"a\": 1, \"b\": 2}\n"), HeadOf(input, batchSize));
    }

    [TestMethod]
    public void Run_LargestBatchIntoHead_EndsWithTheInput()
    {
        using StringReader input = new("a,b\n1,2\n3,4\n" + string.Concat(Enumerable.Repeat("3\n", 20_000)));

        Assert.AreEqual((1, "{\"a\": 1, \"b\": 2}\n"), HeadOf(input, "9223372036854775807"));
    }

    /// <summary>A failure held back for <c>tee</c>'s file ends the reading at the end of the batch, which an error ends too.</summary>
    [TestMethod]
    public void Run_VerbAfterTeeHasFailedBeforeTheWrongRow_StopsThere()
    {
        FakeMillerSystem system = new();

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(
            system, "a,b\n1,2\n3,4\n5\n6,7\n", "--icsv", "--ocsv", "--records-per-batch", "4", "tee", "copy", "then", "put", "$z=asserting_null($a)");

        Assert.AreEqual((1, string.Empty), (exitCode, output));
        StringAssert.StartsWith(error, "mlr: is_null type-assertion failed at NR=1");
        Assert.AreEqual("a,b\n1,2\n3,4\n", system.Files.Files["copy"]);
    }

    /// <summary>The writer's error ends the run at the end of the batch, before the verbs see the end of the stream.</summary>
    [TestMethod]
    public void Run_WriterHasStoppedBeforeTheWrongRow_EndsTheRunThere()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(
            new FakeMillerSystem(), "a,b\n1,2\n3,4\n5\n6,7\n", "--icsv", "--ocsv", "put", "NR==2{unset $a} end{print \"end\"}");

        Assert.AreEqual((1, "a,b\n1,2\n"), (exitCode, output));
        StringAssert.StartsWith(error, "mlr: CSV schema change");
    }

    private static (int ExitCode, string Output) HeadOf(TextReader input, string batchSize)
    {
        using StringWriter output = new();
        int exitCode = new MillerCommand(new FakeMillerSystem().System, new FakeMillerSystem().PortedVerbs)
            .Run(new SnipInvocation(["--icsv", "--ojsonl", "--records-per-batch", batchSize, "head", "-n", "1"], input, output, TextWriter.Null, CancellationToken.None));
        return (exitCode, output.ToString());
    }

    /// <summary>Gives a first text, tells when that has all been read, then gives a last text, or without one rows of a single field for ever.</summary>
    private sealed class WatchedInput(string first, string? last, Action firstWasRead) : TextReader
    {
        private readonly StringBuilder text = new(first);
        private int position;
        private bool isLast;

        public override int Peek() => this.HasCharacter() ? this.text[this.position] : -1;

        public override int Read() => this.HasCharacter() ? this.text[this.position++] : -1;

        public override int Read(char[] buffer, int index, int count) => this.Read(buffer.AsSpan(index, count));

        public override int Read(Span<char> buffer)
        {
            int count = 0;
            while (count < buffer.Length && (count == 0 || this.position < this.text.Length) && this.HasCharacter())
            {
                buffer[count++] = this.text[this.position++];
            }

            return count;
        }

        private bool HasCharacter()
        {
            if (this.position < this.text.Length)
            {
                return true;
            }

            if (this.isLast && last is not null)
            {
                return false;
            }

            if (!this.isLast)
            {
                firstWasRead();
            }

            this.isLast = true;
            this.position = 0;
            this.text.Clear().Append(last ?? "3\n");
            return true;
        }
    }
}
