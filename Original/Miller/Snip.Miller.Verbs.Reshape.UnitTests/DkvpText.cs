using System.Text;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>Reads and writes the simple DKVP fixtures the tests use (no commas or equals signs in values), as mlr's default format does.</summary>
internal static class DkvpText
{
    /// <summary>Reads one record per line, each value inferred from its text.</summary>
    /// <param name="text">The lines.</param>
    /// <returns>The records.</returns>
    public static List<MillerMap> Read(string text)
    {
        List<MillerMap> records = [];
        foreach (string line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            MillerMap record = new();
            foreach (string field in line.Split(','))
            {
                int equals = field.IndexOf('=', StringComparison.Ordinal);
                record.Put(field[..equals], MillerValue.InferFromText(field[(equals + 1)..]));
            }

            records.Add(record);
        }

        return records;
    }

    /// <summary>Writes the records one per line, as <c>name=value</c> pairs.</summary>
    /// <param name="records">The records.</param>
    /// <returns>The lines, joined by newlines.</returns>
    public static string Write(IEnumerable<MillerMap> records) =>
        string.Join('\n', records.Select(record => string.Join(',', record.Select(field => field.Key + "=" + field.Value.OutputText))));

    /// <summary>Writes each field's type in place of its value, as <c>then put 'for (k,v in $*) { $[k] = typeof(v) }'</c> does.</summary>
    /// <param name="records">The records.</param>
    /// <returns>The lines, joined by newlines.</returns>
    public static string WriteTypes(IEnumerable<MillerMap> records)
    {
        StringBuilder text = new();
        foreach (MillerMap record in records)
        {
            text.Append(text.Length == 0 ? string.Empty : "\n");
            text.Append(string.Join(',', record.Select(field => field.Key + "=" + field.Value.TypeName)));
        }

        return text.ToString();
    }
}
