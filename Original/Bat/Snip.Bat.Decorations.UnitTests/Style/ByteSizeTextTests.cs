using Snip.Bat.Decorations.Style;

namespace Snip.Bat.Decorations.Tests.Style;

/// <summary>Pins ByteSizeText to bat 0.27.0's measured Size: header.</summary>
[TestClass]
public sealed class ByteSizeTextTests
{
    [TestMethod]
    [DataRow(0L, "0 B")]
    [DataRow(4L, "4 B")]
    [DataRow(1023L, "1023 B")]
    [DataRow(1024L, "1.0 KiB")]
    [DataRow(1280L, "1.2 KiB")]
    [DataRow(1500L, "1.5 KiB")]
    [DataRow(1048576L, "1.0 MiB")]
    [DataRow(1234567L, "1.2 MiB")]
    [DataRow(1073741824L, "1.0 GiB")]
    public void Format_Bytes_MatchesBat(long bytes, string expected)
    {
        Assert.AreEqual(expected, ByteSizeText.Format(bytes));
    }
}
