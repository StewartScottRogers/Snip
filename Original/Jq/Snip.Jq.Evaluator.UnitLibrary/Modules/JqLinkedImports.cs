using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Modules;

/// <summary>
/// What a file's resolved directives put in sight: a definition per exported function (named <c>alias::name</c>,
/// or <c>name</c> for <c>include</c>) and the variables of its data imports (<c>$alias::alias</c> and <c>$alias</c>).
/// Each definition runs the module's function inside the module's own world, so a module sees only builtins, its own
/// imports and its own definitions.
/// </summary>
internal sealed class JqLinkedImports
{
    private readonly List<JqFunctionDefinition> definitions = [];
    private readonly Dictionary<string, IReadOnlyList<JqModuleError>> errors = new(StringComparer.Ordinal);
    private readonly List<(string Name, string Seed)> bindings = [];

    /// <summary>Initializes a new instance of the <see cref="JqLinkedImports"/> class.</summary>
    /// <param name="imports">The resolved directives, in program order.</param>
    public JqLinkedImports(IEnumerable<JqLinkedImport> imports)
    {
        foreach (JqLinkedImport import in imports)
        {
            if (import.Module is null)
            {
                bindings.Add(($"{import.Alias}::{import.Alias}", import.Seed!));
                bindings.Add((import.Alias!, import.Seed!));
            }
            else
            {
                AddModule(import.Alias, import.Module);
            }
        }
    }

    /// <summary>Gets the definitions, in the order they are bound, a later one shadowing an earlier one.</summary>
    public IReadOnlyList<JqFunctionDefinition> Definitions => definitions;

    /// <summary>Gets each data variable's name and the hidden variable its value is seeded in.</summary>
    public IReadOnlyList<(string Name, string Seed)> Bindings => bindings;

    /// <summary>Gets the names of the data variables, without the <c>$</c>.</summary>
    public IReadOnlyList<string> VariableNames => [.. bindings.Select(binding => binding.Name)];

    /// <summary>Gets names with the definitions' <c>name/arity</c> added.</summary>
    /// <param name="names">The names in sight before.</param>
    /// <returns>The names in sight after.</returns>
    public JqNames Names(JqNames names) => definitions.Aggregate(names, (inner, definition) => inner.With($"{definition.Name}/{definition.Parameters.Count}"));

    /// <summary>Gets the compile errors a call to a linked function reaches; none for any other call.</summary>
    /// <param name="signature">The call's <c>name/arity</c>.</param>
    /// <returns>The errors.</returns>
    public IReadOnlyList<JqModuleError> ErrorsOf(string signature) => errors.TryGetValue(signature, out IReadOnlyList<JqModuleError>? found) ? found : [];

    /// <summary>Gets a query that runs <paramref name="inner"/> with the data variables bound and the definitions in sight.</summary>
    /// <param name="inner">The query.</param>
    /// <returns>The wrapped query.</returns>
    public JqNode Around(JqNode inner)
    {
        JqNode defined = Enumerable.Reverse(definitions).Aggregate(inner, (node, definition) => new JqFunctionScope(definition, node));
        return Enumerable.Reverse(bindings).Aggregate(defined, (node, binding) => new JqBind(new JqVariable(binding.Seed, false), [new JqVariablePattern(binding.Name)], node));
    }

    private void AddModule(string? alias, JqLoadedModule module)
    {
        foreach (JqModuleExport export in module.Exports)
        {
            string name = alias is null ? export.Name : $"{alias}::{export.Name}";
            JqParameter[] parameters = [.. Enumerable.Range(0, export.Arity).Select(position => new JqParameter($"*{position}", false))];
            JqCall call = new(export.Name, [.. parameters.Select(parameter => new JqCall(parameter.Name, []))]);
            definitions.Add(new JqFunctionDefinition(name, parameters, module.Within(export.Index, call)));
            errors[$"{name}/{export.Arity}"] = export.Errors;
        }
    }
}
