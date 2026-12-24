using System.Security.Cryptography;
using System.Text;
using Snip.Miller.Dsl.Functions;

namespace Snip.Miller.Help;

/// <summary>Pins the long help texts by the SHA-256 of what the pinned mlr 6.24.0 writes, and short ones by their text.</summary>
[TestClass]
public sealed class MillerHelpTextTests
{
    [TestMethod]
    public void AllUsages_Functions_AreMlrsBytes() =>
        AssertSha256("6bcf3583cd063f4c9c649f40100bc770a719abd3e15f2542883ff5b027ed1aa1", MillerFunctionHelp.AllUsages(name => name));

    [TestMethod]
    public void AllUsagesByClass_Functions_AreMlrsBytes() =>
        AssertSha256("d4c2bcf1e7e6323fddfd3006a18add76e0a6bd893c92d96e6ba83f93f6828d68", MillerFunctionHelp.AllUsagesByClass(name => name));

    [TestMethod]
    public void AllUsages_Keywords_AreMlrsBytes() =>
        AssertSha256("bee1de959c4e51b63c5628023f9847788055bb686caf5b5db00e5d1e047a9c42", MillerKeywordHelp.AllUsages(name => name));

    [TestMethod]
    public void Names_Functions_AreMlrsInItsOrder() =>
        AssertSha256("76934bb7159032599110cbb3b60ddfefd6bfdae381842a4eb245e866dd9fc0d6", Lines(MillerFunctionHelp.Names));

    [TestMethod]
    public void Names_Keywords_AreMlrsInItsOrder() =>
        AssertSha256("8cc946e7427ddd4b1cda9317aaad328c5f9ad099e8176ce9539f35fdfe7d9d51", Lines(MillerKeywordHelp.Names));

    [TestMethod]
    public void ColorCodes_AreMlrsBytes() =>
        AssertSha256("3ff91e947fc325fc75a770627fec8042e236fa3520994d1493d020cf7a034051", MillerColorHelp.ColorCodes());

    [TestMethod]
    public void ColorNames_AreMlrsBytes() =>
        AssertSha256("a129a3309dde0b6040f70475b3bbcc38c4dfdbe9699a14592cc782ade0ca4fcd", MillerColorHelp.ColorNames());

    [TestMethod]
    [DataRow("topics", "2ec2b1ec13b62886c9db42db9c56ea067c6a28dc30a391c40dac3c458f1c5f37")]
    [DataRow("basic-examples", "3fcb431b6f9cbceb79e998a7f33a46b7c22d7a65a5ec74b540f29d177b1832dd")]
    [DataRow("mlrrc", "7343d50675b9421d3830992c1713b44d0282b68d8d29a147ed246160ae3bddaf")]
    [DataRow("output-colorization", "513224cd4b3b24da401daa79edf799b724bd29b4a50df733564660fb9ed83783")]
    [DataRow("type-arithmetic-info", "5e12ba063f20846b50cc06016c4e1a4709c36526175cc1abff66a712e49e0691")]
    [DataRow("type-arithmetic-info-extended", "7607113edaa5d51deb6dba9ebfc59cb59dcf36eb234d85cb12945bd73f52b87a")]
    public void Text_FixedTopic_IsMlrsBytes(string topic, string sha256) => AssertSha256(sha256, MillerTopicHelp.Text(topic)!);

    [TestMethod]
    public void FileFormats_AllTogether_AreMlrsBytes() =>
        AssertSha256("759d8298736713e4ae9f691be00735bb18816759190c931ce4c65f432d1143a4", string.Concat(MillerTopicHelp.FileFormats.Select(format => format.Value)));

    [TestMethod]
    public void Text_UnknownTopic_IsNull() => Assert.IsNull(MillerTopicHelp.Text("nosuch"));

    [TestMethod]
    public void ClassNames_AreMlrsInItsOrder() =>
        Assert.AreEqual(
            "arithmetic boolean collections conversion hashing higher-order-functions math stats string system time typing",
            string.Join(' ', MillerFunctionHelp.ClassNames));

    [TestMethod]
    [DataRow("hashing", "md5 sha1 sha256 sha512")]
    [DataRow("higher-order-functions", "any apply every fold reduce select sort")]
    [DataRow("Hashing", "")]
    public void NamesInClass_ClassName_GivesItsFunctions(string className, string names) =>
        Assert.AreEqual(names, string.Join(' ', MillerFunctionHelp.NamesInClass(className)));

    [TestMethod]
    public void Usage_Function_IsMlrsOrNull()
    {
        Assert.AreEqual("abs  (class=math #args=1) Absolute value.\n", MillerFunctionHelp.Usage("abs", name => name));
        Assert.IsNull(MillerFunctionHelp.Usage("ABS", name => name));
    }

    [TestMethod]
    public void Usage_Keyword_IsMlrsOrNull()
    {
        Assert.AreEqual("all: used in \"emit1\", \"emit\", \"emitp\", and \"unset\" as a synonym for @*\n", MillerKeywordHelp.Usage("all", name => name));
        Assert.IsNull(MillerKeywordHelp.Usage("null", name => name));
    }

    [TestMethod]
    public void Names_Functions_AllHaveAnImplementationInTheRegistry() =>
        Assert.IsEmpty(MillerFunctionHelp.Names.Except(MillerFunctionRegistrars.CreateRegistry().ImplementedNames, StringComparer.Ordinal));

    private static string Lines(IEnumerable<string> names) => string.Concat(names.Select(name => name + "\n"));

    private static void AssertSha256(string expected, string text) =>
        Assert.AreEqual(expected, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))), text);

    [TestMethod]
    public void Usages_WithAHeading_PutItRoundTheNameOnly()
    {
        static string Heading(string name) => $"<{name}>";

        Assert.AreEqual("<abs>  (class=math #args=1) Absolute value.\n", MillerFunctionHelp.Usage("abs", Heading));
        StringAssert.StartsWith(MillerKeywordHelp.Usage("all", Heading), "<all>: used in ");
        StringAssert.StartsWith(MillerFunctionHelp.AllUsagesByClass(Heading), "\n<ARITHMETIC>\n\n<bitcount>  (class=arithmetic ");
        Assert.HasCount(MillerFunctionHelp.Names.Count + 1, MillerFunctionHelp.AllUsages(name => name + "\u0001").Split('\u0001'));
        Assert.HasCount(MillerKeywordHelp.Names.Count + 1, MillerKeywordHelp.AllUsages(name => name + "\u0001").Split('\u0001'));
    }
}
