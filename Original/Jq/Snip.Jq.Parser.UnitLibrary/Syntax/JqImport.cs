namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>import "path" as name;</c>, <c>import "path" as $name;</c> or <c>include "path";</c>, each with optional metadata.
/// </summary>
/// <param name="Path">The module's path.</param>
/// <param name="Alias">The name after <c>as</c>, without any <c>$</c>; <see langword="null"/> for <c>include</c>.</param>
/// <param name="IsData">Whether the alias was written <c>$name</c>, which imports a JSON data file.</param>
/// <param name="Metadata">The constant object after the path, or <see langword="null"/>.</param>
public sealed record JqImport(string Path, string? Alias, bool IsData, JqNode? Metadata)
{
    /// <inheritdoc/>
    public override string ToString()
    {
        string head = Alias is null ? "include" : "import";
        string alias = Alias is null ? string.Empty : " " + (IsData ? "$" : string.Empty) + Alias;
        string metadata = Metadata is null ? string.Empty : $" {Metadata}";
        return $"({head} \"{Path}\"{alias}{metadata})";
    }
}
