using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Arguments.Common;

/// <summary>csvkit 2.2.0's <c>RequiredHeaderError</c> (<c>csvkit/exceptions.py</c> lines 39-43): an operation needs a header row.</summary>
/// <param name="message">The message, as csvkit words it.</param>
public sealed class RequiredHeaderException(string message)
    : PythonException("csvkit.exceptions.RequiredHeaderError", message);
