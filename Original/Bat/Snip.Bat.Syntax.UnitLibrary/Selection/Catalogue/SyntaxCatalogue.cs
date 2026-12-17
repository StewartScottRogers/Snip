using Snip.Bat.Syntax.Definitions;

namespace Snip.Bat.Syntax.Selection.Catalogue;

/// <summary>Every syntax bat can highlight with, in the order of bat's syntax set, with syntect's lookups by
/// extension and by token. As in syntect, a later syntax wins over an earlier one that claims the same extension.</summary>
public sealed class SyntaxCatalogue
{
    private const string PlainTextDefinition = """
        name: Plain Text
        file_extensions: [txt]
        scope: text.plain
        contexts:
          main: []
        """;

    /// <summary>Holds the given syntaxes in the given order.</summary>
    /// <param name="syntaxes">The syntaxes, earliest first.</param>
    public SyntaxCatalogue(IReadOnlyList<SyntaxDefinition> syntaxes)
    {
        ArgumentNullException.ThrowIfNull(syntaxes);
        Syntaxes = syntaxes;
    }

    /// <summary>The syntaxes, earliest first.</summary>
    public IReadOnlyList<SyntaxDefinition> Syntaxes { get; }

    /// <summary>Loads syntect's Plain Text syntax followed by every embedded syntax definition, as bat builds its set.</summary>
    /// <returns>The catalogue.</returns>
    /// <exception cref="SyntaxDefinitionException">An embedded definition is malformed.</exception>
    public static SyntaxCatalogue LoadEmbedded()
    {
        List<SyntaxDefinition> syntaxes = [LoadPlainText()];
        foreach (string resourceName in EmbeddedSyntaxResources.ListInBatOrder())
        {
            syntaxes.Add(SyntaxDefinitionLoader.Load(EmbeddedSyntaxResources.ReadText(resourceName), EmbeddedSyntaxResources.FileStem(resourceName)));
        }

        return new SyntaxCatalogue(syntaxes);
    }

    /// <summary>syntect's Plain Text syntax: scope <c>text.plain</c>, extension <c>txt</c>, a <c>main</c> context with no patterns.</summary>
    /// <returns>The definition.</returns>
    public static SyntaxDefinition LoadPlainText() => SyntaxDefinitionLoader.Load(PlainTextDefinition, "Plain Text");

    /// <summary>Finds the last syntax that claims an extension or file name, compared ignoring ASCII case (syntect's find_syntax_by_extension).</summary>
    /// <param name="extension">The extension, without its dot, or a whole file name.</param>
    /// <returns>The syntax, or <see langword="null"/> when none claims it.</returns>
    public SyntaxDefinition? FindByExtension(string extension)
    {
        ArgumentNullException.ThrowIfNull(extension);
        return Syntaxes.LastOrDefault(syntax => syntax.FileExtensions.Any(claimed => EqualsIgnoringAsciiCase(claimed, extension)));
    }

    /// <summary>Finds a syntax by extension, else the last whose name equals the token ignoring ASCII case (syntect's find_syntax_by_token).</summary>
    /// <param name="token">An extension or a syntax name.</param>
    /// <returns>The syntax, or <see langword="null"/> when none matches.</returns>
    public SyntaxDefinition? FindByToken(string token)
        => FindByExtension(token) ?? Syntaxes.LastOrDefault(syntax => EqualsIgnoringAsciiCase(syntax.Name, token));

    private static bool EqualsIgnoringAsciiCase(string left, string right)
        => left.Length == right.Length && left.Zip(right).All(pair => ToAsciiLower(pair.First) == ToAsciiLower(pair.Second));

    private static char ToAsciiLower(char character) => char.IsAsciiLetterUpper(character) ? (char)(character + ('a' - 'A')) : character;
}
