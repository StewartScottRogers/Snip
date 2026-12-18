using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Types.Inference;

/// <summary>
/// Python's <c>except (A, B, ...):</c> over a <see cref="PythonException"/>: the clause takes an
/// exception whose type is one of those named, and any other propagates.
/// </summary>
internal static class PythonExceptClause
{
    /// <summary>
    /// Gives the exception to raise from a <c>catch</c>: <paramref name="replacement"/> when the type of
    /// <paramref name="caught"/> is one of <paramref name="typeNames"/>, otherwise <paramref name="caught"/> itself.
    /// </summary>
    /// <param name="caught">The exception the <c>try</c> raised.</param>
    /// <param name="typeNames">The Python type names the clause names, such as <c>ValueError</c>.</param>
    /// <param name="replacement">What the clause raises instead.</param>
    /// <returns><paramref name="replacement"/> or <paramref name="caught"/>.</returns>
    internal static Exception Replace(PythonException caught, IReadOnlyCollection<string> typeNames, Exception replacement) =>
        typeNames.Contains(caught.TypeName, StringComparer.Ordinal) ? replacement : caught;
}
