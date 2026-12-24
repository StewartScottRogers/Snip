namespace Snip.Bat.Cache;

/// <summary>A syntax or theme of the user's own, as text that was read without an error when the cache was built.</summary>
/// <param name="Name">The syntax's or theme's name.</param>
/// <param name="Text">The text of its <c>.sublime-syntax</c> or <c>.tmTheme</c> file.</param>
internal sealed record CustomAsset(string Name, string Text);
