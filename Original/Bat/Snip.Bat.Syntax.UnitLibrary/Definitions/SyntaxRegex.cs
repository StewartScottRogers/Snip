using System.Text.RegularExpressions;

namespace Snip.Bat.Syntax.Definitions;

/// <summary>A pattern from a syntax definition, written for Oniguruma (Ruby syntax) and compiled to a .NET
/// <see cref="System.Text.RegularExpressions.Regex"/> the first time it is used.</summary>
public sealed class SyntaxRegex
{
    private const string NeverMatches = "(?!)";

    private readonly Lazy<Regex> regex;

    /// <summary>Creates the pattern; nothing is translated or compiled until <see cref="Regex"/> is read.</summary>
    /// <param name="source">The Oniguruma pattern, variables already substituted.</param>
    public SyntaxRegex(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        Source = source;
        regex = new Lazy<Regex>(Compile);
    }

    /// <summary>The Oniguruma pattern, variables already substituted.</summary>
    public string Source { get; }

    /// <summary>The .NET pattern <see cref="Source"/> translates to, compiled on first use with
    /// <see cref="RegexOptions.Multiline"/>, since Oniguruma's <c>^</c> and <c>$</c> always match at line breaks. A pattern
    /// .NET cannot express (a <c>\g&lt;1&gt;</c> subexpression call) never matches, so the text it would mark keeps the
    /// scopes around it.</summary>
    public Regex Regex => regex.Value;

    private Regex Compile()
    {
        try
        {
            return new Regex(OnigurumaPatternTranslator.Translate(Source), RegexOptions.Multiline | RegexOptions.CultureInvariant);
        }
        catch (ArgumentException)
        {
            return new Regex(NeverMatches);
        }
    }

    /// <inheritdoc/>
    public override string ToString() => Source;
}
