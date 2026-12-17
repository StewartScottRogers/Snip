using System.Text.RegularExpressions;

namespace Snip.Bat.Syntax.Highlighting;

/// <summary>One level of the context stack, as syntect's <c>StateLevel</c>.</summary>
/// <param name="Context">The context.</param>
/// <param name="Prototypes">The <c>with_prototype</c> contexts that apply from this level up.</param>
/// <param name="Captures">The match that pushed the level, kept only when a pattern here refers back to its captures.</param>
internal sealed record ParseLevel(LinkedContext Context, IReadOnlyList<LinkedContext> Prototypes, Match? Captures);
