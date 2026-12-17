namespace Snip.Csvkit.Agate.Csv;

/// <summary>CPython's <c>csv.Error</c> (<c>_csv.Error</c>), raised by the reader, writer and sniffer.</summary>
public sealed class CsvException : PythonException
{
    /// <summary>Creates the exception with CPython's message.</summary>
    /// <param name="message">The message, byte for byte as CPython's <c>_csv.c</c> or <c>csv.py</c> words it.</param>
    public CsvException(string message)
        : base("_csv.Error", message)
    {
    }
}
