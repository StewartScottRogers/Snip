using System.Text.RegularExpressions;
using Snip.Bat.Syntax.Definitions;

namespace Snip.Bat.Syntax.Highlighting;

/// <summary>A match pattern with its operation and <c>with_prototype</c> linked, as syntect's linked <c>MatchPattern</c>.</summary>
internal sealed class LinkedPattern(
    SyntaxRegex regex,
    IReadOnlyList<string> scope,
    IReadOnlyDictionary<int, IReadOnlyList<string>> captures,
    LinkedOperation operation,
    LinkedContext? withPrototype) : ILinkedContextEntry
{
    /// <summary>Gets the pattern's regular expression.</summary>
    public SyntaxRegex Regex { get; } = regex;

    /// <summary>Gets the scopes given to the whole match.</summary>
    public IReadOnlyList<string> Scope { get; } = scope;

    /// <summary>Gets the scopes given to each capture group.</summary>
    public IReadOnlyDictionary<int, IReadOnlyList<string>> Captures { get; } = captures;

    /// <summary>Gets what the match does to the context stack.</summary>
    public LinkedOperation Operation { get; } = operation;

    /// <summary>Gets the context whose patterns apply over every context pushed above the match, if any.</summary>
    public LinkedContext? WithPrototype { get; } = withPrototype;

    /// <summary>Gets a value indicating whether the pattern refers back to the captures of the match that pushed its context. As in
    /// syntect only a pop does: a back-reference in any other pattern names a group of the pattern itself.</summary>
    public bool HasBackreferences { get; } = operation.Kind == LinkedOperationKind.Pop && BackreferenceSyntax.IsMatch(regex.Source);

    private static Regex BackreferenceSyntax { get; } = new(@"\\\d", RegexOptions.CultureInvariant);
}
