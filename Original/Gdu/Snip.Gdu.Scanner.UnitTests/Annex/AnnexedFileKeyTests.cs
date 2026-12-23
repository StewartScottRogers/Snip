namespace Snip.Gdu.Scanner.Annex;

/// <summary>Sizes read from git-annex keys: as gdu 6.0.0 listed broken links with <c>-npLaA</c>, and at the limits its source sets.</summary>
[TestClass]
public sealed class AnnexedFileKeyTests
{
    private const string Store = "../.git/annex/objects/qx/qX/";

    [TestMethod]
    [DataRow(967858083, Store + "SHA256E-s967858083--3e54.mp4/SHA256E-s967858083--3e54.mp4")]
    [DataRow(88, Store + "E-s88--x///")]
    [DataRow(66, Store + "E-m1-s66-s7--x")]
    [DataRow(55, Store + "E-s+55--x")]
    [DataRow(31, Store + "a-b:E-s31--x")]
    [DataRow(long.MaxValue, Store + "E-s9223372036854775807--x")]
    [DataRow(0, Store + "E-s9223372036854775808--x")]
    [DataRow(0, Store + "E-s99999999999999999999--x")]
    [DataRow(0, Store + "E-sX-s7--x")]
    [DataRow(0, Store + "E-s--x")]
    [DataRow(0, Store + "E--s5")]
    [DataRow(0, Store + "xxx")]
    [DataRow(0, "")]
    [DataRow(12, Store + "E-s12")]
    public void SizeIn_LinkText_ReadsTheFirstSizeFieldOfTheLastName(long expected, string linkText)
    {
        Assert.AreEqual(expected, AnnexedFileKey.SizeIn(linkText, windows: false));
        Assert.AreEqual(expected, AnnexedFileKey.SizeIn(linkText, windows: true));
    }

    [TestMethod]
    public void SizeIn_Backslashes_SeparateNamesOnWindowsAlone()
    {
        Assert.AreEqual(77, AnnexedFileKey.SizeIn(Store + @"k-s5\SHA256E-s77--x\", windows: true));
        Assert.AreEqual(0, AnnexedFileKey.SizeIn(Store + @"k-s5\SHA256E-s77--x\", windows: false));
    }

    [TestMethod]
    public void IsNamedBy_OnlyAPathIntoAnObjectStoreWithForwardSlashes_IsTrue()
    {
        Assert.IsTrue(AnnexedFileKey.IsNamedBy(Store + "xxx"));
        Assert.IsFalse(AnnexedFileKey.IsNamedBy("annex/E-s5--x"));
        Assert.IsFalse(AnnexedFileKey.IsNamedBy(@"..\.git\annex\objects\E-s5--x"));
    }
}
