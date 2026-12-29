using Snip.Command.Abstractions;

namespace Snip.Csvkit;

/// <summary>The surroundings of a real <c>snip csv</c> run.</summary>
[TestClass]
public sealed class CsvkitProcessEnvironmentTests
{
    [TestMethod]
    public void OpenFile_FileOpenForWriting_IsRead()
    {
        string path = Path.GetTempFileName();
        try
        {
            using FileStream writer = new(path, FileMode.Open, FileAccess.Write, FileShare.Read);
            writer.Write("a,b\n1,2\n"u8);
            writer.Flush();
            using StringWriter output = new();
            using StringWriter error = new();
            // -e keeps a PYTHONIOENCODING of the test run's own shell out of it (ADR-0527).
            SnipInvocation invocation = new(["csvcut", "-e", "utf-8", "-c", "b", path], TextReader.Null, output, error, CancellationToken.None);

            using (StreamReader reader = new(CsvkitProcessEnvironment.For(invocation).OpenFile(path)))
            {
                Assert.AreEqual("a,b\n1,2\n", reader.ReadToEnd());
            }

            int exitCode = new CsvkitCommand().Run(invocation);

            Assert.AreEqual((0, "b\n2\n", string.Empty), (exitCode, output.ToString(), error.ToString()));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
