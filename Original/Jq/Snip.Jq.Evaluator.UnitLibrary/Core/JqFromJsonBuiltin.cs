using System.Text;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Reading;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>fromjson</c> (<c>jv_parse_sized</c>): a string read as exactly one JSON value; a parse error, no value
/// or a second value is an error ending <c>(while parsing '...')</c> with the text up to its first NUL.
/// </summary>
internal sealed class JqFromJsonBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "fromjson";

    /// <inheritdoc/>
    public override int Arity => 0;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation)
    {
        if (input is not JqString text)
        {
            throw JqTypeErrors.For(input, "only strings can be parsed");
        }

        JqJsonParser parser = new(JqParserOptions.None, cancellation);
        parser.SetBuffer(Encoding.UTF8.GetBytes(text.Value), isPartial: false);
        JqReadResult first = parser.Next();
        string? error = first.Value is null ? first.ErrorMessage ?? "Expected JSON value" : SecondValueError(parser.Next());
        return error is null ? first.Value! : throw new JqError($"{error} (while parsing '{text.Value.Split('\0')[0]}')");
    }

    private static string? SecondValueError(JqReadResult second)
    {
        return second.Value is not null ? "Unexpected extra JSON values" : second.ErrorMessage;
    }
}
