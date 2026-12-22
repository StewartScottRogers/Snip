using Snip.Bat.Paging.Content;

namespace Snip.Bat;

/// <summary>What is done to each line of one input before it is highlighted.</summary>
/// <param name="ContentType">The input's content type, or <see langword="null"/> for an empty input.</param>
/// <param name="StripAnsi">Whether escape sequences are stripped (<c>--strip-ansi</c>).</param>
/// <param name="StripOverstrike">Whether overstriking is removed, as for a manual page.</param>
internal sealed record LinePreparation(ContentType? ContentType, bool StripAnsi, bool StripOverstrike);
