namespace Snip.Miller.Verbs.Basic;

/// <summary>
/// Parses one verb's own flags as its mlr 6.24.0 parser does, from the verb's name up to the
/// first argument that is not a flag (or <c>--</c>), and builds its record transformer.
/// </summary>
/// <param name="arguments">The whole command line after the program name, with bundled short flags already split (Miller's <c>Getoptify</c>).</param>
/// <param name="verbIndex">The index of the verb's name in <paramref name="arguments"/>.</param>
/// <returns>The transformer and where the verb's arguments end, or the verb's help or error.</returns>
public delegate VerbParse BasicVerbParser(IReadOnlyList<string> arguments, int verbIndex);
