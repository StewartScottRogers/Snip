using Snip.Miller.Dsl.Evaluator.Compilation;
using Snip.Miller.Dsl.Evaluator.Runtime;

namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>
/// Runs a compiled program over the record stream, as mlr 6.24.0's <c>TransformerPut.Transform</c>:
/// the <c>begin</c> blocks before the first record (or at the end when there is none), the main
/// statements for each record, which is then passed on or dropped by the filter condition, and the
/// <c>end</c> blocks at the end of the stream.
/// </summary>
/// <param name="program">The program.</param>
/// <param name="state">The program's state, presets already set.</param>
/// <param name="kind">Whether this is <c>put</c> or <c>filter</c>.</param>
/// <param name="invertFilter">Whether <c>-x</c> inverts the filter.</param>
/// <param name="suppressRecords">Whether <c>-q</c> keeps records out of the output.</param>
internal sealed class DslTransformer(DslProgram program, DslState state, DslProgramKind kind, bool invertFilter, bool suppressRecords) : IRecordTransformer
{
    private bool executedBeginBlocks;

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(sink);
        state.RecordSink = sink;
        bool passesOn = false;
        Run(() =>
        {
            if (!this.executedBeginBlocks)
            {
                state.Update(null, context);
                program.ExecuteBeginBlocks(state);
                this.executedBeginBlocks = true;
            }

            state.Update(record, context);
            program.ExecuteMainBlock(state);
            passesOn = !suppressRecords && this.Passes();
        });
        if (passesOn)
        {
            sink.Emit(record);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(sink);
        state.RecordSink = sink;
        Run(() =>
        {
            state.Update(null, context);
            if (!this.executedBeginBlocks)
            {
                program.ExecuteBeginBlocks(state);
                this.executedBeginBlocks = true;
            }

            program.ExecuteEndBlocks(state);
            program.CloseOutputHandlers();
        });
    }

    private static void Run(Action action)
    {
        try
        {
            action();
        }
        catch (DslRuntimeException exception)
        {
            throw exception.ToStop();
        }
        catch (DslNestingTooDeepException exception)
        {
            throw new MillerDslException(exception.Message, exception);
        }
    }

    private bool Passes()
    {
        MillerValue condition = state.FilterCondition;
        bool passes = condition.Kind == MillerValueKind.Boolean ? condition.BooleanValue : this.NonBooleanPasses(condition);
        return passes != invertFilter;
    }

    private bool NonBooleanPasses(MillerValue condition)
    {
        if (kind == DslProgramKind.Put)
        {
            return true;
        }

        return condition.Kind == MillerValueKind.Absent
            ? false
            : throw new DslRuntimeException($"filter expression did not evaluate to boolean: got {state.Text.Of(condition)} value {condition.TypeName}");
    }
}
