using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Arguments.Common;

/// <summary>csvkit 2.2.0's <c>ColumnIdentifierError</c> (<c>csvkit/exceptions.py</c> lines 19-23): a column identifier names no column.</summary>
/// <param name="message">The message, as csvkit words it.</param>
public sealed class ColumnIdentifierException(string message)
    : PythonException("csvkit.exceptions.ColumnIdentifierError", message);
