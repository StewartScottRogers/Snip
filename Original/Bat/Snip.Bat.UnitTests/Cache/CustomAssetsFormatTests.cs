using System.Security.Cryptography;

namespace Snip.Bat.Cache;

/// <summary>The cache file's bytes: what is written is read, and whatever is cut, changed or made up is refused.</summary>
[TestClass]
public sealed class CustomAssetsFormatTests
{
    private const int NumberAt = 16;
    private const int HashAt = 20;
    private const int AssetsAt = 52;

    private static readonly CustomAssets Assets = new(true, [new("T", "theme")], [new("S", "syntax \u00e9"), new("S", "again")]);

    [TestMethod]
    public void WriteThenRead_Assets_GivesThem()
    {
        byte[] file = CustomAssetsFormat.Write(Assets);

        Assert.AreEqual(CustomAssetsFormat.Number, CustomAssetsFormat.ReadNumber(file));
        CustomAssets read = CustomAssetsFormat.Read(file)!;
        Assert.IsTrue(read.Blank);
        CollectionAssert.AreEqual(Assets.Themes.ToArray(), read.Themes.ToArray());
        CollectionAssert.AreEqual(Assets.Syntaxes.ToArray(), read.Syntaxes.ToArray());
        Assert.IsFalse(CustomAssetsFormat.Read(CustomAssetsFormat.Write(new CustomAssets(false, [], [])))!.Blank);
    }

    [TestMethod]
    public void Read_FileCutAnywhere_IsRefused()
    {
        byte[] file = CustomAssetsFormat.Write(Assets);

        for (int length = 0; length < file.Length; length++)
        {
            byte[] cut = file[..length];
            Assert.IsTrue(CustomAssetsFormat.ReadNumber(cut) is null || CustomAssetsFormat.Read(cut) is null, $"{length} bytes");
        }
    }

    [TestMethod]
    public void Read_AnyByteChanged_IsRefusedOrNoLongerThisFormat()
    {
        byte[] file = CustomAssetsFormat.Write(Assets);

        for (int index = 0; index < file.Length; index++)
        {
            byte[] changed = [.. file];
            changed[index] ^= 0x40;
            Assert.IsTrue(CustomAssetsFormat.ReadNumber(changed) != CustomAssetsFormat.Number || CustomAssetsFormat.Read(changed) is null, $"byte {index}");
        }
    }

    // A file somebody made, with the right hash: each count, length, text and name is checked as well.
    [TestMethod]
    [DataRow("02 00000000 00000000", DisplayName = "a flag that is neither 0 nor 1")]
    [DataRow("00 00000000 00000000 00", DisplayName = "a byte too many")]
    [DataRow("00 FFFFFFFF", DisplayName = "a count below zero")]
    [DataRow("00 E9030000", DisplayName = "a count above the limit")]
    [DataRow("00 01000000 FFFFFF7F", DisplayName = "a text longer than the file")]
    [DataRow("00 01000000 FFFFFFFF", DisplayName = "a text of less than nothing")]
    [DataRow("00 01000000 0000", DisplayName = "half a number")]
    [DataRow("00 01000000 01000000 FF 00000000 00000000", DisplayName = "a name that is not UTF-8")]
    [DataRow("00 01000000 01000000 1B 00000000 00000000", DisplayName = "a name with an escape")]
    [DataRow("", DisplayName = "nothing")]
    public void Read_MadeUpFile_IsRefused(string assets)
    {
        byte[] bytes = Convert.FromHexString(assets.Replace(" ", string.Empty, StringComparison.Ordinal));
        byte[] file = [.. CustomAssetsFormat.Write(Assets)[..HashAt], .. SHA256.HashData(bytes), .. bytes];

        Assert.AreEqual(CustomAssetsFormat.Number, CustomAssetsFormat.ReadNumber(file));
        Assert.IsNull(CustomAssetsFormat.Read(file));
    }

    [TestMethod]
    public void Layout_IsMarkNumberHashThenAssets()
    {
        byte[] file = CustomAssetsFormat.Write(Assets);

        CollectionAssert.AreEqual("snip view cache\n"u8.ToArray(), file[..NumberAt]);
        CollectionAssert.AreEqual(new byte[] { 1, 0, 0, 0 }, file[NumberAt..HashAt]);
        CollectionAssert.AreEqual(SHA256.HashData(file[AssetsAt..]), file[HashAt..AssetsAt]);
    }
}
