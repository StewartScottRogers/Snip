using Snip.Command.Abstractions;

namespace Snip.Eza;

[TestClass]
public sealed class EzaCancellationTests
{
    [TestMethod]
    [DataRow(false, DisplayName = "a FILE")]
    [DataRow(true, DisplayName = "the entries of a directory")]
    public void Run_Cancelled_ListsNothingAndThrows(bool listsTheDirectory)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-eza-cancel-");
        try
        {
            string file = Path.Join(directory.FullName, "file");
            File.WriteAllText(file, string.Empty);
            using StringWriter output = new();
            using StringWriter error = new();
            SnipInvocation invocation = new(
                [listsTheDirectory ? directory.FullName : file], new NoStandardInputReader(), output, error, new CancellationToken(canceled: true));

            Assert.ThrowsExactly<OperationCanceledException>(() => new EzaCommand().Run(invocation));

            Assert.AreEqual(string.Empty, output.ToString());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
