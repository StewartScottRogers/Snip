using Snip.Bat.Syntax.Definitions;
using Snip.Bat.Syntax.Selection.Catalogue;

namespace Snip.Bat.Syntax.Selection.Mapping;

/// <summary>Chooses the syntax for one input as bat's <c>HighlightingAssets::get_syntax</c> does: <c>-l</c> by
/// extension or name; else the path through the mapping rules, the whole file name and its extension, each also with
/// an ignored suffix stripped; else the first line; else <c>--fallback-syntax</c>.</summary>
/// <param name="catalogue">The syntaxes, in bat's syntax set order.</param>
/// <param name="mapping">The mapping rules and ignored suffixes.</param>
public sealed class SyntaxSelector(SyntaxCatalogue catalogue, SyntaxMapping mapping)
{
    private const char ByteOrderMark = '\uFEFF';

    // Each search that gives up takes seconds, so after this many no more first line patterns are tried.
    private const int MostSearchesGivenUp = 3;

    private readonly SyntaxCatalogue catalogue = catalogue ?? throw new ArgumentNullException(nameof(catalogue));
    private readonly SyntaxMapping mapping = mapping ?? throw new ArgumentNullException(nameof(mapping));

    /// <summary>Chooses the syntax.</summary>
    /// <param name="request">What bat knows about the input.</param>
    /// <returns>The syntax, or <see langword="null"/> when none is detected, for which bat highlights as Plain Text.</returns>
    /// <exception cref="SyntaxSelectionException">The <c>-l</c> value, a matching <c>--map-syntax</c> or builtin rule's
    /// syntax, or the <c>--fallback-syntax</c> value names no syntax: <c>unknown syntax: 'name'</c>.</exception>
    public SyntaxDefinition? Select(SyntaxSelectionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Language is not null)
        {
            return FindByTokenOrThrow(request.Language);
        }

        return SelectForPathOrResolved(request) ?? SelectForFirstLine(request.FirstLine) ?? SelectFallback(request.FallbackSyntax);
    }

    /// <summary>Chooses the syntax for a path alone (bat's get_syntax_for_path).</summary>
    /// <param name="path">The path, absolute as bat makes it.</param>
    /// <returns>The syntax, or <see langword="null"/> when the path selects none.</returns>
    /// <exception cref="SyntaxSelectionException">A matching rule names no syntax.</exception>
    public SyntaxDefinition? SelectForPath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        SyntaxMappingRule? rule = mapping.FindRule(path);
        return rule?.Kind switch
        {
            SyntaxMappingTargetKind.MapToUnknown => null,
            SyntaxMappingTargetKind.MapTo => FindByTokenOrThrow(rule.SyntaxName!),
            _ => SelectForFileNameOrExtension(path, extensionUnset: rule is not null),
        };
    }

    // The whole file name first; its extension only when no rule unset extensions for the path (MapExtensionToUnknown).
    private SyntaxDefinition? SelectForFileNameOrExtension(string path, bool extensionUnset)
    {
        string fileName = BatPath.FileName(BatPath.Normalize(path, mapping.BackslashSeparates)) ?? "";
        SyntaxDefinition? byFileName = SelectForFileName(fileName);
        return byFileName is not null || extensionUnset ? byFileName : SelectForFileExtension(fileName);
    }

    /// <summary>Chooses the syntax for a first line (syntect's find_syntax_by_first_line after bat strips a UTF-8
    /// byte order mark): the last syntax whose <c>first_line_match</c> is found in it.</summary>
    /// <param name="firstLine">The first line with its line ending, or <see langword="null"/>.</param>
    /// <returns>The syntax, or <see langword="null"/> when none matches.</returns>
    public SyntaxDefinition? SelectForFirstLine(string? firstLine)
    {
        if (firstLine is null)
        {
            return null;
        }

        string line = firstLine.StartsWith(ByteOrderMark) ? firstLine[1..] : firstLine;
        int searchesGivenUp = 0;
        return catalogue.Syntaxes.Reverse()
            .TakeWhile(_ => searchesGivenUp < MostSearchesGivenUp)
            .FirstOrDefault(syntax => syntax.FirstLineMatch is SyntaxRegex pattern && Finds(pattern, line, ref searchesGivenUp));
    }

    private static bool Finds(SyntaxRegex pattern, string line, ref int searchesGivenUp)
    {
        bool found = pattern.Search(line, 0, out bool gaveUp).Success;
        searchesGivenUp += gaveUp ? 1 : 0;
        return found;
    }

    private SyntaxDefinition? SelectForPathOrResolved(SyntaxSelectionRequest request)
    {
        if (request.Path is null)
        {
            return null;
        }

        SyntaxDefinition? byPath = SelectForPath(request.Path);
        bool retry = byPath is null && request.ResolvedPath is not null && request.ResolvedPath != request.Path;
        return retry ? SelectForPath(request.ResolvedPath!) : byPath;
    }

    private SyntaxDefinition? SelectFallback(string? fallbackSyntax)
        => fallbackSyntax is null ? null : FindByTokenOrThrow(fallbackSyntax);

    private SyntaxDefinition FindByTokenOrThrow(string token)
        => catalogue.FindByToken(token) ?? throw SyntaxSelectionException.UnknownSyntax(token);

    // The whole file name as an extension, then a dotfile's name without its dot, then the same with an ignored suffix stripped.
    private SyntaxDefinition? SelectForFileName(string fileName)
    {
        SyntaxDefinition? syntax = catalogue.FindByExtension(fileName) ?? SelectForHiddenFileName(fileName);
        return syntax is null && mapping.IgnoredSuffixes.TryStrip(fileName, out string stripped) ? SelectForFileName(stripped) : syntax;
    }

    private SyntaxDefinition? SelectForHiddenFileName(string fileName)
        => fileName.Length > 1 && fileName[0] == '.' ? catalogue.FindByExtension(fileName[1..]) : null;

    // An ignored suffix is stripped first, and what the rest selects is the answer even when it is none.
    private SyntaxDefinition? SelectForFileExtension(string fileName)
        => mapping.IgnoredSuffixes.TryStrip(fileName, out string stripped)
            ? SelectForFileExtension(stripped)
            : catalogue.FindByExtension(BatPath.Extension(fileName));
}
