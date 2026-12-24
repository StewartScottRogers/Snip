using System.Security.Cryptography;
using System.Text;
using Snip.Fd.Options;

namespace Snip.Fd.Help;

/// <summary>The help and version texts, compared with what fd 10.5.2 printed on Windows and Linux x64 (macOS was not measured).</summary>
[TestClass]
public sealed class FdInformationTextsTests
{
    [TestMethod]
    [DataRow(false, FdInformation.ShortHelp, false, "119781d11b556a077d3eec0feb5931c12bff6a0190a4e28a11b4d960f2beeda0")]
    [DataRow(false, FdInformation.ShortHelp, true, "b8bdec34c95c77943ae41523dcdb869b0242b04e373a32e2199dd0aebf0565df")]
    [DataRow(false, FdInformation.LongHelp, false, "516c85bd50f514cc6ece83d03b54d21d7af5abf08f34391a88fcbc722b12f5a2")]
    [DataRow(false, FdInformation.LongHelp, true, "d82c38f4250db126ab2c7596f104ce3946e68c2bba9228c3e8337396e054eafe")]
    [DataRow(true, FdInformation.ShortHelp, false, "c2311362d91f526186c280344bd77cfd4067b6ee5fcc650b64900abed8970e01")]
    [DataRow(true, FdInformation.ShortHelp, true, "7ddcf07a773708cd501b97324bacba8c27915aa0a43cf5be3993f99d36beccb8")]
    [DataRow(true, FdInformation.LongHelp, false, "1f572b9efd987ff7faaea6fb04e5d59f1f257fe302ceda85ec25170f692d7c09")]
    [DataRow(true, FdInformation.LongHelp, true, "bcb975cde106fcb45952f89a49788333293d4ab91b5febbf242aef413baabff0")]
    public void For_HelpAtEveryWidthFrom0To99_HasTheDigestOfFdsOutput(bool unix, FdInformation information, bool coloured, string expectedSha256)
    {
        StringBuilder all = new();
        for (int width = 0; width < 100; width++)
        {
            all.Append(Texts(unix, terminal: false, $"COLUMNS={width}", coloured ? "CLICOLOR_FORCE=1" : "CLICOLOR_FORCE=").For(information));
        }

        Assert.AreEqual(expectedSha256, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(all.ToString()))));
    }

    [TestMethod]
    public void For_ShortHelp_OpensAsFdsDoes() =>
        Assert.StartsWith(
            "A program to find entries in your filesystem with regex and glob based matching. By default, fd\n" +
            "respects gitignore rules, ignores hidden directories, and uses smart case.\n\n" +
            "Usage: fd.exe [OPTIONS] [pattern] [path]...\n\n" +
            "Arguments:\n" +
            "  [pattern]  the search pattern (a regular expression, unless '--glob' is used; optional)\n" +
            "  [path]...  the root directories for the filesystem search (optional, requires pattern first)\n\n" +
            "Options:\n" +
            "  -H, --hidden                     Search hidden files and directories\n",
            Texts(unix: false, terminal: false).For(FdInformation.ShortHelp));

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void For_Help_ListsOwnerOnlyWhereFdHasIt(bool unix)
    {
        FdInformationTexts texts = Texts(unix, terminal: false);

        Assert.AreEqual(unix, texts.For(FdInformation.ShortHelp).Contains("--owner", StringComparison.Ordinal));
        Assert.AreEqual(unix, texts.For(FdInformation.LongHelp).Contains("--owner", StringComparison.Ordinal));
    }

    [TestMethod]
    public void For_Version_IsPlainEvenWhereHelpIsColoured() =>
        Assert.AreEqual("fd 10.5.2\n", Texts(unix: true, terminal: true, "TERM=xterm", "CLICOLOR_FORCE=1").For(FdInformation.Version));

    [TestMethod]
    [DataRow("COLUMNS=40", true)]
    [DataRow("COLUMNS=+40", true)]
    [DataRow("COLUMNS=98", false)]
    [DataRow("COLUMNS=200", false)]
    [DataRow("COLUMNS=18446744073709551616", false)]
    [DataRow("COLUMNS=", false)]
    [DataRow("COLUMNS=x", false)]
    [DataRow("COLUMNS=-5", false)]
    [DataRow("COLUMNS= 40", false)]
    [DataRow("COLUMNS=++40", false)]
    public void For_Help_WrapsAtColumnsWhenItIsANumberBelow98(string columns, bool narrower)
    {
        string widest = Texts(unix: false, terminal: false).For(FdInformation.ShortHelp);

        string help = Texts(unix: false, terminal: false, columns).For(FdInformation.ShortHelp);

        Assert.AreEqual(narrower, help != widest);
    }

    [TestMethod]
    [DataRow(true, true, true, "TERM=xterm")]
    [DataRow(true, true, true, "TERM=")]
    [DataRow(true, true, false)]
    [DataRow(false, true, true)]
    [DataRow(true, true, false, "TERM=dumb")]
    [DataRow(false, true, false, "TERM=dumb")]
    [DataRow(true, false, false, "TERM=xterm")]
    [DataRow(true, true, false, "TERM=xterm", "NO_COLOR=1")]
    [DataRow(true, true, true, "TERM=xterm", "NO_COLOR=")]
    [DataRow(true, true, false, "TERM=xterm", "CLICOLOR=0")]
    [DataRow(true, true, false, "TERM=xterm", "CLICOLOR=0", "CI=1")]
    [DataRow(true, true, true, "TERM=dumb", "CLICOLOR=1")]
    [DataRow(true, true, true, "TERM=dumb", "CLICOLOR=")]
    [DataRow(true, true, true, "TERM=dumb", "CI=")]
    [DataRow(true, false, false, "CLICOLOR=1", "CI=1")]
    [DataRow(true, false, true, "CLICOLOR_FORCE=1")]
    [DataRow(true, false, true, "CLICOLOR_FORCE=0", "CLICOLOR=0")]
    [DataRow(true, false, false, "CLICOLOR_FORCE=")]
    [DataRow(true, false, false, "CLICOLOR_FORCE=1", "NO_COLOR=1")]
    public void For_Help_IsColouredAsFdsIs(bool unix, bool terminal, bool coloured, params string[] environment) =>
        Assert.AreEqual(coloured, Texts(unix, terminal, environment).For(FdInformation.ShortHelp).Contains('\u001b', StringComparison.Ordinal));

    [TestMethod]
    [DataRow(40, "COLUMNS=60", "COLUMNS=40")]
    [DataRow(1, "COLUMNS=60", "COLUMNS=1")]
    [DataRow(200, "COLUMNS=60", "COLUMNS=98")]
    [DataRow(null, "COLUMNS=60", "COLUMNS=60")]
    public void For_Help_WrapsAtTheTerminalsWidthBeforeColumns(int? terminalWidth, string environment, string sameAs) =>
        Assert.AreEqual(
            Texts(unix: true, terminal: false, sameAs).For(FdInformation.ShortHelp),
            Texts(unix: true, terminal: false, terminalWidth, environment).For(FdInformation.ShortHelp));

    private static FdInformationTexts Texts(bool unix, bool terminal, params string[] environment) =>
        Texts(unix, terminal, terminalWidth: null, environment);

    private static FdInformationTexts Texts(bool unix, bool terminal, int? terminalWidth, params string[] environment) =>
        new(
            unix ? "fd" : "fd.exe",
            unix,
            name => environment.FirstOrDefault(variable => variable.StartsWith(name + "=", StringComparison.Ordinal))?[(name.Length + 1)..],
            () => terminal,
            () => terminalWidth);
}
