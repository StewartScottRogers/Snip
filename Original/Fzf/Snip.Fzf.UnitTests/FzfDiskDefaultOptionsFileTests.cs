using Snip.Fzf.Options;

namespace Snip.Fzf;

[TestClass]
public sealed class FzfDiskDefaultOptionsFileTests
{
    [TestMethod]
    public void Read_FileOrFailure_GivesTextOrError()
    {
        string folder = Directory.CreateTempSubdirectory("snip-fzf-").FullName;
        try
        {
            string path = Path.Combine(folder, "opts");
            File.WriteAllText(path, "--tac");

            Assert.AreEqual(new FzfDefaultOptionsFile("--tac", null), FzfDiskDefaultOptionsFile.Read(path));
            Assert.IsNotNull(FzfDiskDefaultOptionsFile.Read(Path.Combine(folder, "missing")).Error);
            Assert.IsNotNull(FzfDiskDefaultOptionsFile.Read(Path.Combine(folder, "missing", "opts")).Error);
            Assert.IsNotNull(FzfDiskDefaultOptionsFile.Read(folder).Error);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}
