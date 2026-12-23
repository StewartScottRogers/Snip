using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>builtin.jq's <c>def fromdateiso8601: strptime("%Y-%m-%dT%H:%M:%SZ")|mktime;</c>.</summary>
/// <param name="library">The C library whose <c>strptime</c> answers.</param>
internal sealed class JqFromdateIso8601Builtin(JqCLibrary library) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "fromdateiso8601";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => FromIso8601(library, input);

    /// <summary>Parses an ISO 8601 UTC time to seconds since the epoch.</summary>
    /// <param name="library">The C library that answers.</param>
    /// <param name="input">The text.</param>
    /// <returns>The seconds.</returns>
    public static JqValue FromIso8601(JqCLibrary library, JqValue input)
    {
        JqArray fields = JqStrptimeBuiltin.Parse(library, input, new JqString(JqTodateIso8601Builtin.Iso8601Format));
        JqTimeArray.TryRead(fields, out JqBrokenDownTime? time);
        return JqMktimeBuiltin.MakeTime(library, time!);
    }
}
