namespace Snip.Miller.Options;

/// <summary>
/// Measures a verb's own arguments: given the whole command line and the index of the verb's
/// name, says where the verb's arguments end, as each Miller verb's own flag parser does on
/// the first pass of the command line. Like every Miller verb, a scanner ends the arguments
/// before a <c>--</c> and leaves it, so main flags can follow the chain.
/// </summary>
/// <param name="verb">The verb's name.</param>
/// <param name="arguments">The whole command line, after <c>-s</c> expansion and short-flag splitting.</param>
/// <param name="verbIndex">The index of the verb's name in <paramref name="arguments"/>.</param>
/// <returns>How far the verb's arguments reach, or why they cannot be taken.</returns>
public delegate MillerVerbScan MillerVerbScanner(string verb, IReadOnlyList<string> arguments, int verbIndex);
