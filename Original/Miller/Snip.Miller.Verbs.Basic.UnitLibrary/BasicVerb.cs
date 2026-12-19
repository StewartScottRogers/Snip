namespace Snip.Miller.Verbs.Basic;

/// <summary>One of Miller's basic verbs, as the command enumerates it: its name, its usage text and its flag parser.</summary>
/// <param name="Name">The verb's name, such as <c>head</c>.</param>
/// <param name="Usage">What <c>mlr {verb} --help</c> prints, newline included, measured from mlr 6.24.0.</param>
/// <param name="Parse">Parses the verb's flags and builds its record transformer.</param>
public sealed record BasicVerb(string Name, string Usage, BasicVerbParser Parse);
