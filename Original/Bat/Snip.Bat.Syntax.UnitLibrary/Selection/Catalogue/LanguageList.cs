using System.Text;
using Snip.Bat.Syntax.Definitions;
using Snip.Bat.Syntax.Selection.Mapping;

namespace Snip.Bat.Syntax.Selection.Catalogue;

/// <summary>bat's <c>--list-languages</c> with standard output not a terminal (main.rs get_languages): one
/// <c>Name:ext,ext,...</c> line per syntax that is not hidden and claims an extension, sorted by upper-cased name.
/// An extension is listed only when <c>test.&lt;ext&gt;</c> would select the syntax itself (bat issue #1076), and the
/// globs of every mapping rule that maps to the syntax by name follow its extensions.</summary>
public static class LanguageList
{
    /// <summary>Writes the list.</summary>
    /// <param name="catalogue">The syntaxes, in bat's syntax set order.</param>
    /// <param name="rules">The syntax mapping rules, in bat's order.</param>
    /// <returns>The lines, each ending in <c>\n</c>.</returns>
    public static string Format(SyntaxCatalogue catalogue, IReadOnlyList<SyntaxMappingRule> rules)
    {
        StringBuilder list = new();
        foreach (ListedLanguage language in FindLanguages(catalogue, rules))
        {
            list.Append(language.Name).Append(':').AppendJoin(',', language.FilePatterns).Append('\n');
        }

        return list.ToString();
    }

    /// <summary>Finds the languages listed, in the order they are listed.</summary>
    /// <param name="catalogue">The syntaxes, in bat's syntax set order.</param>
    /// <param name="rules">The syntax mapping rules, in bat's order.</param>
    /// <returns>The languages.</returns>
    public static IReadOnlyList<ListedLanguage> FindLanguages(SyntaxCatalogue catalogue, IReadOnlyList<SyntaxMappingRule> rules)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(rules);
        return [.. catalogue.Syntaxes
            .Where(syntax => !syntax.Hidden && syntax.FileExtensions.Count > 0)
            .OrderBy(syntax => syntax.Name.ToUpperInvariant(), StringComparer.Ordinal)
            .Select(syntax => new ListedLanguage(syntax.Name, FindFilePatterns(syntax, catalogue, rules)))];
    }

    private static IReadOnlyList<string> FindFilePatterns(SyntaxDefinition syntax, SyntaxCatalogue catalogue, IReadOnlyList<SyntaxMappingRule> rules) =>
        [.. syntax.FileExtensions
            .Where(extension => SelectsItself(extension, syntax.Name, catalogue, rules))
            .Concat(rules.Where(rule => rule.Kind == SyntaxMappingTargetKind.MapTo && rule.SyntaxName == syntax.Name).Select(rule => rule.Glob))];

    private static bool SelectsItself(string extension, string name, SyntaxCatalogue catalogue, IReadOnlyList<SyntaxMappingRule> rules)
        => extension.StartsWith('.') || HasExtension(extension) || SelectNameForTestFile(extension, catalogue, rules) == name;

    private static bool HasExtension(string fileName)
    {
        string lastComponent = fileName[(fileName.LastIndexOf('/') + 1)..];
        return lastComponent.LastIndexOf('.') > 0;
    }

    // bat's get_syntax_for_path for the bare file name "test.<extension>": a mapping rule first, then the whole file
    // name as an extension, then (unless the rule unset the extension) the extension itself.
    private static string? SelectNameForTestFile(string extension, SyntaxCatalogue catalogue, IReadOnlyList<SyntaxMappingRule> rules)
    {
        string fileName = "test." + extension;
        SyntaxMappingRule? rule = rules.FirstOrDefault(candidate => candidate.Matches(fileName));
        return rule?.Kind switch
        {
            SyntaxMappingTargetKind.MapTo => catalogue.FindByToken(rule.SyntaxName!)?.Name,
            SyntaxMappingTargetKind.MapToUnknown => null,
            _ => SelectNameForFileName(fileName, extension, catalogue, extensionUnset: rule is not null),
        };
    }

    // The extension comes from a syntax in the catalogue, so looking it up always finds a syntax.
    private static string? SelectNameForFileName(string fileName, string extension, SyntaxCatalogue catalogue, bool extensionUnset)
    {
        string? byFileName = catalogue.FindByExtension(fileName)?.Name;
        return byFileName ?? (extensionUnset ? null : catalogue.FindByExtension(extension)!.Name);
    }
}
