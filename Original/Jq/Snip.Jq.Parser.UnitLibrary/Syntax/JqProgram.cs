namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// A whole jq program: a module header, its imports, and either a main query or (a library) only function definitions.
/// </summary>
/// <param name="Metadata">The constant object after <c>module</c>, or <see langword="null"/>.</param>
/// <param name="Imports">The <c>import</c> and <c>include</c> directives, in order.</param>
/// <param name="Definitions">A library's function definitions, in order; empty when the program has a main query.</param>
/// <param name="Body">The main query, or <see langword="null"/> when the program only defines functions.</param>
public sealed record JqProgram(JqNode? Metadata, IReadOnlyList<JqImport> Imports, IReadOnlyList<JqFunctionDefinition> Definitions, JqNode? Body)
{
    /// <inheritdoc/>
    public override string ToString()
    {
        string metadata = Metadata is null ? string.Empty : $" (module {Metadata})";
        string imports = string.Concat(Imports.Select(import => $" {import}"));
        string definitions = string.Concat(Definitions.Select(definition => $" {definition}"));
        string body = Body is null ? string.Empty : $" {Body}";
        return $"(program{metadata}{imports}{definitions}{body})";
    }
}
