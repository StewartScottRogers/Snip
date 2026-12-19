using System.Text;
using Snip.Jq.Json.Reading;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Modules;

/// <summary>
/// Loads a file as jq-1.8.2's <c>jv_load_file</c> does: raw, as one string, or as JSON, every value it holds in one
/// array; a file that cannot be opened or parsed gives the message jq reports.
/// </summary>
internal static class JqModuleData
{
    /// <summary>Loads a file's content.</summary>
    /// <param name="path">The file's path, for the message when it cannot be opened.</param>
    /// <param name="content">What was read.</param>
    /// <param name="raw">Whether to load it as one string.</param>
    /// <param name="failure">Why it could not be loaded, when it could not.</param>
    /// <returns>The value, or <see langword="null"/> when it could not be loaded.</returns>
    public static JqValue? Load(string path, JqModuleFileContent content, bool raw, out string? failure)
    {
        if (content.Bytes is null)
        {
            failure = $"Could not open {path}: {content.OpenFailure}";
            return null;
        }

        failure = null;
        return raw ? new JqString(Encoding.UTF8.GetString(content.Bytes)) : Slurp(content.Bytes, ref failure);
    }

    private static JqArray? Slurp(byte[] bytes, ref string? failure)
    {
        JqJsonParser parser = new(JqParserOptions.None);
        parser.SetBuffer(bytes, isPartial: false);
        List<JqValue> values = [];
        for (JqReadResult result = parser.Next(); result.Outcome != JqReadOutcome.End; result = parser.Next())
        {
            if (result.Value is null)
            {
                failure = result.ErrorMessage;
                return null;
            }

            values.Add(result.Value);
        }

        return new JqArray(values);
    }
}
