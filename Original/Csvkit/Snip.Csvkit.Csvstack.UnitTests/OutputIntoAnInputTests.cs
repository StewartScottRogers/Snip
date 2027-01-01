using System.Text;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvstack.UnitTests;

/// <summary>
/// csvstack with its output redirected into a file it also reads. Measured with csvkit 2.2.0: what it wrote is read back
/// only once it has left CPython's 131,072-byte buffer (BL-993).
/// </summary>
[TestClass]
public sealed class OutputIntoAnInputTests
{
    [TestMethod]
    [DataRow(new string[0], "a,b\n1,2\n")]
    [DataRow(new[] { "--add-bom" }, "\uFEFFa,b\n1,2\n")]
    [DataRow(new[] { "--filenames" }, "group,a,b\na.csv,1,2\n")]
    public void SmallOutput_IsNotReadBackFromTheOutputFile(string[] options, string expected)
    {
        (int exitCode, string output) = Stack("a,b\n1,2\n", [.. options, "a.csv", "out.csv"]);

        Assert.AreEqual((0, expected), (exitCode, output));
    }

    [TestMethod]
    public void OutputPastTheBuffer_IsReadBackOnce()
    {
        string row = "1," + new string('x', 97) + "\n";
        string rows = string.Concat(Enumerable.Repeat(row, (PythonBufferedOutput.HeldCharacters / row.Length) + 1));

        (int exitCode, string output) = Stack("a,b\n" + rows, ["a.csv", "out.csv"]);

        Assert.AreEqual((0, "a,b\n" + rows + rows), (exitCode, output));
    }

    private static (int ExitCode, string Output) Stack(string input, string[] arguments)
    {
        using StringWriter output = new();
        CsvkitToolEnvironment environment = new(_ => null, false, false, 0, path =>
            new MemoryStream(Encoding.UTF8.GetBytes(path == "out.csv" ? output.ToString() : input)));
        int exitCode = CsvstackTool.Run(arguments, TextReader.Null, output, TextWriter.Null, environment);
        return (exitCode, output.ToString());
    }
}
