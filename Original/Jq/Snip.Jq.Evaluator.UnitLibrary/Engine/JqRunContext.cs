using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// What the host gives a running program: its remaining inputs, <c>$ENV</c>, and the values of the global variables
/// it compiled the program with.
/// </summary>
public sealed record JqRunContext
{
    /// <summary>The <see cref="GeneratorLimit"/> unless another is given; ADR-0412 says how the figure was chosen.</summary>
    public const int DefaultGeneratorLimit = 5_000_000;

    /// <summary>Gets the inputs <c>input</c> and <c>inputs</c> read; none by default.</summary>
    public IJqInputSource Inputs { get; init; } = new JqNoInputs();

    /// <summary>Gets the object <c>$ENV</c> gives; empty by default.</summary>
    public JqObject Environment { get; init; } = new([]);

    /// <summary>Gets the values of the global variables, by name without the <c>$</c>; none by default.</summary>
    public IReadOnlyDictionary<string, JqValue> Variables { get; init; } = new Dictionary<string, JqValue>();

    /// <summary>
    /// Gets how deep a program may recurse, as the number of jq generators alive at once: one or more for each level of
    /// recursion that is not in tail position. One more raises <see cref="JqStackExhausted"/>.
    /// </summary>
    public int GeneratorLimit { get; init; } = DefaultGeneratorLimit;

    /// <summary>Gets the cancellation of the run. A cancelled run raises <see cref="OperationCanceledException"/>, which no jq program can catch.</summary>
    public CancellationToken Cancellation { get; init; }

    private sealed class JqNoInputs : IJqInputSource
    {
        public bool TryReadNext([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out JqValue? value)
        {
            value = null;
            return false;
        }
    }
}
