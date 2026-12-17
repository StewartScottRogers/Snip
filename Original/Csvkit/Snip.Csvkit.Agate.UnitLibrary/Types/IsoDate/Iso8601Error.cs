using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Types.IsoDate;

/// <summary>
/// Ports isodate 0.7.2's <c>ISO8601Error</c> (<c>isoerror.py</c> line 6), a <c>ValueError</c> raised
/// when a string is not an ISO 8601 date, time or date-time isodate recognises.
/// </summary>
public sealed class Iso8601Error : PythonException
{
    /// <summary>The Python type name a traceback gives the error.</summary>
    public const string PythonTypeName = "isodate.isoerror.ISO8601Error";

    /// <summary>Creates the error with isodate's message.</summary>
    /// <param name="message">The message, as isodate words it.</param>
    public Iso8601Error(string message)
        : base(PythonTypeName, message)
    {
    }
}
