using System.Text.RegularExpressions;
using Snip.Bat.Syntax.Definitions;
using Snip.Bat.Syntax.Selection.Catalogue;

namespace Snip.Bat.Syntax.Assets;

/// <summary>Checks that .NET accepts the translation of every pattern of every bundled syntax: one it refuses never matches,
/// so its text would silently lose its colours.</summary>
[TestClass]
public sealed class BundledPatternsTests
{
    [TestMethod]
    public void Translate_EveryBundledPattern_CompilesInNet()
    {
        string[] refused = [.. EmbeddedSyntaxResources.ListInBatOrder().AsParallel().SelectMany(RefusedPatterns)];

        Assert.IsEmpty(refused, string.Join('\n', refused));
    }

    private static List<string> RefusedPatterns(string resource)
    {
        SyntaxDefinition syntax = SyntaxDefinitionLoader.Load(EmbeddedSyntaxResources.ReadText(resource), EmbeddedSyntaxResources.FileStem(resource));
        HashSet<string> sources = [.. syntax.Contexts.Values.SelectMany(PatternsOf)];
        return [.. sources.Where(IsRefused).Select(source => resource + ": " + source)];
    }

    private static IEnumerable<string> PatternsOf(SyntaxContext context)
        => context.Patterns.OfType<MatchPattern>().SelectMany(PatternsOf);

    private static IEnumerable<string> PatternsOf(MatchPattern match)
    {
        IEnumerable<ContextReference> references = match.Operation switch
        {
            PushOperation push => push.Contexts,
            SetOperation set => set.Contexts,
            EmbedOperation embed => [embed.Context],
            _ => [],
        };
        string[] own = match.Operation is EmbedOperation { Escape: SyntaxRegex escape } ? [match.Regex.Source, escape.Source] : [match.Regex.Source];
        return own.Concat(references.OfType<InlineContextReference>().SelectMany(inline => PatternsOf(inline.Context)))
            .Concat(match.WithPrototype is null ? [] : PatternsOf(match.WithPrototype));
    }

    // A back-reference may name a group of the pattern that pushed the context; it is filled in before the pattern compiles.
    private static bool IsRefused(string source)
    {
        try
        {
            _ = new Regex(OnigurumaPatternTranslator.Translate(source), RegexOptions.Multiline | RegexOptions.CultureInvariant);
            return false;
        }
        catch (RegexParseException refusal)
        {
            return refusal.Error != RegexParseError.UndefinedNumberedReference;
        }
    }
}
