using System.Text;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Modules;
using Snip.Jq.Json.Values;
using Snip.Jq.Parser;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// The outcome of compiling a jq program: a program ready to run, or the compile errors jq reports with exit 3.
/// </summary>
public sealed class JqCompilation
{
    private readonly string source;
    private readonly JqProgram? program;
    private readonly JqBuiltinCatalogue catalogue;
    private readonly IReadOnlyList<JqFunctionDefinition> prelude;
    private readonly IReadOnlyList<JqSyntaxError> programErrors;
    private readonly JqModuleLink modules;

    internal JqCompilation(string source, JqProgram? program, IReadOnlyList<JqSyntaxError> errors, JqBuiltinCatalogue catalogue, IReadOnlyList<JqFunctionDefinition> prelude)
        : this(source, program, errors, catalogue, prelude, JqModuleLink.Empty)
    {
    }

    internal JqCompilation(string source, JqProgram? program, IReadOnlyList<JqSyntaxError> errors, JqBuiltinCatalogue catalogue, IReadOnlyList<JqFunctionDefinition> prelude, JqModuleLink modules)
    {
        this.prelude = prelude;
        this.source = source;
        this.program = program;
        this.catalogue = catalogue;
        this.modules = modules;
        programErrors = errors;
        Errors = [.. modules.Errors.Select(error => error.Error), .. errors];
    }

    /// <summary>Gets the compile errors, in program order; empty when the program compiled.</summary>
    public IReadOnlyList<JqSyntaxError> Errors { get; }

    /// <summary>Gets a value indicating whether the program compiled and can run.</summary>
    public bool Succeeded => Errors.Count == 0;

    /// <summary>
    /// Renders the compile errors as jq writes them to stderr: each error with its program line and caret, then
    /// <c>jq: 1 compile error</c> or <c>jq: N compile errors</c>.
    /// </summary>
    /// <param name="newline">The line ending to write: CR LF for jq's Windows build, LF elsewhere.</param>
    /// <returns>The text, empty when the program compiled.</returns>
    public string RenderErrors(string newline)
    {
        ArgumentNullException.ThrowIfNull(newline);
        if (Succeeded)
        {
            return string.Empty;
        }

        byte[] bytes = Encoding.UTF8.GetBytes(source);
        StringBuilder text = new();
        foreach (JqModuleError error in modules.Errors)
        {
            text.Append(error.Render(newline));
        }

        foreach (JqSyntaxError error in programErrors)
        {
            text.Append(JqErrorRenderer.Render(bytes, error, newline));
        }

        int count = modules.ErrorCount + programErrors.Count;
        string noun = count == 1 ? "error" : "errors";
        return text.Append($"jq: {count} compile {noun}{newline}").ToString();
    }

    /// <summary>
    /// Runs the program on one input.
    /// </summary>
    /// <param name="input">The input, the program's <c>.</c>.</param>
    /// <param name="context">The host's remaining inputs, environment and global variable values.</param>
    /// <returns>The program's outputs, produced lazily; enumerating raises <see cref="JqError"/> for an uncaught jq error.</returns>
    public IEnumerable<JqValue> Run(JqValue input, JqRunContext context)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(context);
        if (!Succeeded)
        {
            throw new InvalidOperationException("The program did not compile.");
        }

        JqScope scope = prelude.Concat(modules.Definitions).Concat(program!.Definitions).Aggregate(modules.Seed(JqScope.Empty), (inner, definition) => JqInterpreter.Define(definition, inner));
        JqInterpreter interpreter = new(catalogue, context);
        return program.Body is null ? [input] : interpreter.Evaluate(program.Body, input, scope);
    }
}
