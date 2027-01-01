using System.Security.Cryptography;
using System.Text;

namespace Snip.Miller.Help;

/// <summary>Pins the JSON help by the SHA-256 of what the pinned mlr 6.24.0 writes, and short answers by their text.</summary>
[TestClass]
public sealed class MillerJsonHelpTests
{
    private const string Abs = "[\n  {\n    \"name\": \"abs\",\n    \"class\": \"math\",\n    \"arity\": \"1\",\n    \"help\": \"Absolute value.\"\n  }\n]\n";

    private const string KeywordAll = "[\n  {\n    \"name\": \"all\",\n    \"help\": \"used in \\\"emit1\\\", \\\"emit\\\", \\\"emitp\\\", and \\\"unset\\\" as a synonym for @*\"\n  }\n]\n";

    private const string CsvFlag = "[\n  {\n    \"section\": \"File-format flags\",\n    \"name\": \"--csv\",\n    \"alt_names\": [\n      \"-c\",\n      \"--c2c\"\n    ],\n    \"help\": \"Use CSV format for input and output data.\"\n  }\n]\n";

    [TestMethod]
    [DataRow(new string[0], "b2960ab85415d5fa506fd2f923c64950cc1a3b482a6e88bf9ed09e14be2b5ec3", DisplayName = "the whole catalogue")]
    [DataRow(new[] { "--index" }, "1535ff6eaf293cc959c70b48f43bd4f81c41a81101844184f264f04e36b97ab4", DisplayName = "--index")]
    [DataRow(new[] { "verb", "--index", "cat" }, "1535ff6eaf293cc959c70b48f43bd4f81c41a81101844184f264f04e36b97ab4", DisplayName = "--index among words")]
    [DataRow(new[] { "verb", "cat" }, "bd3d7cf5c5c87cc38af2bfbf076688206da4b155fa0ddbf0a64badaa4051e60c", DisplayName = "verb cat")]
    [DataRow(new[] { "verbs", "nosuch", "cat" }, "bd3d7cf5c5c87cc38af2bfbf076688206da4b155fa0ddbf0a64badaa4051e60c", DisplayName = "an unknown verb left out")]
    public void Answer_LongText_IsMlrsBytes(string[] words, string sha256)
    {
        (string text, int exitCode) = MillerJsonHelp.Answer(words);

        Assert.AreEqual((0, sha256), (exitCode, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))));
    }

    [TestMethod]
    [DataRow(new[] { "function", "abs" }, Abs, DisplayName = "function abs")]
    [DataRow(new[] { "functions", "ABS", "abs" }, Abs, DisplayName = "names are matched by case")]
    [DataRow(new[] { "keyword", "all" }, KeywordAll, DisplayName = "keyword all")]
    [DataRow(new[] { "flag", "-c" }, CsvFlag, DisplayName = "a flag by another spelling")]
    [DataRow(new[] { "flags", "--csv" }, CsvFlag, DisplayName = "a flag by its name")]
    [DataRow(new[] { "keywords", "nosuch" }, "[]\n", DisplayName = "no entry")]
    public void Answer_Names_GivesTheirEntries(string[] words, string expected) =>
        Assert.AreEqual((expected, 0), MillerJsonHelp.Answer(words));

    [TestMethod]
    [DataRow("verb", 1)]
    [DataRow("function", 2)]
    [DataRow("flag", 3)]
    [DataRow("keyword", 4)]
    public void Answer_KindWithoutNames_GivesEveryEntryOfIt(string kind, int position)
    {
        string catalog = MillerJsonHelp.Answer([]).Text;
        string[] arrays = catalog.Split("\n  \"")[2..];

        (string text, int exitCode) = MillerJsonHelp.Answer([kind]);

        // The kind's array in the catalogue, one level less deep.
        string inCatalog = arrays[position][(arrays[position].IndexOf('[', StringComparison.Ordinal) + 1)..arrays[position].LastIndexOf(']')];
        Assert.AreEqual((0, "[" + inCatalog.Replace("\n  ", "\n", StringComparison.Ordinal) + "]\n"), (exitCode, text));
    }

    [TestMethod]
    [DataRow("find")]
    [DataRow("--help")]
    [DataRow("KEYWORD")]
    public void Answer_OtherTopic_IsUnsupported(string topic) =>
        Assert.AreEqual(
            ($"mlr help --as-json: unsupported topic \"{topic}\".\nSupported: (no topic) for the full catalog, or one of: verb, function, flag, keyword.\nWith --index: lightweight name+summary list across all catalog items.\n", 1),
            MillerJsonHelp.Answer([topic, "x"]));

    [TestMethod]
    [DataRow("1", true)]
    [DataRow("true", true)]
    [DataRow("True", true)]
    [DataRow("TRUE", true)]
    [DataRow("yes", true)]
    [DataRow("Yes", true)]
    [DataRow("YES", true)]
    [DataRow("on", false)]
    [DataRow("0", false)]
    [DataRow("", false)]
    [DataRow(null, false)]
    public void IsAskedForBy_Value_IsTrueForMlrsWords(string? value, bool expected) =>
        Assert.AreEqual(expected, MillerJsonHelp.IsAskedForBy(value));
}
