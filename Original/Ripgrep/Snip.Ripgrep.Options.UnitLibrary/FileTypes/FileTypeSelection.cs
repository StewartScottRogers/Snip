using Snip.Globset;

namespace Snip.Ripgrep.Options.FileTypes;

/// <summary>One <c>-t</c> or <c>-T</c>.</summary>
/// <param name="IsSelect">Whether it is <c>-t</c>.</param>
/// <param name="Type">The type it names.</param>
/// <param name="Globs">The type's globs, compiled.</param>
internal sealed record FileTypeSelection(bool IsSelect, FileTypeDefinition Type, GlobSet Globs);
