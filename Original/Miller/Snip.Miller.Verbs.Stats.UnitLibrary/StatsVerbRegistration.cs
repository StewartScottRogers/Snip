namespace Snip.Miller.Verbs.Stats;

/// <summary>
/// One stats verb as the command's wiring sees it: its name, its usage text and the parser of its
/// flags. The parser takes mlr's arguments and the index of the verb's name in them.
/// </summary>
/// <param name="Name">The verb's name on mlr's command line, e.g. <c>stats1</c>.</param>
/// <param name="UsageText">What <c>mlr {verb} --help</c> prints on standard output, byte for byte.</param>
/// <param name="ParseFlags">Parses the verb's flags, starting at the index of the verb's name.</param>
public sealed record StatsVerbRegistration(string Name, string UsageText, Func<IReadOnlyList<string>, int, VerbParseOutcome> ParseFlags);
