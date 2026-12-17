using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Environment;
using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.UnitTests.Colours.Environment;

[TestClass]
public sealed class ColourSchemeTests
{
    private const string Escape = "\u001b";

    // Measured on eza 0.23.5 on Windows: eza --color=always -1 over a directory d and files a.txt, b.rs and zz.
    [TestMethod]
    [DataRow(null, null, null, "[1;34m", "", "[1;33m")]
    [DataRow("di=31:*.txt=32", null, null, "[31m", "[32m", "[1;33m")]
    [DataRow("di=31:*.txt=32", "di=33", null, "[33m", "[32m", "[1;33m")]
    [DataRow("di=31", "reset", null, "[31m", "", "")]
    [DataRow("di=31:reset:*.txt=35", null, null, "[31m", "[35m", "[1;33m")]
    [DataRow(null, "reset:di=35", null, "[35m", "", "")]
    [DataRow(null, "*.txt=32:di=31:reset", null, "[31m", "[32m", "[1;33m")]
    [DataRow("di=31:*.txt=32", "reset", null, "[31m", "[32m", "")]
    [DataRow(null, "sc=31:*.rs=32", null, "[1;34m", "", "[32m")]
    [DataRow(null, "*.rs=32:sc=31", null, "[1;34m", "", "[32m")]
    [DataRow("ex=31:*.rs=32", "sc=33", null, "[1;34m", "", "[32m")]
    [DataRow(null, "*.txt=31:a.*=32", null, "[1;34m", "[32m", "[1;33m")]
    [DataRow(null, "a.*=32:*.txt=31", null, "[1;34m", "[31m", "[1;33m")]
    [DataRow("*.txt=31", "*.txt=32", null, "[1;34m", "[32m", "[1;33m")]
    [DataRow("*.txt=32", "a.*=31", null, "[1;34m", "[31m", "[1;33m")]
    [DataRow(null, "RESET", null, "[1;34m", "", "[1;33m")]
    [DataRow(null, "reset=1", null, "[1;34m", "", "[1;33m")]
    [DataRow(null, " reset", null, "[1;34m", "", "[1;33m")]
    [DataRow(null, ":reset", null, "[1;34m", "", "[1;33m")]
    [DataRow(null, "reset:", null, "[1;34m", "", "")]
    [DataRow(null, "reset:reset", null, "[1;34m", "", "")]
    [DataRow(null, null, "reset:di=31", "[31m", "", "")]
    [DataRow(null, null, "di=31", "[31m", "", "[1;33m")]
    [DataRow(null, "", "di=31", "[1;34m", "", "[1;33m")]
    [DataRow(null, "di=32", "di=31", "[32m", "", "[1;33m")]
    [DataRow("reset", null, null, "[1;34m", "", "[1;33m")]
    [DataRow(null, "di=", null, "[1;34m", "", "[1;33m")]
    [DataRow(null, "di", null, "[1;34m", "", "[1;33m")]
    [DataRow(null, "=31", null, "[1;34m", "", "[1;33m")]
    [DataRow(null, "di=31=32", null, "[1;34m", "", "[1;33m")]
    [DataRow(null, " di=31", null, "[1;34m", "", "[1;33m")]
    [DataRow(null, "DI=31", null, "[1;34m", "", "[1;33m")]
    [DataRow(null, "di=xyz", null, "", "", "[1;33m")]
    [DataRow("di=31", "di=", null, "[31m", "", "[1;33m")]
    [DataRow("di=31", "di=xyz", null, "", "", "[1;33m")]
    [DataRow(null, "di=31::*.txt=32", null, "[31m", "[32m", "[1;33m")]
    [DataRow(null, "[a=35:*.rs=36", null, "[1;34m", "", "[36m")]
    [DataRow(null, "a.txt=35:*=36", null, "[1;34m", "[36m", "[36m")]
    [DataRow(null, "d*=35", null, "[1;34m", "", "[1;33m")]
    public void Create_StylesNamesAsEzaDoes(string? lsColors, string? ezaColors, string? exaColors, string directory, string text, string source)
    {
        ColourScheme scheme = ColourScheme.Create(lsColors, ezaColors, exaColors);

        Assert.AreEqual(Prefix(directory), scheme.FileNameStyle(EntryKind.Directory, false, "d").Prefix);
        Assert.AreEqual(Prefix(text), scheme.FileNameStyle(EntryKind.File, false, "a.txt").Prefix);
        Assert.AreEqual(Prefix(source), scheme.FileNameStyle(EntryKind.File, false, "b.rs").Prefix);
    }

    // Measured on eza 0.23.5: a file named after the key turned purple when the key was taken as a glob.
    [TestMethod]
    [DataRow("no")]
    [DataRow("mi")]
    [DataRow("tw")]
    [DataRow("su")]
    [DataRow("do")]
    [DataRow("lc")]
    [DataRow("ur")]
    [DataRow("sn")]
    [DataRow("ic")]
    [DataRow("Sn")]
    [DataRow("reset")]
    public void Create_LsColorsKnowsOnlyLsKeys(string key)
    {
        ColourScheme scheme = ColourScheme.Create(key + "=35", null, null);

        Assert.AreEqual(Escape + "[35m", scheme.FileNameStyle(EntryKind.File, false, key).Prefix);
    }

    [TestMethod]
    [DataRow("no", true)]
    [DataRow("mi", true)]
    [DataRow("rs", true)]
    [DataRow("ow", true)]
    [DataRow("st", true)]
    [DataRow("ca", true)]
    [DataRow("sg", true)]
    [DataRow("mh", true)]
    [DataRow("rc", true)]
    [DataRow("ec", true)]
    [DataRow("cl", true)]
    [DataRow("ic", true)]
    [DataRow("UR", true)]
    [DataRow("Ur", true)]
    [DataRow("tw", false)]
    [DataRow("su", false)]
    [DataRow("do", false)]
    [DataRow("lc", false)]
    [DataRow("ur", false)]
    [DataRow("uR", false)]
    [DataRow("sn", false)]
    [DataRow("sb", false)]
    [DataRow("ga", false)]
    [DataRow("Gd", false)]
    [DataRow("Sl", false)]
    [DataRow("ff", false)]
    [DataRow("bO", false)]
    public void Create_EzaColorsTakesAnUnknownKeyAsAGlob(string key, bool isGlob)
    {
        ColourScheme scheme = ColourScheme.Create(null, key + "=35", null);

        Assert.AreEqual(isGlob, scheme.FileNameStyle(EntryKind.File, false, key).Prefix == Escape + "[35m");
    }

    [TestMethod]
    public void Create_EzaColorsSetsEveryListedKey()
    {
        string[] keys =
        [
            "di", "ex", "fi", "pi", "so", "bd", "cd", "ln", "or", "oc", "ur", "uw", "ux", "ue", "gr", "gw", "gx", "tr", "tw", "tx",
            "su", "sf", "xa", "nb", "nk", "nm", "ng", "nt", "ub", "uk", "um", "ug", "ut", "df", "ds", "uu", "uR", "un", "gu", "gR",
            "gn", "lc", "lm", "ga", "gm", "gd", "gv", "gt", "gi", "gc", "Gm", "Go", "Gc", "Gd", "xx", "da", "in", "bl", "hd", "lp",
            "cc", "bO", "sp", "mp", "im", "vi", "mu", "lo", "cr", "do", "co", "tm", "cm", "bu", "sc", "Sn", "Su", "Sr", "St", "Sl", "ff",
        ];

        ColourScheme scheme = ColourScheme.Create(null, string.Join(':', keys.Select(key => key + "=38;5;200")), null);

        foreach (string key in keys)
        {
            Assert.AreEqual(Escape + "[38;5;200m", scheme.Theme[key].Prefix, key);
        }
    }

    // Measured on eza 0.23.5 with -l on a three-byte file: sn sets every size number key, and a later entry wins.
    [TestMethod]
    [DataRow("sn=35:sb=36", "[35m", "[36m")]
    [DataRow("sn=35:nb=31:ub=32", "[31m", "[32m")]
    [DataRow("nb=31:sn=35", "[35m", "[32m")]
    public void Create_SizeKeysSetEveryMagnitude(string ezaColors, string number, string unit)
    {
        ColourScheme scheme = ColourScheme.Create(null, ezaColors, null);

        Assert.AreEqual(Escape + number, scheme.Theme.SizeNumberStyle(0).Prefix);
        Assert.AreEqual(Escape + unit, scheme.Theme.SizeUnitStyle(0).Prefix);
        if (ezaColors.StartsWith("sn=35:sb", StringComparison.Ordinal))
        {
            Assert.AreEqual(Escape + number, scheme.Theme.SizeNumberStyle(4).Prefix);
            Assert.AreEqual(Escape + unit, scheme.Theme.SizeUnitStyle(4).Prefix);
        }
    }

    // Measured on eza 0.23.5: eza -1 b.rs x.png Makefile a.txt, and -l for the header, size and date.
    [TestMethod]
    [DataRow("reset:sc=31:bu=32", "", "")]
    [DataRow("reset:im=33", "", "")]
    [DataRow("reset:fi=36", "[36m", "[36m")]
    [DataRow("sc=31:im=33", "[31m", "[33m")]
    public void FileNameStyle_AfterReset_IgnoresFileClasses(string ezaColors, string source, string image)
    {
        ColourScheme scheme = ColourScheme.Create(null, ezaColors, null);

        Assert.AreEqual(Prefix(source), scheme.FileNameStyle(EntryKind.File, false, "b.rs").Prefix);
        Assert.AreEqual(Prefix(image), scheme.FileNameStyle(EntryKind.File, false, "x.png").Prefix);
    }

    [TestMethod]
    public void Create_WithReset_KeepsEveryKeysStyle()
    {
        ColourScheme scheme = ColourScheme.Create(null, "reset", null);

        Assert.IsFalse(scheme.ClassifiesFiles);
        Assert.AreEqual(Escape + "[4m", scheme.Theme["hd"].Prefix);
        Assert.AreEqual(Escape + "[34m", scheme.Theme["da"].Prefix);
        Assert.AreEqual(Escape + "[32m", scheme.Theme.SizeNumberStyle(0).Prefix);
        Assert.AreEqual(Escape + "[1;90m", scheme.Theme["xx"].Prefix);
        Assert.AreEqual(Escape + "[1;33m", scheme.Theme["sc"].Prefix);
    }

    [TestMethod]
    public void FileNameStyle_ForAnExecutableFile_KeepsEx()
    {
        ColourScheme scheme = ColourScheme.Create(null, "*.sh=35", null);

        Assert.AreEqual(Escape + "[1;32m", scheme.FileNameStyle(EntryKind.File, true, "run.sh").Prefix);
    }

    [TestMethod]
    public void FileNameStyle_WithNull_Throws()
    {
        ColourScheme scheme = ColourScheme.Create(null, null, null);

        Assert.ThrowsExactly<ArgumentNullException>(() => scheme.FileNameStyle(EntryKind.File, false, null!));
    }

    [TestMethod]
    [DataRow(null, null, "nb", false)]
    [DataRow("di=31", null, "di", true)]
    [DataRow("ur=31", null, "ur", false)]
    [DataRow(null, "sn=35", "nt", true)]
    [DataRow(null, "sn=35", "ub", false)]
    [DataRow(null, "sb=36", "uk", true)]
    [DataRow(null, "nk=35", "nk", true)]
    [DataRow(null, "nk=35", "nb", false)]
    [DataRow(null, "*.txt=32", "*.txt", false)]
    public void SetsKey_Key_SaysWhetherAVariableSetIt(string? lsColors, string? ezaColors, string key, bool expected)
    {
        ColourScheme scheme = ColourScheme.Create(lsColors, ezaColors, null);

        Assert.AreEqual(expected, scheme.SetsKey(key));
    }

    private static string Prefix(string codes) => codes.Length == 0 ? string.Empty : Escape + codes;
}
