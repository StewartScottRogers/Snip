using System.Reflection;
using System.Text;
using Snip.Bat.Syntax.Selection.Catalogue;
using Snip.Bat.Themes.Selection;

namespace Snip.Bat;

/// <summary>The licence notices of what <c>snip view</c> holds of others' work, which <c>--acknowledgements</c> prints: bat, the
/// crates it is translated from, and the syntax definitions and themes it embeds. Read from the notices embedded beside
/// them, so an asset imported with its licence is acknowledged without a change here.</summary>
public static class BatAcknowledgements
{
    private const string SyntaxNoticePrefix = "Assets/Acknowledgements/";
    private const string BatNotice = SyntaxNoticePrefix + "02_Extra/LICENSE-MIT";
    private const string CrateNoticePrefix = "Snip.Bat.Assets.Crates.";
    private const string ThemeNotices = "Snip.Bat.Themes.Assets.Acknowledgements.txt";
    private const string TextExtension = ".txt";

    private const string Introduction = "snip view is ported from bat 0.27.0 (https://github.com/sharkdp/bat) and holds the works named below, each under its own licence.\n\n\n";

    private static readonly Assembly HubAssembly = typeof(BatAcknowledgements).Assembly;
    private static readonly Assembly SyntaxAssembly = typeof(SyntaxCatalogue).Assembly;
    private static readonly Assembly ThemeAssembly = typeof(EmbeddedThemes).Assembly;

    /// <summary>Gets the notices, laid out as bat lays out its own: <c>## name</c>, then the licence text. Lines end in LF.</summary>
    public static string Text => Introduction + string.Concat(Sections().Select(section => $"## {section.Title}\n\n{section.Notice.TrimEnd('\n')}\n\n\n"));

    private static IEnumerable<(string Title, string Notice)> Sections() =>
    [
        ("bat 0.27.0", ReadResource(SyntaxAssembly, BatNotice)),
        .. ResourceNames(HubAssembly, CrateNoticePrefix).Select(name => ("crates/" + name[CrateNoticePrefix.Length..^TextExtension.Length], ReadResource(HubAssembly, name))),
        .. ResourceNames(SyntaxAssembly, SyntaxNoticePrefix).Select(name => ("syntaxes/" + name[SyntaxNoticePrefix.Length..], ReadResource(SyntaxAssembly, name))),
        ("themes", ReadResource(ThemeAssembly, ThemeNotices)),
    ];

    private static IEnumerable<string> ResourceNames(Assembly assembly, string prefix) =>
        assembly.GetManifestResourceNames().Where(name => name.StartsWith(prefix, StringComparison.Ordinal)).Order(StringComparer.Ordinal);

    // A checkout may turn the line endings of those not marked otherwise into CRLF.
    private static string ReadResource(Assembly assembly, string name)
    {
        using StreamReader reader = new(assembly.GetManifestResourceStream(name)!, Encoding.UTF8);
        return reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
    }
}
