using System.Text;
using Snip.Miller.Dsl.Evaluator.Compilation;
using Snip.Miller.Dsl.Evaluator.Runtime;

namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>
/// Builds <c>put</c>'s or <c>filter</c>'s program and transformer from its settings, as mlr 6.24.0's
/// <c>NewTransformerPut</c> does: each DSL string is parsed, printed as <c>-E</c>, <c>-p</c>, <c>-d</c>
/// and <c>-D</c> ask, checked, warned about as <c>-w</c> and <c>-W</c> ask, and compiled; then
/// <c>--explain</c>, fatal warnings and <c>-X</c> end the run, in that order, and the <c>-s</c>
/// presets are set.
/// </summary>
/// <param name="environment">The seams.</param>
/// <param name="verb">The verb's name, <c>put</c> or <c>filter</c>.</param>
/// <param name="settings">The flags' settings.</param>
internal sealed class DslVerbBuilder(DslVerbEnvironment environment, string verb, DslVerbSettings settings)
{
    private readonly StringBuilder output = new();
    private readonly StringBuilder warnings = new();

    /// <summary>
    /// Whether the last DSL string that got as far as its checks had warnings. As in Go's <c>Build</c>,
    /// only that string counts for <c>-W</c>: a later string's checks reset it, a parse error does not.
    /// </summary>
    private bool hadWarnings;

    private bool WarningsEndTheRun => settings.WarningsAreFatal && this.hadWarnings;

    private DslProgramKind Kind => verb == "filter" ? DslProgramKind.Filter : DslProgramKind.Put;

    /// <summary>Builds the program and the transformer.</summary>
    /// <param name="end">The index after the verb's arguments.</param>
    /// <returns>The answer.</returns>
    public DslVerbParse Build(int end)
    {
        DslCompiler compiler = new(environment, this.Kind) { WriterFlags = settings.WriterFlags };
        DslBuildFailure failure = DslBuildFailure.None;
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
            failure = new DslBuildFailure(exception.Message, DslParseException.CannotParseLine + "\n");
        }
        catch (DslValidationException exception)
        {
            failure = new DslBuildFailure(exception.Message, string.Empty);
        }
        catch (MillerDslException exception)
        {
            failure = new DslBuildFailure(exception.StandardErrorText, string.Empty);
        }
        catch (DslNestingTooDeepException exception)
        {
            failure = new DslBuildFailure(exception.Message, exception.Message);
        }
        catch (DslInternalCodingErrorException exception)
        {
            return DslVerbParse.Failed(this.output.ToString(), this.warnings.ToString() + exception.StandardErrorText);
        }

        return this.Conclude(end, compiler.Program, failure);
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

        this.hadWarnings = false;
        compiler.Ingest(root, () => this.hadWarnings = settings.DoWarnings && !DslLocalVariableWarnings.Check(root, this.warnings));
    }

    /// <summary>
    /// Ends the build as Go's <c>NewTransformerPut</c> does after <c>Build</c>: <c>--explain</c> first,
    /// then <c>-W</c> with warnings (exit 1 even past a failure), then <c>-X</c> (exit 0, even past a
    /// failure, with only what was already printed), then the failure itself.
    /// </summary>
    private DslVerbParse Conclude(int end, DslProgram program, DslBuildFailure failure)
    {
        if (settings.Explain)
        {
            return this.Explain(failure);
        }

        string printedBeforeExit = this.warnings.ToString() + failure.PrintedBeforeExit;
        if (this.WarningsEndTheRun)
        {
            return DslVerbParse.Failed(this.output.ToString() + "mlr: Exiting due to warnings treated as fatal.\n", printedBeforeExit);
        }

        if (settings.ExitAfterParse)
        {
            return DslVerbParse.Exited(this.output.ToString(), printedBeforeExit);
        }

        return ReferenceEquals(failure, DslBuildFailure.None) ? this.Finish(end, program) : this.Fail(failure);
    }

    private DslVerbParse Explain(DslBuildFailure failure)
    {
        if (!ReferenceEquals(failure, DslBuildFailure.None))
        {
            return this.Fail(failure);
        }

        if (this.WarningsEndTheRun)
        {
            return DslVerbParse.Failed(this.output.ToString(), this.warnings.ToString() + $"mlr {verb}: DSL expression has warnings treated as fatal.\n");
        }

        this.output.Append("mlr ").Append(verb).Append(": DSL expression is valid.\n");
        return DslVerbParse.Exited(this.output.ToString(), this.warnings.ToString());
    }

    private DslVerbParse Fail(DslBuildFailure failure) =>
        DslVerbParse.Failed(this.output.ToString(), this.warnings.ToString() + failure.ErrorText);

    private DslVerbParse Finish(int end, DslProgram program)
    {
        DslState state = new(environment) { StrictMode = settings.StrictMode };
        foreach (string preset in settings.Presets)
        {
            int equals = preset.IndexOf('=', StringComparison.Ordinal);
            if (equals < 0)
            {
                return DslVerbParse.Failed(this.output.ToString(), this.warnings.ToString() + $"mlr: missing \"=\" in preset expression \"{preset}\"\n");
            }

            state.Oosvars.Put(preset[..equals], environment.FunctionContext.InferType(preset[(equals + 1)..]));
        }

        DslTransformer transformer = new(program, state, this.Kind, settings.InvertFilter, settings.SuppressRecords);
        return DslVerbParse.Parsed(end, transformer, this.output.ToString(), this.warnings.ToString());
    }

    /// <summary>A build that failed.</summary>
    /// <param name="ErrorText">The error, as mlr writes it on standard error.</param>
    /// <param name="PrintedBeforeExit">What mlr had already written on standard error when <c>-X</c> or fatal warnings end the run.</param>
    private sealed record DslBuildFailure(string ErrorText, string PrintedBeforeExit)
    {
        /// <summary>No failure: the build went through.</summary>
        public static readonly DslBuildFailure None = new(string.Empty, string.Empty);
    }
}
