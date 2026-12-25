using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// Registers jq-1.8.2's core C builtins (src/builtin.c's <c>function_list</c>, less the string, math, path, date and
/// module functions the Builtins libraries and the module task own) in a catalogue. <c>empty</c>, <c>error</c>,
/// <c>input</c>, <c>inputs</c>, <c>path</c>, <c>getpath</c>, <c>range/2</c> and <c>debug/1</c> are engine intrinsics
/// instead, since they yield other than one output per call.
/// </summary>
public static class JqCoreBuiltins
{
    private static readonly IJqBuiltin[] Operators =
    [
        new JqOperatorBuiltin("_plus", JqArithmetic.Add),
        new JqOperatorBuiltin("_minus", JqArithmetic.Subtract),
        new JqOperatorBuiltin("_multiply", JqArithmetic.Multiply),
        new JqOperatorBuiltin("_divide", JqArithmetic.Divide),
        new JqOperatorBuiltin("_mod", JqArithmetic.Modulo),
        new JqOperatorBuiltin("_equal", Equal),
        new JqOperatorBuiltin("_notequal", NotEqual),
        new JqOperatorBuiltin("_less", Less),
        new JqOperatorBuiltin("_lesseq", LessOrEqual),
        new JqOperatorBuiltin("_greater", Greater),
        new JqOperatorBuiltin("_greatereq", GreaterOrEqual),
    ];

    /// <summary>
    /// Adds the core builtins to a catalogue.
    /// </summary>
    /// <param name="catalogue">The catalogue to fill.</param>
    /// <param name="host">The process <c>env</c>, <c>input_filename</c>, <c>input_line_number</c>, <c>debug</c> and <c>stderr</c> reach.</param>
    public static void Register(JqBuiltinCatalogue catalogue, IJqProcessHost host)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(host);
        foreach (IJqBuiltin builtin in Builtins(host))
        {
            catalogue.Register(builtin);
        }
    }

    private static IEnumerable<IJqBuiltin> Builtins(IJqProcessHost host)
    {
        return
        [
            new JqLengthBuiltin(), new JqUtf8ByteLengthBuiltin(), new JqKeysBuiltin(), new JqKeysUnsortedBuiltin(),
            new JqTypeBuiltin(), new JqNotBuiltin(), new JqHasBuiltin(), new JqContainsBuiltin(),
            new JqToJsonBuiltin(), new JqFromJsonBuiltin(), new JqToStringBuiltin(), new JqToNumberBuiltin(),
            new JqToBooleanBuiltin(), new JqInfiniteBuiltin(), new JqNanBuiltin(), new JqIsInfiniteBuiltin(),
            new JqIsNanBuiltin(), new JqIsNormalBuiltin(), new JqSortBuiltin(), new JqSortByImplBuiltin(),
            new JqGroupByImplBuiltin(), new JqUniqueBuiltin(), new JqUniqueByImplBuiltin(), new JqBsearchBuiltin(),
            new JqMinBuiltin(), new JqMaxBuiltin(), new JqMinByImplBuiltin(), new JqMaxByImplBuiltin(),
            new JqImplodeBuiltin(), new JqExplodeBuiltin(), new JqHaltBuiltin(), new JqHaltErrorBuiltin(),
            new JqHaltErrorDefaultBuiltin(), new JqBuiltinsBuiltin(), new JqNegateBuiltin(), new JqEnvBuiltin(host),
            new JqDebugBuiltin(host), new JqStderrBuiltin(host), new JqInputFilenameBuiltin(host),
            new JqInputLineNumberBuiltin(host), new JqStrIndicesBuiltin(), .. Operators,
        ];
    }

    private static JqValue Equal(JqValue left, JqValue right, CancellationToken cancellation) => Boolean(JqValueOrder.Compare(left, right, cancellation) == 0);

    private static JqValue NotEqual(JqValue left, JqValue right, CancellationToken cancellation) => Boolean(JqValueOrder.Compare(left, right, cancellation) != 0);

    private static JqValue Less(JqValue left, JqValue right, CancellationToken cancellation) => Boolean(JqValueOrder.Compare(left, right, cancellation) < 0);

    private static JqValue LessOrEqual(JqValue left, JqValue right, CancellationToken cancellation) => Boolean(JqValueOrder.Compare(left, right, cancellation) <= 0);

    private static JqValue Greater(JqValue left, JqValue right, CancellationToken cancellation) => Boolean(JqValueOrder.Compare(left, right, cancellation) > 0);

    private static JqValue GreaterOrEqual(JqValue left, JqValue right, CancellationToken cancellation) => Boolean(JqValueOrder.Compare(left, right, cancellation) >= 0);

    private static JqValue Boolean(bool value) => value ? JqValue.True : JqValue.False;
}
