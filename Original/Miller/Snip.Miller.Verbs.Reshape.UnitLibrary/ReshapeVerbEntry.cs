namespace Snip.Miller.Verbs.Reshape;

/// <summary>One verb of this library as the wiring enumerates it: its name, its usage text and its flag parser.</summary>
/// <param name="Name">The verb's name on mlr's command line, such as <c>fill-down</c>.</param>
/// <param name="Usage">What <c>mlr {verb} --help</c> prints, measured from mlr 6.24.0.</param>
/// <param name="Parse">
/// Parses the verb's flags: given the whole argument list and the index of the verb's name, it reads
/// the flags after it as mlr does and says where the command line goes on.
/// </param>
public sealed record ReshapeVerbEntry(string Name, string Usage, Func<IReadOnlyList<string>, int, VerbParseResult> Parse);
