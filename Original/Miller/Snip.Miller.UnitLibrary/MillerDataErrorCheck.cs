using System.Text;
using Snip.Miller.Records;

namespace Snip.Miller;

/// <summary>
/// mlr 6.24.0's <c>-x</c>, also asked for by <c>MLR_FAIL_ON_DATA_ERROR</c>: the writer stops the run at the first record with a field that
/// holds an error, whichever verb or statement put it there. An error inside a map that is written as one is not looked for, as in mlr (ADR-0374).
/// </summary>
internal static class MillerDataErrorCheck
{
    /// <summary>Gives the failure of a record that is about to be written.</summary>
    /// <param name="record">The record, as the writer gets it.</param>
    /// <param name="context">Where the record sits in the input.</param>
    /// <returns>The failure, which names every field that holds an error, or <see langword="null"/> when none does.</returns>
    public static MillerStopException? Find(MillerMap record, RecordContext context)
    {
        StringBuilder? message = null;
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            if (field.Value.Kind == MillerValueKind.Error)
            {
                message ??= new StringBuilder();
                message.Append(FormattableString.Invariant($"mlr: data error at NR={context.RecordNumber} FNR={context.FileRecordNumber} FILENAME={context.FileName}\n"));
                message.Append("mlr: field ").Append(field.Key).Append(field.Value.ErrorReason is string reason ? ": " + reason : string.Empty).Append('\n');
            }
        }

        return message is null ? null : new MillerStopException(message.Append("mlr: exiting due to data error\n").ToString()) { IsDataError = true };
    }
}
