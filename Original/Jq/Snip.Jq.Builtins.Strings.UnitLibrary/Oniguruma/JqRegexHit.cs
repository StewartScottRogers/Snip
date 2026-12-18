using System.Text.RegularExpressions;

namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// One match a search found.
/// </summary>
/// <param name="Start">Where the match starts, in UTF-16 code units; for an empty match inside a character, where the next character starts.</param>
/// <param name="Length">The match's length in UTF-16 code units.</param>
/// <param name="Groups">The capturing groups; for an empty match only whether each took part counts.</param>
/// <param name="Inside">Whether the match is an empty one at a position inside a character's UTF-8 bytes.</param>
internal sealed record JqRegexHit(int Start, int Length, GroupCollection Groups, bool Inside);
