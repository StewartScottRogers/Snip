namespace Snip.Csvkit.Agate.Csv;

/// <summary>
/// A Python exception the ported code raises where CPython raises one, carrying the Python
/// exception type's name (<c>TypeError</c>, <c>ValueError</c>, <c>_csv.Error</c>) beside its message.
/// </summary>
public class PythonException : Exception
{
    /// <summary>Creates the exception with the Python type name and message CPython gives.</summary>
    /// <param name="typeName">The Python exception type's name, such as <c>ValueError</c>.</param>
    /// <param name="message">The message, byte for byte as CPython words it.</param>
    public PythonException(string typeName, string message)
        : base(message)
    {
        TypeName = typeName;
    }

    /// <summary>Gets the Python exception type's name, such as <c>ValueError</c>.</summary>
    public string TypeName { get; }
}
