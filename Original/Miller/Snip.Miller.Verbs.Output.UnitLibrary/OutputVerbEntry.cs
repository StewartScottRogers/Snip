namespace Snip.Miller.Verbs.Output;

/// <summary>One verb that writes files or starts a command, as the wiring reaches it.</summary>
/// <param name="Name">The verb's name on mlr's command line.</param>
/// <param name="Usage">What <c>mlr {verb} --help</c> prints, measured from mlr 6.24.0, final newline included.</param>
/// <param name="Parse">
/// Reads the verb's flags: given the whole argument list, the index of the verb's name and the main flags. It runs
/// twice, as mlr's parse does, so it writes nothing.
/// </param>
public sealed record OutputVerbEntry(string Name, string Usage, Func<IReadOnlyList<string>, int, IVerbMainFlags, OutputVerbParse> Parse);
