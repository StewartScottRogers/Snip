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
        string[] aliases = [.. MillerMainFlagNames.All.SelectMany(flag => flag.AltNames)];

        // mlr has a few savers twice, one of them also as an alias.
        string[] described = [.. MillerHelpAsset.Read("Flags").Concat(MillerHelpAsset.Read("FormatConversionFlags")).Select(entry => entry.Key.Split(' ')[0]).Where(name => name.StartsWith('-')).Except(aliases, StringComparer.Ordinal)];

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
    [DataRow("--icsv", "Use CSV format for input data.\n", DisplayName = "name")]
    [DataRow("-c", "Use CSV format for input and output data.\n", DisplayName = "alias")]
    [DataRow("--t2m", "Use TSV for input, markdown tabular for output.\n", DisplayName = "twice in mlr, the first")]
    [DataRow("--y2y", "Use YAML format for input and output data.\n", DisplayName = "alias and later a flag")]
    [DataRow("icsv", null, DisplayName = "no dashes")]
    [DataRow("--ICSV", null, DisplayName = "capitals")]
    [DataRow("", null, DisplayName = "empty")]
    public void Description_Name_IsMlrsOrNull(string name, string? description) => Assert.AreEqual(description, MillerFlagHelp.Description(name));

    [TestMethod]
    [DataRow("icsv", "--icsv --icsvlite", DisplayName = "part of a name")]
    [DataRow("headerless", "--headerless-csv-output --implicit-csv-header", DisplayName = "part of an alias")]
    [DataRow("t2m", "--t2m --t2m", DisplayName = "twice in mlr")]
    [DataRow("y2y", "--yaml --y2y", DisplayName = "alias and later a flag")]
    [DataRow("ICSV", "", DisplayName = "capitals")]
    [DataRow("i.sv", "", DisplayName = "no regular expression")]
    [DataRow("comma", "", DisplayName = "not in the argument or the description")]
    public void DescriptionsOfNamesWith_Text_AreTheFlagsMlrFinds(string text, string names) =>
        Assert.AreEqual(names, string.Join(' ', MillerFlagHelp.DescriptionsOfNamesWith(text).Select(flag => flag.Key)));

    [TestMethod]
    [DataRow("")]
    [DataRow("-")]
    public void DescriptionsOfNamesWith_TextInEveryName_AreMlrsBytesInItsOrder(string text) =>
        AssertSha256("c718fc187d8141ed4365ad61237b1f47a03a2c204a0fe4e30ed3d0f5291b74fd", string.Concat(MillerFlagHelp.DescriptionsOfNamesWith(text).Select(flag => $"{flag.Key}\n{flag.Value}")));

    [TestMethod]
    public void SeparatorAliases_AreMlrsBytes() =>
        AssertSha256("53069ce7d8065d7f11ff75de7169cd0a3fc3982624b272be089ed06c69b9e7dd", MillerFlagHelp.SeparatorAliases());

    [TestMethod]
    public void SeparatorRegexAliases_AreMlrs() =>
        Assert.AreEqual("spaces     = \"( )+\"\ntabs       = \"(\\t)+\"\nwhitespace = \"([ \\t])+\"\n", MillerFlagHelp.SeparatorRegexAliases());

    private static void AssertSha256(string expected, string text) =>
        Assert.AreEqual(expected, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))), text);
}
