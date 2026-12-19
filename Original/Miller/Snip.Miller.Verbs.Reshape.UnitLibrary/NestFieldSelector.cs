using System.Text.RegularExpressions;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>The fields <c>nest --explode</c> works on: the one named by <c>-f</c>, or every one matching <c>-r</c>, in record order.</summary>
/// <param name="fieldName">The field named by <c>-f</c>.</param>
/// <param name="fieldRegex">The <c>-r</c> regex, or <see langword="null"/> for <c>-f</c>.</param>
internal sealed class NestFieldSelector(string fieldName, Regex? fieldRegex)
{
    /// <summary>Gives the names of the record's fields to work on.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The names, in record order.</returns>
    public IReadOnlyList<string> Select(MillerMap record)
    {
        if (fieldRegex is null)
        {
            return record.Contains(fieldName) ? [fieldName] : [];
        }

        return [.. record.Names.Where(name => fieldRegex.IsMatch(name))];
    }
}
