using System.Globalization;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.In2csv.Xls;

/// <summary>The Python exceptions xlrd 2.0.2 ends in, with their qualified type names and CPython 3.14's messages.</summary>
internal static class XlsErrors
{
    /// <summary><c>xlrd.biffh.XLRDError</c>.</summary>
    /// <param name="message">The message.</param>
    /// <returns>The exception.</returns>
    public static PythonException Xlrd(string message) => new("xlrd.biffh.XLRDError", message);

    /// <summary><c>xlrd.compdoc.CompDocError</c>.</summary>
    /// <param name="message">The message.</param>
    /// <returns>The exception.</returns>
    public static PythonException CompDoc(string message) => new("xlrd.compdoc.CompDocError", message);

    /// <summary>A bare <c>assert</c> that failed.</summary>
    /// <returns>The exception.</returns>
    public static PythonException Assertion() => new("AssertionError", string.Empty);

    /// <summary><c>IndexError</c> from the <paramref name="sequence"/> type named.</summary>
    /// <param name="sequence"><c>list</c>, <c>array</c>, <c>tuple</c>, or empty for <c>bytes</c>, whose message names no type.</param>
    /// <returns>The exception.</returns>
    public static PythonException Index(string sequence) => new("IndexError", $"{sequence} index out of range".TrimStart());

    /// <summary><c>struct.unpack</c> given a buffer of another size than its format's.</summary>
    /// <param name="size">The format's size.</param>
    /// <returns>The exception.</returns>
    public static PythonException Struct(int size) => new("struct.error", string.Create(CultureInfo.InvariantCulture, $"unpack requires a buffer of {size} bytes"));

    /// <summary><c>RecursionError</c> for a function that calls itself past CPython's limit.</summary>
    /// <returns>The exception.</returns>
    public static PythonException Recursion() => new("RecursionError", "maximum recursion depth exceeded");

    /// <summary>The <c>MemoryError</c> Snip raises where a damaged file would have xlrd take memory without a bound (ADR-0223).</summary>
    /// <param name="message">Which <see cref="XlsLimits"/> bound was passed.</param>
    /// <returns>The exception.</returns>
    public static PythonException Memory(string message) => new("MemoryError", message);
}
