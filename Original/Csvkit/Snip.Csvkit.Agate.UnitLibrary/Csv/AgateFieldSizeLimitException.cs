using System.Globalization;

namespace Snip.Csvkit.Agate.Csv;

/// <summary>
/// agate 1.14.2's <c>FieldSizeLimitError</c> (<c>agate/exceptions.py</c>): a field longer than the field
/// size limit, which agate's reader raises in place of CPython's <c>field larger than field limit</c>.
/// </summary>
public sealed class AgateFieldSizeLimitException : Exception
{
    /// <summary>Creates the exception, worded as agate words it.</summary>
    /// <param name="limit">The field size limit in characters.</param>
    /// <param name="lineNumber">The reader's line number when the field passed the limit.</param>
    public AgateFieldSizeLimitException(long limit, long lineNumber)
        : base(string.Create(
            CultureInfo.InvariantCulture,
            $"CSV contains a field longer than the maximum length of {limit} characters on line {lineNumber}. Try raising the maximum with the field_size_limit parameter, or try setting quoting=csv.QUOTE_NONE."))
    {
        Limit = limit;
        LineNumber = lineNumber;
    }

    /// <summary>Gets the field size limit in characters.</summary>
    public long Limit { get; }

    /// <summary>Gets the reader's line number when the field passed the limit.</summary>
    public long LineNumber { get; }
}
