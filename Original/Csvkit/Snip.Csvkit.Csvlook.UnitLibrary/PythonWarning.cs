namespace Snip.Csvkit.Csvlook;

/// <summary>
/// A Python warning agate raises while csvlook reads its table, written to standard error as CPython 3.14's
/// default <c>warnings.showwarning</c> writes it (<c>Lib/_py_warnings.py</c>, <c>_formatwarnmsg_impl</c>):
/// <c>file:line: Category: message</c>, then the source line stripped and indented by two spaces. The file is
/// agate's module path below its installation folder (ADR-0140).
/// </summary>
/// <param name="File">The agate module the warning points at, such as <c>agate/utils.py</c>.</param>
/// <param name="Line">The line the warning points at.</param>
/// <param name="Category">The warning's class name, such as <c>RuntimeWarning</c>.</param>
/// <param name="Message">The warning's text.</param>
/// <param name="SourceLine">The source text of <paramref name="Line"/>, stripped.</param>
internal sealed record PythonWarning(string File, int Line, string Category, string Message, string SourceLine)
{
    /// <summary>Gets the text <c>showwarning</c> writes.</summary>
    /// <returns>Two lines, each ending in a newline.</returns>
    public string Format() => $"{File}:{Line}: {Category}: {Message}\n  {SourceLine}\n";
}
