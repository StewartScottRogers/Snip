using Snip.Fd.Filters;
using Snip.Fd.Options;

namespace Snip.Fd;

/// <summary>Builds the entry filter fd's pattern, <c>-e</c> and <c>-t</c> options ask for.</summary>
internal static class FdFilterBuilder
{
    /// <summary>Builds the filter.</summary>
    /// <param name="options">The parsed command line.</param>
    /// <returns>The filter; an option not given filters nothing.</returns>
    /// <exception cref="FormatException">The pattern is not a valid regular expression or glob.</exception>
    public static EntryFilter Build(FdOptions options) => new()
    {
        Pattern = string.IsNullOrEmpty(options.Pattern)
            ? null
            : NamePattern.Create(options.Pattern, options.Glob ? PatternSyntax.Glob : PatternSyntax.Regex, CaseMode.Smart),
        Extensions = options.Extensions.Count == 0 ? null : new ExtensionFilter(options.Extensions),
        Types = options.FileTypes.Count == 0 ? null : new TypeFilter(ToEntryTypes(options.FileTypes)),
    };

    /// <summary>Combines <c>-t</c> values; each <see cref="FdFileType"/> has the <see cref="EntryTypes"/> flag of the same name.</summary>
    /// <param name="types">The types given.</param>
    internal static EntryTypes ToEntryTypes(IEnumerable<FdFileType> types) =>
        types.Aggregate(EntryTypes.None, (all, type) => all | Enum.Parse<EntryTypes>(type.ToString()));
}
