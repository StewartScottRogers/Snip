using System.Reflection;
using System.Text.RegularExpressions;

namespace Snip.Console;

/// <summary>
/// Checks THIRD-PARTY-NOTICES.txt, which every package and release archive carries, against the documented upstreams
/// and the notices bat's embedded syntax definitions and themes came with. The files are embedded in this assembly.
/// </summary>
[TestClass]
public sealed partial class ThirdPartyNoticesTests
{
    private const string EntryBorder = "================================================================================";

    /// <summary>The one upstream Snip holds no code of: it is under the EUPL and was reimplemented (ADR-0003).</summary>
    private const string UpstreamNotIncluded = "eza";

    private static readonly Assembly TestAssembly = typeof(ThirdPartyNoticesTests).Assembly;

    private static readonly string Notices = ReadText(TestAssembly, "THIRD-PARTY-NOTICES.txt");

    [TestMethod]
    public void Notices_EveryDocumentedUpstreamButEza_HasAnEntryForItsPinnedVersion()
    {
        (string Name, string Version)[] upstreams = [.. DocumentedUpstreams()];

        Assert.HasCount(10, upstreams);
        foreach ((string name, string version) in upstreams.Where(upstream => upstream.Name != UpstreamNotIncluded))
        {
            Assert.Contains($"\n{EntryBorder}\n{name} {version}\n{EntryBorder}\n", Notices, $"{name} has no entry.");
        }
    }

    [TestMethod]
    public void Notices_Eza_IsNamedAsNotIncludedAndHasNoEntry()
    {
        string version = DocumentedUpstreams().Single(upstream => upstream.Name == UpstreamNotIncluded).Version;

        Assert.Contains($"\n- eza {version} is not included.", Notices);
        Assert.DoesNotContain($"\n{EntryBorder}\neza", Notices);
    }

    [TestMethod]
    public void Notices_EveryNoticeEmbeddedWithBatsSyntaxesAndThemes_IsHeldWhole()
    {
        int checkedNotices = 0;
        foreach (string library in (string[])["Snip.Bat.Syntax.UnitLibrary", "Snip.Bat.Themes.UnitLibrary"])
        {
            Assembly assembly = Assembly.Load(library);
            foreach (string name in assembly.GetManifestResourceNames().Where(name => name.Contains("Assets/Acknowledgements/", StringComparison.Ordinal) || name.EndsWith(".Acknowledgements.txt", StringComparison.Ordinal)))
            {
                Assert.IsTrue(Notices.Contains(ReadText(assembly, name).TrimEnd('\n'), StringComparison.Ordinal), $"{name} is not in the notices.");
                checkedNotices++;
            }
        }

        Assert.IsGreaterThan(80, checkedNotices);
    }

    [TestMethod]
    public void Notices_MlrsYamlModule_HasItsLicenceItsNoticeAndTheApacheLicence()
    {
        string entry = Entry("go.yaml.in/yaml/v3 v3.0.6");

        Assert.Contains("\nCopyright (c) 2006-2011 Kirill Simonov\n", entry, "The MIT part of LICENSE is missing.");
        Assert.Contains("\nCopyright (c) 2011-2019 Canonical Ltd\n", entry, "The Apache part of LICENSE is missing.");
        Assert.Contains("\nCopyright 2011-2016 Canonical Ltd.\n", entry, "NOTICE is missing.");
        Assert.Contains("\n   END OF TERMS AND CONDITIONS\n", entry, "The Apache License 2.0 is missing.");
    }

    [TestMethod]
    [DataRow("strsim 0.11.1", "Danny Guo")]
    [DataRow("shell-words 1.1.1", "Tomasz Miąsko")]
    [DataRow("unicode-width 0.2.2", "The Rust Project Developers")]
    [DataRow("etcetera 0.11.0", "Permission is hereby granted, free of charge")]
    [DataRow("gopkg.in/yaml.v3 v3.0.1", "Kirill Simonov")]
    [DataRow("pflag v1.0.10", "Alex Ogier")]
    [DataRow("go-shellquote v0.0.0-20180428030007-95032a82bc51", "Kevin Ballard")]
    [DataRow("strftime v1.2.1 (github.com/lestrrat-go/strftime)", "2016 lestrrat")]
    [DataRow("uniseg v0.4.7", "Oliver Kuederle")]
    [DataRow("statmodel v0.0.0-20210519035403-ee97d3e48df1 (github.com/kshedden/statmodel)", "Kerby Shedden")]
    [DataRow("Unicode Character Database", "Unicode, Inc.")]
    public void Notices_LibraryAPortFollows_HasAnEntryWithItsLicence(string title, string licenceText) =>
        Assert.Contains(licenceText, Entry(title));

    [TestMethod]
    [DataRow("Snip.Console.csproj")]
    [DataRow("Snip.Api.csproj")]
    [DataRow("Snip.Mcp.csproj")]
    public void PackageProject_Notices_ArePackedAtThePackageRoot(string project)
    {
        string text = ReadText(TestAssembly, project);

        Assert.Contains("""<None Include="..\..\..\THIRD-PARTY-NOTICES.txt" Pack="true" PackagePath="/" """, text);
    }

    /// <summary>Gets the text of the entry titled <paramref name="title"/>, up to the next entry.</summary>
    private static string Entry(string title)
    {
        string heading = $"\n{EntryBorder}\n{title}\n{EntryBorder}\n";
        int start = Notices.IndexOf(heading, StringComparison.Ordinal);
        Assert.IsGreaterThanOrEqualTo(0, start, $"{title} has no entry.");
        int textStart = start + heading.Length;
        int end = Notices.IndexOf($"\n{EntryBorder}\n", textStart, StringComparison.Ordinal);
        return Notices[textStart..(end < 0 ? Notices.Length : end)];
    }

    private static IEnumerable<(string Name, string Version)> DocumentedUpstreams() =>
        TestAssembly.GetManifestResourceNames()
            .Where(name => name.StartsWith("Upstreams/", StringComparison.Ordinal))
            .Select(name => (Document: name, Match: UpstreamHeading().Match(ReadText(TestAssembly, name))))
            .Select(found => found.Match.Success
                ? (found.Match.Groups["name"].Value, found.Match.Groups["version"].Value)
                : throw new InvalidDataException($"{found.Document} does not start with its upstream's name and pinned version."));

    private static string ReadText(Assembly assembly, string resourceName)
    {
        using Stream stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException($"{assembly.GetName().Name} embeds no {resourceName}.");
        using StreamReader reader = new(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }

    /// <summary>An upstream document's title and first line, such as "# bat (`snip view`)" and "pinned at v0.27.0 in".</summary>
    [GeneratedRegex(@"\A# (?<name>\S+) \(`snip [a-z]+`\)\n\nUpstream: <[^>]+>, pinned at (?<version>\S+) in ")]
    private static partial Regex UpstreamHeading();
}
