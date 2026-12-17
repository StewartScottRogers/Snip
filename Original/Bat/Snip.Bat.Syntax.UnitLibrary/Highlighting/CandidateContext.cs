using System.Text.RegularExpressions;

namespace Snip.Bat.Syntax.Highlighting;

/// <summary>A context whose patterns are tried at the current position.</summary>
/// <param name="Context">The context.</param>
/// <param name="FromWithPrototype">Whether the context is a <c>with_prototype</c>.</param>
/// <param name="Captures">The captures its back-references read, if any.</param>
internal sealed record CandidateContext(LinkedContext Context, bool FromWithPrototype, Match? Captures);
