using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Modules;

/// <summary>
/// A jq module the linker has read, parsed, linked and resolved: its definitions, the directives it resolved, and the
/// functions it exports (its own definitions, never those it imports or includes, as jq-1.8.2 measures).
/// </summary>
/// <param name="definitions">The module's definitions, in order.</param>
/// <param name="imports">The module's own imports and includes.</param>
/// <param name="exports">The functions it exports.</param>
internal sealed class JqLoadedModule(IReadOnlyList<JqFunctionDefinition> definitions, JqLinkedImports imports, IReadOnlyList<JqModuleExport> exports)
{
    /// <summary>Gets the functions the module exports.</summary>
    public IReadOnlyList<JqModuleExport> Exports { get; } = exports;

    /// <summary>
    /// Gets a query that runs <paramref name="inner"/> where the module's own world is in sight: its data imports, the
    /// functions it imports and includes, and its definitions up to and including the one at <paramref name="index"/>.
    /// </summary>
    /// <param name="index">The last definition in sight.</param>
    /// <param name="inner">The query to run there.</param>
    /// <returns>The query.</returns>
    public JqNode Within(int index, JqNode inner)
    {
        JqNode node = inner;
        for (int position = index; position >= 0; position--)
        {
            node = new JqFunctionScope(definitions[position], node);
        }

        return imports.Around(node);
    }
}
