using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Modules;

/// <summary>
/// What linking a program's modules gave the compiler: the messages and error count when it failed (exit 3), or the
/// definitions and variables the program's directives put in sight and the compile errors each linked function reaches.
/// </summary>
internal sealed class JqModuleLink
{
    private readonly JqLinkedImports imports;
    private readonly IReadOnlyList<KeyValuePair<string, JqValue>> variables;

    /// <summary>Initializes a new instance of the <see cref="JqModuleLink"/> class.</summary>
    /// <param name="errors">The messages to write.</param>
    /// <param name="errorCount">The count <c>jq: N compile errors</c> gives, which jq does not always keep equal to the messages.</param>
    /// <param name="imports">The main program's resolved directives.</param>
    /// <param name="names">The names in sight after the prelude and the directives.</param>
    /// <param name="variables">The variables to bind before anything else, hidden seeds and the main program's data variables.</param>
    public JqModuleLink(IReadOnlyList<JqModuleError> errors, int errorCount, JqLinkedImports imports, JqNames names, IReadOnlyList<KeyValuePair<string, JqValue>> variables)
    {
        Errors = errors;
        ErrorCount = errorCount;
        this.imports = imports;
        Names = names;
        this.variables = variables;
    }

    /// <summary>Gets a link of a program with no directives.</summary>
    public static JqModuleLink Empty { get; } = new([], 0, new JqLinkedImports([]), JqNames.Empty, []);

    /// <summary>Gets the messages to write, in order.</summary>
    public IReadOnlyList<JqModuleError> Errors { get; }

    /// <summary>Gets the number of errors jq counts.</summary>
    public int ErrorCount { get; }

    /// <summary>Gets the names in sight of the main program before its own definitions.</summary>
    public JqNames Names { get; }

    /// <summary>Gets the definitions to bind after the prelude and before the main program's own.</summary>
    public IReadOnlyList<JqFunctionDefinition> Definitions => imports.Definitions;

    /// <summary>Gets the main program's data variables, without the <c>$</c>.</summary>
    public IReadOnlyList<string> VariableNames => imports.VariableNames;

    /// <summary>
    /// Gets this link with, as its errors, the compile errors of every linked definition the calls reach: jq-1.8.2 drops
    /// unreferenced library definitions before it reports their undefined names.
    /// </summary>
    /// <param name="calls">The <c>name/arity</c> of every call the main program makes.</param>
    /// <returns>The link.</returns>
    public JqModuleLink ReachedBy(IEnumerable<string> calls)
    {
        IReadOnlyList<JqModuleError> reached = JqModuleError.Union(calls.SelectMany(imports.ErrorsOf));
        return new JqModuleLink(reached, reached.Count, imports, Names, variables);
    }

    /// <summary>Gets a scope with the data variables bound.</summary>
    /// <param name="scope">The scope to bind them in.</param>
    /// <returns>The scope.</returns>
    public JqScope Seed(JqScope scope) => variables.Aggregate(scope, (inner, variable) => inner.WithVariable(variable.Key, variable.Value));
}
