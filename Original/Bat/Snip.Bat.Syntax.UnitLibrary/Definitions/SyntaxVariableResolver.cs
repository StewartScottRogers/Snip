using System.Text.RegularExpressions;

namespace Snip.Bat.Syntax.Definitions;

/// <summary>Substitutes a definition's <c>variables</c> into a pattern: each <c>{{name}}</c> becomes the
/// variable's value, itself substituted first, as syntect does when it loads a pattern.</summary>
internal sealed class SyntaxVariableResolver(IReadOnlyDictionary<string, string> variables)
{
    private static readonly Regex VariableReference = new(@"\{\{([A-Za-z0-9_]+)\}\}", RegexOptions.CultureInvariant);

    /// <summary>Substitutes every variable in a pattern.</summary>
    /// <param name="pattern">The pattern as written.</param>
    /// <param name="line">The pattern's line, for errors.</param>
    /// <returns>The pattern with no <c>{{name}}</c> left.</returns>
    public string Resolve(string pattern, int line) => Resolve(pattern, line, []);

    private string Resolve(string pattern, int line, HashSet<string> resolving)
        => VariableReference.Replace(pattern, reference => ResolveVariable(reference.Groups[1].Value, line, resolving));

    private string ResolveVariable(string name, int line, HashSet<string> resolving)
    {
        if (!variables.TryGetValue(name, out string? value))
        {
            throw new SyntaxDefinitionException(line, $"the pattern uses the undefined variable '{name}'");
        }

        if (!resolving.Add(name))
        {
            throw new SyntaxDefinitionException(line, $"the variable '{name}' refers to itself");
        }

        string resolved = Resolve(value, line, resolving);
        resolving.Remove(name);
        return resolved;
    }
}
