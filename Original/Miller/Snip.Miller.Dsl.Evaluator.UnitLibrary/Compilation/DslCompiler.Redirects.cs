using System.Text;
using Snip.Miller.Dsl.Evaluator.Runtime;

namespace Snip.Miller.Dsl.Evaluator.Compilation;

/// <summary>
/// The redirected output statements (mlr 6.24.0's <c>print.go</c>, <c>dump.go</c>, <c>tee.go</c>) and
/// the redirects <c>&gt;</c>, <c>&gt;&gt;</c> and <c>|</c> every output statement takes. Each redirected
/// statement has its own output handlers, closed at end of stream in the order they were compiled.
/// </summary>
internal sealed partial class DslCompiler
{
    private static readonly Dictionary<string, DslRedirectKind> RedirectKinds = new(StringComparer.Ordinal)
    {
        ["RedirectWrite"] = DslRedirectKind.Write,
        ["RedirectAppend"] = DslRedirectKind.Append,
        ["RedirectPipe"] = DslRedirectKind.Pipe,
    };

    private static readonly Dictionary<string, Action<DslState, string>> StandardTextDestinations = new(StringComparer.Ordinal)
    {
        ["RedirectTargetStdout"] = WriteStandardOutput,
        ["RedirectTargetStderr"] = WriteStandardError,
    };

    private static readonly Dictionary<string, (DslRedirectKind Kind, string Name)> StandardRecordTargets = new(StringComparer.Ordinal)
    {
        ["RedirectTargetStdout"] = (DslRedirectKind.StandardOutput, "(stdout)"),
        ["RedirectTargetStderr"] = (DslRedirectKind.StandardError, "(stderr)"),
    };

    private MillerFunction? flattenFunction;

    /// <summary>Gets the main flags <c>put</c> or <c>filter</c> took for its redirected records (<c>put --ojson</c>).</summary>
    public IReadOnlyList<string> WriterFlags { get; init; } = [];

    private static bool IsRedirector(DslNode node) => RedirectKinds.ContainsKey(node.NodeType);

    // print and dump: a redirector first, then its arguments in one node; or the arguments alone.
    private static (DslNode? Redirector, IReadOnlyList<DslNode> Arguments) SplitRedirector(DslNode node)
    {
        if (node.Children.Count == 0 || !IsRedirector(node.Children[0]))
        {
            return (null, node.Children);
        }

        return (node.Children[0], node.Children.Count > 1 ? node.Children[1].Children : []);
    }

    private static void WriteStandardOutput(DslState state, string text) => state.Environment.TextOutput.WriteStandardOutput(text);

    private static void WriteStandardError(DslState state, string text) => state.Environment.TextOutput.WriteStandardError(text);

    private DslExecutable CompilePrint(DslNode node, string terminator, bool toStandardError)
    {
        (DslNode? redirector, IReadOnlyList<DslNode> expressions) = SplitRedirector(node);
        Action<DslState, string> write = this.CompileTextDestination(redirector, toStandardError);
        DslEvaluable[] arguments = [.. expressions.Select(this.CompileExpression)];
        return state =>
        {
            write(state, string.Join(' ', arguments.Select(argument => state.Text.ForPrint(argument(state)))) + terminator);
            return null;
        };
    }

    // dump and edump: each value that is not absent on its own line; with no values, every out-of-stream variable.
    private DslExecutable CompileDump(DslNode node, bool toStandardError)
    {
        (DslNode? redirector, IReadOnlyList<DslNode> expressions) = SplitRedirector(node);
        Action<DslState, string> write = this.CompileTextDestination(redirector, toStandardError);
        DslEvaluable[] values = expressions.Count == 0 ? [AllOosvars] : [.. expressions.Select(this.CompileExpression)];
        return state =>
        {
            StringBuilder text = new();
            foreach (MillerValue value in values.Select(evaluable => evaluable(state)).Where(value => value.Kind != MillerValueKind.Absent))
            {
                string line = state.Text.Of(value);
                text.Append(line);
                if (!line.EndsWith('\n'))
                {
                    text.Append('\n');
                }
            }

            write(state, text.ToString());
            return null;
        };
    }

    private DslExecutable CompileTee(DslNode node)
    {
        DslRedirect redirect = this.CompileRecordRedirect(node.Children[0]);
        DslEvaluable record = this.CompileExpression(node.Children[1]);
        return state =>
        {
            MillerValue value = record(state);
            if (value.Kind != MillerValueKind.Map)
            {
                throw new DslRuntimeException($"tee-evaluation yielded {value.TypeName}, not map");
            }

            redirect.WriteRecord(state, value.MapValue.Copy(), flatten: null);
            return null;
        };
    }

    // An emit whose records go to its redirect in place of the record stream; emit and emitp flatten them, emitf does not.
    private DslExecutable Redirected(DslExecutable emit, DslNode redirector, bool flattens)
    {
        DslRedirect redirect = this.CompileRecordRedirect(redirector);
        Func<MillerMap, string, MillerMap>? flatten = flattens ? this.Flatten : null;
        return state =>
        {
            IRecordSink? recordStream = state.RecordSink;
            state.RecordSink = new DslRedirectedRecordSink(record => redirect.WriteRecord(state, record, flatten));
            try
            {
                return emit(state);
            }
            finally
            {
                state.RecordSink = recordStream;
            }
        };
    }

    private MillerMap Flatten(MillerMap record, string separator)
    {
        this.flattenFunction ??= this.environment.Functions.Resolve("flatten", 2).Implementation!;
        MillerFunctionCall call = new("flatten", [MillerValue.FromMap(record), MillerValue.FromString(separator)], this.environment.FunctionContext);
        return this.flattenFunction(call).MapValue;
    }

    // print and dump: stdout goes down the record stream and stderr out at once, as with no redirect.
    private Action<DslState, string> CompileTextDestination(DslNode? redirector, bool toStandardError)
    {
        if (redirector is null)
        {
            return toStandardError ? WriteStandardError : WriteStandardOutput;
        }

        DslNode target = redirector.Children[0];
        return StandardTextDestinations.TryGetValue(target.NodeType, out Action<DslState, string>? write)
            ? write
            : this.CompileRedirect(RedirectKinds[redirector.NodeType], target).WriteText;
    }

    // tee and emit: stdout and stderr too go through a handler, which writes when the stream ends.
    private DslRedirect CompileRecordRedirect(DslNode redirector)
    {
        DslNode target = redirector.Children[0];
        return StandardRecordTargets.TryGetValue(target.NodeType, out (DslRedirectKind Kind, string Name) stream)
            ? this.NewRedirect(stream.Kind, _ => MillerValue.FromString(stream.Name))
            : this.CompileRedirect(RedirectKinds[redirector.NodeType], target);
    }

    private DslRedirect CompileRedirect(DslRedirectKind kind, DslNode target) =>
        this.NewRedirect(kind, this.CompileExpression(target.Children[0]));

    private DslRedirect NewRedirect(DslRedirectKind kind, DslEvaluable target)
    {
        DslOutputHandlerManager manager = new(kind, this.environment, this.WriterFlags);
        this.Program.OutputHandlerManagers.Add(manager);
        return new DslRedirect(manager, target);
    }
}
