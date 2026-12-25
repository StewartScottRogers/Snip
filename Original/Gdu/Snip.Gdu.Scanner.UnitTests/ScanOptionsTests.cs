using Snip.UnixPaths;

namespace Snip.Gdu.Scanner;

[TestClass]
public sealed class ScanOptionsTests
{
    [TestMethod]
    public void EffectiveCores_OutsideOneToProcessorCount_IsTheProcessorCount()
    {
        Assert.AreEqual(3, new ScanOptions { MaxCores = 3 }.EffectiveCores(8));
        Assert.AreEqual(8, new ScanOptions { MaxCores = 99 }.EffectiveCores(8));
        Assert.AreEqual(8, new ScanOptions { MaxCores = 0 }.EffectiveCores(8));
        Assert.AreEqual(Environment.ProcessorCount, new ScanOptions().MaxCores);
    }

    [TestMethod]
    [DataRow("61FF", false, true)]
    [DataRow("61FF", true, false)]
    [DataRow("61EFBFBD", false, false)]
    public void OpenOnDisk_Name_IsOpenedByItsBytesOnlyWhenItIsNotUtf8OffWindows(string nameBytes, bool windows, bool byBytes)
    {
        string directory = Directory.CreateTempSubdirectory("snip-gdu-open-").FullName;
        try
        {
            string path = Path.Join(directory, "none", PathBytes.TextOf(Convert.FromHexString(nameBytes)));
            string? opened = null;

            Stream Open(string given)
            {
                opened = given;
                return Stream.Null;
            }

            if (byBytes)
            {
                Assert.AreSame(Stream.Null, ScanOptions.OpenOnDisk(path, windows, Open));
            }
            else
            {
                Assert.ThrowsExactly<DirectoryNotFoundException>(() => ScanOptions.OpenOnDisk(path, windows, Open));
            }

            Assert.AreEqual(byBytes ? path : null, opened);
        }
        finally
        {
            Directory.Delete(directory);
        }
    }
}
