namespace Snip.Eza.Code.Rendering;

/// <summary>Pins <see cref="ShareBar"/> to the bars eza 0.23.5 drew.</summary>
[TestClass]
public sealed class ShareBarTests
{
    [TestMethod]
    [DataRow(3, 3, "████████████████")]
    [DataRow(2, 3, "██████████▋")]
    [DataRow(1, 3, "█████▍")]
    [DataRow(4, 32, "██")]
    [DataRow(3, 32, "█▌")]
    [DataRow(1, 14, "█▏")]
    [DataRow(5, 256, "▍")]
    [DataRow(3, 256, "▎")]
    [DataRow(1, 256, "▏")]
    [DataRow(1, 1000, "▏")]
    [DataRow(0, 1234, "")]
    [DataRow(0, 0, "")]
    public void Draw_Share_IsInEighthsOfSixteenColumns(long code, long mostCode, string expected) =>
        Assert.AreEqual(expected, ShareBar.Draw(code, mostCode));
}
