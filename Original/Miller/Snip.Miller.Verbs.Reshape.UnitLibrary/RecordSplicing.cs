using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// Puts fields where another field stood, as Go's <c>PutReferenceAfter</c> and <c>Unlink</c> do in
/// <c>nest</c>. A new field whose name the record already has does not make a second field of that
/// name: a Miller record holds one field per name, where Go's linked list can hold two (ADR-0126).
/// </summary>
internal static class RecordSplicing
{
    /// <summary>Gives a record with <paramref name="fieldName"/> replaced by <paramref name="replacements"/>, in order, in its place.</summary>
    /// <param name="record">The record.</param>
    /// <param name="fieldName">The field to replace.</param>
    /// <param name="replacements">The fields to put in its place (none removes it).</param>
    /// <returns>The new record.</returns>
    public static MillerMap Replace(MillerMap record, string fieldName, IEnumerable<KeyValuePair<string, MillerValue>> replacements)
    {
        MillerMap spliced = new();
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            if (field.Key == fieldName)
            {
                PutAll(spliced, replacements);
            }
            else
            {
                spliced.Put(field.Key, field.Value);
            }
        }

        return spliced;
    }

    /// <summary>Gives a record with a field put right after <paramref name="afterFieldName"/>.</summary>
    /// <param name="record">The record.</param>
    /// <param name="afterFieldName">The field the new one follows.</param>
    /// <param name="fieldName">The new field's name.</param>
    /// <param name="value">The new field's value.</param>
    /// <returns>The new record.</returns>
    public static MillerMap InsertAfter(MillerMap record, string afterFieldName, string fieldName, MillerValue value)
    {
        MillerMap spliced = new();
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            spliced.Put(field.Key, field.Value);
            if (field.Key == afterFieldName)
            {
                spliced.Put(fieldName, value);
            }
        }

        return spliced;
    }

    private static void PutAll(MillerMap record, IEnumerable<KeyValuePair<string, MillerValue>> fields)
    {
        foreach (KeyValuePair<string, MillerValue> field in fields)
        {
            record.Put(field.Key, field.Value);
        }
    }
}
