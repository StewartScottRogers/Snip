using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Arguments.UnitTests.Input;

/// <summary>A csvkit tool's surroundings.</summary>
[TestClass]
public sealed class CsvkitToolEnvironmentTests
{
    [TestMethod]
    public void ParserConsole_Environment_CarriesWhatArgparseReads()
    {
        CsvkitToolEnvironment environment = new(_ => "80", true, true, 120, _ => Stream.Null);

        ArgumentParserConsole console = environment.ParserConsole;

        Assert.IsTrue(console.StandardOutputIsTerminal);
        Assert.AreEqual(120, console.TerminalColumns);
        Assert.AreEqual("80", console.ReadEnvironmentVariable("COLUMNS"));
    }

    [TestMethod]
    public void FromProcess_RunningProcess_ReadsItsEnvironmentAndFiles()
    {
        CsvkitToolEnvironment environment = CsvkitToolEnvironment.FromProcess();
        string path = Path.GetTempFileName();
        try
        {
            using (Stream stream = environment.OpenFile(path))
            {
                Assert.AreEqual(0, stream.Length);
            }

            Assert.AreEqual(0, environment.TerminalColumns);
            Assert.AreEqual(Environment.GetEnvironmentVariable("PATH"), environment.ReadEnvironmentVariable("PATH"));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void FromProcess_FileOpenForWriting_IsRead()
    {
        string path = Path.GetTempFileName();
        try
        {
            using FileStream writer = new(path, FileMode.Open, FileAccess.Write, FileShare.Read);
            writer.Write("a\n1\n"u8);
            writer.Flush();

            using StreamReader reader = new(CsvkitToolEnvironment.FromProcess().OpenFile(path));

            Assert.AreEqual("a\n1\n", reader.ReadToEnd());
        }
        finally
        {
            File.Delete(path);
        }
    }
}
