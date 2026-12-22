using Snip.Bat.Syntax.Highlighting;
using Snip.Bat.Syntax.Selection.Catalogue;
using Snip.Bat.Syntax.Selection.Mapping;

namespace Snip.Bat;

/// <summary>bat's syntaxes, loaded and linked once per process, each only when it is first needed.</summary>
internal static class BatSyntaxes
{
    private static readonly Lazy<SyntaxCatalogue> EmbeddedCatalogue = new(SyntaxCatalogue.LoadEmbedded);
    private static readonly Lazy<LinkedSyntaxSet> LinkedCatalogue = new(() => new LinkedSyntaxSet(Catalogue.Syntaxes));

    // Syntaxes bat's builtin rules name that Snip leaves out for want of a licence (ADR-0044).
    private static readonly string[] UnbundledSyntaxes = ["F#", "INI", "SSH Config"];

    /// <summary>bat's builtin mapping rules, where one that names a syntax Snip does not bundle maps to no syntax: a file it
    /// matches is then printed as Plain Text rather than refused for an unknown syntax.</summary>
    /// <param name="readVariable">Reads an environment variable, or <see langword="null"/> when it is not set.</param>
    /// <returns>The rules.</returns>
    public static IReadOnlyList<SyntaxMappingRule> BuiltinRules(Func<string, string?> readVariable) =>
        [.. BatBuiltinMappings.Common(readVariable).Select(rule => UnbundledSyntaxes.Contains(rule.SyntaxName)
            ? new SyntaxMappingRule(rule.Glob, SyntaxMappingTargetKind.MapToUnknown, null, caseSensitive: false)
            : rule)];

    /// <summary>Gets the syntaxes, for choosing one.</summary>
    public static SyntaxCatalogue Catalogue => EmbeddedCatalogue.Value;

    /// <summary>Gets the same syntaxes linked to each other, for highlighting.</summary>
    public static LinkedSyntaxSet Linked => LinkedCatalogue.Value;
}
