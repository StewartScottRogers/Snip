using Snip.GoRegex;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary>
/// <c>rename -r</c> and <c>-g</c>'s record transformer: for each regex in turn, each field name
/// it matches is replaced, at the first match with <c>\1</c> captures, or at every match with Go's
/// <c>$1</c> captures under <c>-g</c>.
/// </summary>
/// <param name="regexes">The regexes and their replacements, in order.</param>
/// <param name="global">Whether to replace every match (<c>-g</c>).</param>
internal sealed class RenameByRegexTransformer(IReadOnlyList<KeyValuePair<CompiledGoRegex, string>> regexes, bool global) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        foreach (KeyValuePair<CompiledGoRegex, string> regex in regexes)
        {
            foreach (string name in record.Names.ToList())
            {
                string newName = global ? MillerRegex.ReplaceAll(name, regex.Key, regex.Value) : MillerRegex.ReplaceFirst(name, regex.Key, regex.Value);
                if (newName != name)
                {
                    record.Rename(name, newName);
                }
            }
        }

        sink.Emit(record);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
