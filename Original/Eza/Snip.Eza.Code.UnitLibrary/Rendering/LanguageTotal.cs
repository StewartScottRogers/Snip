using Snip.Eza.Code.Counting;

namespace Snip.Eza.Code.Rendering;

/// <summary>One row of the <c>--code</c> table: a language, or the total.</summary>
/// <param name="Name">The name in the first column.</param>
/// <param name="Files">How many files were counted.</param>
/// <param name="Lines">Their lines.</param>
internal sealed record LanguageTotal(string Name, long Files, CodeLineCounts Lines)
{
    /// <summary>Totals files by language: the most code first, and equal ones by name.</summary>
    /// <param name="files">The files.</param>
    /// <returns>The languages.</returns>
    public static IReadOnlyList<LanguageTotal> Of(IEnumerable<CountedFile> files) =>
    [
        .. files.GroupBy(file => file.Language)
            .Select(group => Sum(group.Key, group.Select(file => new LanguageTotal(file.Language, 1, file.Lines))))
            .OrderByDescending(language => language.Lines.Code)
            .ThenBy(language => language.Name, StringComparer.Ordinal),
    ];

    /// <summary>Adds rows up.</summary>
    /// <param name="name">The name of the sum.</param>
    /// <param name="rows">The rows.</param>
    /// <returns>The sum.</returns>
    public static LanguageTotal Sum(string name, IEnumerable<LanguageTotal> rows) =>
        rows.Aggregate(new LanguageTotal(name, 0, default), (sum, row) => sum with { Files = sum.Files + row.Files, Lines = sum.Lines + row.Lines });
}
