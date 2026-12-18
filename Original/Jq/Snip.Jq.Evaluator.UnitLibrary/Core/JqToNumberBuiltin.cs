using System.Text;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>tonumber</c>: a number as it is, or a string read as a JSON number literal (which keeps its digits, as
/// <c>"1.000"</c> gives <c>1.000</c>, and takes <c>nan</c> and <c>infinity</c>); anything else is an error.
/// </summary>
internal sealed class JqToNumberBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "tonumber";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        if (input is JqNumber)
        {
            return input;
        }

        JqNumber? number = null;
        bool parsed = input is JqString text && !text.Value.Contains('\0', StringComparison.Ordinal)
            && JqNumber.TryParseLiteral(Encoding.UTF8.GetBytes(text.Value), out number);
        return parsed ? number! : throw JqTypeErrors.For(input, "cannot be parsed as a number");
    }
}
