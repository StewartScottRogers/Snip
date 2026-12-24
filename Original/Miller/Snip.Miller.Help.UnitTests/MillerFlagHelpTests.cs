using System.Security.Cryptography;
using System.Text;
using Snip.Miller.Options;

namespace Snip.Miller.Help;

/// <summary>Pins the help about main flags against what the pinned mlr 6.24.0 writes, the same bytes on Windows and Linux.</summary>
[TestClass]
public sealed class MillerFlagHelpTests
{
    [TestMethod]
    public void Sections_AllTogether_AreTheBytesOfMlrsFlagsShorthand() =>
        AssertSha256(
            "34bdc53cad506d9609ed18ea6ddbb1e4063b6befdc8a55ba3bd50f1673ea996a",
            string.Join('\n', MillerFlagHelp.Sections.Select(section => $"{section.Heading}\n\n{section.Introduction}{string.Concat(section.Flags.Select(flag => flag.PaddedNames + flag.Description))}")));

    [TestMethod]
    public void DescribedNames_AreTheFlagsTheCommandLineAccepts()
    {
        string[] accepted = [.. MillerMainFlagNames.All.Select(flag => flag.Name)];
        string[] described = [.. MillerHelpAsset.Read("Flags").Concat(MillerHelpAsset.Read("FormatConversionFlags")).Select(entry => entry.Key.Split(' ')[0]).Where(name => name.StartsWith('-'))];

        Assert.AreEqual(string.Empty, string.Join(' ', accepted.Except(described, StringComparer.Ordinal)), "accepted, with no help");
        Assert.AreEqual(string.Empty, string.Join(' ', described.Except(accepted, StringComparer.Ordinal)), "with help, not accepted");
        Assert.HasCount(accepted.Length, described);
    }

    [TestMethod]
    public void Topics_AreThoseHelpTopicsNames()
    {
        string topics = MillerTopicHelp.Text("topics")!;

        Assert.HasCount(15, MillerFlagHelp.Sections);
        foreach (MillerFlagHelpSection section in MillerFlagHelp.Sections)
        {
            StringAssert.Contains(topics, $"\n  mlr help {section.Topic}\n");
        }
    }

    [TestMethod]
    public void Usage_EveryNameOfEveryFlag_IsMlrsBytes() =>
        AssertSha256("c219dd6c85e74201614400c19184a3806cc79159d9dc52013731e079da30ef93", string.Join('\n', MillerMainFlagNames.All.SelectMany(flag => flag.AltNames.Prepend(flag.Name)).Order(StringComparer.Ordinal).Select(MillerFlagHelp.Usage)));

    [TestMethod]
    [DataRow("--icsv", "Use CSV format for input data.", DisplayName = "name")]
    [DataRow("-c", "Use CSV format for input and output data.", DisplayName = "alias")]
    [DataRow("--c2p", "Use CSV for input, PPRINT for output.", DisplayName = "flag no section lists")]
    [DataRow("--prepipe-bz2", "Same as  `--prepipe bz2`, except this is allowed in `.mlrrc`.", DisplayName = "two spaces kept")]
    [DataRow("icsv", "Not found.", DisplayName = "no dashes")]
    [DataRow("--ICSV", "Not found.", DisplayName = "capitals")]
    [DataRow("", "Not found.", DisplayName = "empty")]
    public void Usage_Name_IsMlrs(string name, string description) => Assert.AreEqual($"{name}:\n{description}\n", MillerFlagHelp.Usage(name));

    [TestMethod]
    public void SeparatorAliases_AreMlrsBytes() =>
        AssertSha256("53069ce7d8065d7f11ff75de7169cd0a3fc3982624b272be089ed06c69b9e7dd", MillerFlagHelp.SeparatorAliases());

    [TestMethod]
    public void SeparatorRegexAliases_AreMlrs() =>
        Assert.AreEqual("spaces     = \"( )+\"\ntabs       = \"(\\t)+\"\nwhitespace = \"([ \\t])+\"\n", MillerFlagHelp.SeparatorRegexAliases());

    private static void AssertSha256(string expected, string text) =>
        Assert.AreEqual(expected, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))), text);
}
