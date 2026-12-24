using System.Text.RegularExpressions;

namespace Snip.Bat.Syntax.Definitions;

/// <summary>Substitutes a definition's <c>variables</c> into a pattern: each <c>{{name}}</c> becomes the
/// variable's value, itself substituted first, as syntect does when it loads a pattern. A variable that is not defined
/// leaves nothing, as in syntect.</summary>
internal sealed class SyntaxVariableResolver(IReadOnlyDictionary<string, string> variables)
{
    private static readonly Regex VariableReference = new(@"\{\{([A-Za-z0-9_]+)\}\}", RegexOptions.CultureInvariant);

    // Each variable once, however often others repeat it.
    private readonly Dictionary<string, string> resolvedVariables = new(StringComparer.Ordinal);

    /// <summary>Substitutes every variable in a pattern.</summary>
    /// <param name="pattern">The pattern as written.</param>
    /// <param name="line">The pattern's line, for errors.</param>
    /// <returns>The pattern with no <c>{{name}}</c> left.</returns>
    /// <exception cref="SyntaxDefinitionException">A variable refers to itself, variables refer to each other too deeply, or the pattern grows too long.</exception>
    public string Resolve(string pattern, int line) => Resolve(pattern, line, []);

    private string Resolve(string pattern, int line, HashSet<string> resolving)
    {
        int length = pattern.Length;
        ThrowIfTooLong(length, line);
        return !pattern.Contains("{{", StringComparison.Ordinal) ? pattern : VariableReference.Replace(pattern, reference =>
        {
            string value = ResolveVariable(reference.Groups[1].Value, line, resolving);
            length += value.Length;
            ThrowIfTooLong(length, line);
            return value;
        });
    }

    private static void ThrowIfTooLong(int length, int line)
    {
        if (length > SyntaxDefinitionLimits.LongestPattern)
        {
            throw new SyntaxDefinitionException(line, $"the pattern is longer than {SyntaxDefinitionLimits.LongestPattern} characters");
        }
    }

    private string ResolveVariable(string name, int line, HashSet<string> resolving)
    {
        if (resolvedVariables.TryGetValue(name, out string? known))
        {
            return known;
        }

        if (!variables.TryGetValue(name, out string? value))
        {
            return string.Empty;
        }

        if (!resolving.Add(name))
        {
            throw new SyntaxDefinitionException(line, $"the variable '{name}' refers to itself");
        }

        if (resolving.Count > SyntaxDefinitionLimits.DeepestVariable)
        {
            throw new SyntaxDefinitionException(line, "the variables refer to each other too deeply");
        }

        string resolved = Resolve(value, line, resolving);
        resolving.Remove(name);
        resolvedVariables[name] = resolved;
        return resolved;
    }
}
