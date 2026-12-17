using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Types.Values;

/// <summary>
/// agate's <c>CastError</c> (<c>agate/exceptions.py</c>): a value cannot be cast to a data type.
/// <see cref="AgateDataType.Test"/> catches it during type inference.
/// </summary>
/// <param name="message">The message, as agate words it.</param>
public sealed class AgateCastException(string message) : PythonException("CastError", message);
