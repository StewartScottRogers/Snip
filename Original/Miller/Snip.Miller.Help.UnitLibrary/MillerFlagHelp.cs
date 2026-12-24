using System.Text;
using Snip.Miller.Options;

namespace Snip.Miller.Help;

/// <summary>
/// What mlr 6.24.0's help prints about main flags. The aliases come from <see cref="MillerMainFlagNames"/>, the table the
/// command line is parsed with; this library adds each flag's description and the sections.
/// </summary>
public static class MillerFlagHelp
{
    private const int NamesWidth = 24;
    private const int DescriptionWidth = 53;
    private const string SaversHeading = "FORMAT-CONVERSION KEYSTROKE-SAVER FLAGS";

    private static readonly Dictionary<string, IReadOnlyList<string>> AltNamesByName = MillerMainFlagNames.All.ToDictionary(flag => flag.Name, flag => flag.AltNames, StringComparer.Ordinal);

    // Declared before the properties that read them: static initializers run in textual order.
    private static readonly IReadOnlyList<KeyValuePair<string, string>> SectionEntries = MillerHelpAsset.Read("Flags");

    // In mlr's order. A name in here twice is twice in mlr's table: the search for a part of a name shows both, all else the first.
    private static readonly IReadOnlyList<DescribedFlag> DescribedFlags = [.. SectionEntries.SelectMany(DescribedFlagsOf)];

    private static readonly Dictionary<string, string> DescriptionsByAnyName = ReadDescriptionsByAnyName();

    /// <summary>Gets the sections in the order of <c>mlr help flags</c>.</summary>
    public static IReadOnlyList<MillerFlagHelpSection> Sections { get; } = ReadSections();

    /// <summary>Gives what <c>mlr help flag</c> prints for one flag: the name as asked for, then the description on one line.</summary>
    /// <param name="name">Any name of the flag, with its dashes.</param>
    /// <returns>The text; it says so when Miller has no such flag.</returns>
    public static string Usage(string name) => $"{name}:\n{DescriptionsByAnyName.GetValueOrDefault(name, "Not found.\n")}";

    /// <summary>Gives the description <c>mlr help</c> prints when it searches for the name of a flag.</summary>
    /// <param name="name">Any name of the flag, with its dashes.</param>
    /// <returns>The description on one line, or <see langword="null"/> when Miller has no such flag.</returns>
    public static string? Description(string name) => DescriptionsByAnyName.GetValueOrDefault(name);

    /// <summary>Gives the flags <c>mlr help find</c> prints: those that have a name with a text in it.</summary>
    /// <param name="text">The text, in the case the name has.</param>
    /// <returns>Each flag's first name and its description on one line, in mlr's order. mlr has a few flags twice.</returns>
    public static IEnumerable<KeyValuePair<string, string>> DescriptionsOfNamesWith(string text) =>
        DescribedFlags.Where(flag => flag.Names.Any(name => name.Contains(text, StringComparison.Ordinal))).Select(flag => KeyValuePair.Create(flag.Names[0], flag.Description));

    /// <summary>Gives what <c>mlr help list-separator-aliases</c> prints.</summary>
    /// <returns>A line for each name <c>--ifs</c> and its kin take.</returns>
    public static string SeparatorAliases() => AliasLines(MillerSeparatorNames.SeparatorsByName);

    /// <summary>Gives what <c>mlr help list-separator-regex-aliases</c> prints.</summary>
    /// <returns>A line for each name <c>--ifs-regex</c> and <c>--ips-regex</c> take.</returns>
    public static string SeparatorRegexAliases() => AliasLines(MillerSeparatorNames.RegexesByName);

    private static string AliasLines(IReadOnlyDictionary<string, string> valuesByName) =>
        string.Concat(valuesByName.OrderBy(alias => alias.Key, StringComparer.Ordinal).Select(alias => $"{alias.Key,-10} = \"{alias.Value}\"\n"));

    private static List<MillerFlagHelpSection> ReadSections()
    {
        List<MillerFlagHelpSection> sections = [];
        List<MillerFlagHelpEntry> flags = [];
        foreach ((string title, string text) in SectionEntries)
        {
            if (IsFlag(title))
            {
                flags.Add(WrappedEntry(title, text));
            }
            else
            {
                flags = [];
                sections.Add(new(title, text, flags));
            }
        }

        return sections;
    }

    // mlr's sections leave out the savers such as --c2p, which come first in their section of its table.
    private static IEnumerable<DescribedFlag> DescribedFlagsOf(KeyValuePair<string, string> entry)
    {
        if (IsFlag(entry.Key))
        {
            string firstName = FirstName(entry.Key);
            return [new([firstName, .. AltNamesByName.GetValueOrDefault(firstName, [])], entry.Value)];
        }

        return entry.Key == SaversHeading ? MillerHelpAsset.Read("FormatConversionFlags").SelectMany(DescribedFlagsOf) : [];
    }

    private static Dictionary<string, string> ReadDescriptionsByAnyName() =>
        DescribedFlags.SelectMany(flag => flag.Names.Select(name => KeyValuePair.Create(name, flag.Description)))
            .DistinctBy(description => description.Key, StringComparer.Ordinal)
            .ToDictionary(StringComparer.Ordinal);

    private static bool IsFlag(string title) => title.StartsWith('-');

    private static string FirstName(string title) => title.Split(' ')[0];

    private static MillerFlagHelpEntry WrappedEntry(string title, string description)
    {
        string firstName = FirstName(title);
        string names = string.Join(" or ", AltNamesByName[firstName].Prepend(firstName)) + title[firstName.Length..];
        string indent = new(' ', NamesWidth + 1);
        string wrapped = string.Join($"\n{indent}", WrappedLines(description)) + "\n";
        return names.Length > NamesWidth ? new(firstName, names, $"\n{indent}{wrapped}") : new(firstName, names.PadRight(NamesWidth + 1), wrapped);
    }

    private static List<string> WrappedLines(string description)
    {
        List<string> lines = [];
        StringBuilder line = new();
        foreach (string word in description.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length > 0 && line.Length + 1 + word.Length > DescriptionWidth)
            {
                lines.Add(line.ToString());
                line.Clear();
            }

            line.Append(line.Length > 0 ? " " : string.Empty).Append(word);
        }

        lines.Add(line.ToString());
        return lines;
    }

    private sealed record DescribedFlag(IReadOnlyList<string> Names, string Description);
}
