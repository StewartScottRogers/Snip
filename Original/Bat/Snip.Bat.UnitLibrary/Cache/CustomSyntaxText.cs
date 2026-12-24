using Snip.Bat.Syntax.Definitions;

namespace Snip.Bat.Cache;

/// <summary>Reads a syntax of the user's own.</summary>
internal static class CustomSyntaxText
{
    /// <summary>Reads the definition, and refuses one whose name or extensions could change what the terminal shows when they are listed.</summary>
    /// <param name="text">The <c>.sublime-syntax</c> text.</param>
    /// <param name="fallbackName">The name of a definition that gives none.</param>
    /// <returns>The definition.</returns>
    /// <exception cref="SyntaxDefinitionException">The definition is malformed or refused.</exception>
    public static SyntaxDefinition Load(string text, string fallbackName)
    {
        SyntaxDefinition syntax = SyntaxDefinitionLoader.Load(text, fallbackName);
        return syntax.FileExtensions.Append(syntax.Name).All(CustomAssets.IsPrintable)
            ? syntax
            : throw new SyntaxDefinitionException(1, "the name or a file extension holds a control character");
    }
}
