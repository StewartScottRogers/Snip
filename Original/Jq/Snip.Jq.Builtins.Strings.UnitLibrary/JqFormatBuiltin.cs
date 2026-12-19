using Snip.Jq.Builtins.Strings.Formats;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings;

/// <summary>
/// jq's <c>format(name)</c> (<c>f_format</c>), behind <c>@text</c>, <c>@json</c>, <c>@csv</c>, <c>@tsv</c>,
/// <c>@html</c>, <c>@uri</c>, <c>@urid</c>, <c>@sh</c>, <c>@base64</c> and <c>@base64d</c>. jq-1.8.2 has no
/// <c>@base32</c> or <c>@base32d</c>: they are not valid formats, as in the pinned binary.
/// </summary>
internal sealed class JqFormatBuiltin : IJqBuiltin
{
    private static readonly Dictionary<string, Func<JqValue, JqValue>> Formats = new(StringComparer.Ordinal)
    {
        ["json"] = input => new JqString(JqTypeErrorText.ToJson(input)),
        ["text"] = input => new JqString(JqTypeErrorText.ToText(input)),
        ["csv"] = JqDelimitedFormat.Csv,
        ["tsv"] = JqDelimitedFormat.Tsv,
        ["html"] = JqHtmlFormat.Format,
        ["uri"] = JqUriFormat.Encode,
        ["urid"] = JqUriFormat.Decode,
        ["sh"] = JqShellFormat.Format,
        ["base64"] = JqBase64Format.Encode,
        ["base64d"] = JqBase64Format.Decode,
    };

    /// <inheritdoc/>
    public string Name => "format";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        string name = arguments[0] is JqString format ? format.Value : throw JqTypeErrorText.For(arguments[0], "is not a valid format");
        return Formats.TryGetValue(name, out Func<JqValue, JqValue>? apply) ? apply(input) : throw new JqError($"{name} is not a valid format");
    }
}
