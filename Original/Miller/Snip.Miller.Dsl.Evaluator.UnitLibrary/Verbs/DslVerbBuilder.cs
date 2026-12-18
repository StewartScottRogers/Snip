using System.Text;
using Snip.Miller.Dsl.Evaluator.Compilation;
using Snip.Miller.Dsl.Evaluator.Runtime;

namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>
/// Builds <c>put</c>'s or <c>filter</c>'s program and transformer from its settings, as mlr 6.24.0's
/// <c>NewTransformerPut</c> does: each DSL string is parsed, printed as <c>-E</c>, <c>-p</c>, <c>-d</c>
/// and <c>-D</c> ask, and compiled; then <c>--explain</c> and <c>-X</c> end the run, and the
/// <c>-s</c> presets are set.
/// </summary>
/// <param name="environment">The seams.</param>
/// <param name="verb">The verb's name, <c>put</c> or <c>filter</c>.</param>
/// <param name="settings">The flags' settings.</param>
internal sealed class DslVerbBuilder(DslVerbEnvironment environment, string verb, DslVerbSettings settings)
{
    private readonly StringBuilder output = new();

    private DslProgramKind Kind => verb == "filter" ? DslProgramKind.Filter : DslProgramKind.Put;

    /// <summary>Builds the program and the transformer.</summary>
    /// <param name="end">The index after the verb's arguments.</param>
    /// <returns>The answer.</returns>
    public DslVerbParse Build(int end)
    {
        DslCompiler compiler = new(environment, this.Kind) { WriterFlags = settings.WriterFlags };
        try
        {
            foreach (string dslString in settings.DslStrings)
            {
                this.Ingest(compiler, dslString);
            }

            compiler.Resolve();
        }
        catch (DslParseException exception)
        {
            return this.Fail(exception.Message, DslParseException.CannotParseLine + "\n");
        }
        catch (MillerDslException exception)
        {
            return this.Fail(exception.StandardErrorText, string.Empty);
        }

        return this.Finish(end, compiler.Program);
    }

    private static string StripSingleQuotes(string dslString) =>
        dslString.Length >= 2 && dslString[0] == '\'' && dslString[^1] == '\'' ? dslString[1..^1] : dslString;

    private void Ingest(DslCompiler compiler, string dslString)
    {
        DslNode root = DslParser.Parse(StripSingleQuotes(dslString));
        if (settings.EchoDslString)
        {
            this.output.Append("DSL EXPRESSION:\n").Append(dslString).Append("\n\n");
        }

        if (settings.PrintTree)
        {
            this.output.Append("AST:\n").Append(DslSyntaxTreePrinter.Print(root)).Append('\n');
        }

        if (settings.PrintParexMultiLine)
        {
            this.output.Append(DslParexPrinter.MultiLine(root)).Append('\n');
        }

        if (settings.PrintParexOneLine)
        {
            this.output.Append(DslParexPrinter.OneLine(root)).Append('\n');
        }

        compiler.Ingest(root);
    }

    /// <summary>Ends a build that failed: <c>-X</c> without <c>--explain</c> still exits 0, as in mlr 6.24.0, with only what was already printed.</summary>
    /// <param name="errorText">The error.</param>
    /// <param name="printedBeforeExit">What Miller had already written on standard error when <c>-X</c> ends the run.</param>
    /// <returns>The answer.</returns>
    private DslVerbParse Fail(string errorText, string printedBeforeExit) =>
        settings.ExitAfterParse && !settings.Explain
            ? DslVerbParse.Exited(this.output.ToString(), printedBeforeExit)
            : DslVerbParse.Failed(this.output.ToString(), errorText);

    private DslVerbParse Finish(int end, DslProgram program)
    {
        if (settings.Explain)
        {
            this.output.Append("mlr ").Append(verb).Append(": DSL expression is valid.\n");
            return DslVerbParse.Exited(this.output.ToString(), string.Empty);
        }

        if (settings.ExitAfterParse)
        {
            return DslVerbParse.Exited(this.output.ToString(), string.Empty);
        }

        DslState state = new(environment);
        foreach (string preset in settings.Presets)
        {
            int equals = preset.IndexOf('=', StringComparison.Ordinal);
            if (equals < 0)
            {
                return DslVerbParse.Failed(this.output.ToString(), $"mlr: missing \"=\" in preset expression \"{preset}\"\n");
            }

            state.Oosvars.Put(preset[..equals], MillerValue.InferFromText(preset[(equals + 1)..]));
        }

        DslTransformer transformer = new(program, state, this.Kind, settings.InvertFilter, settings.SuppressRecords);
        return DslVerbParse.Parsed(end, transformer, this.output.ToString());
    }
}
