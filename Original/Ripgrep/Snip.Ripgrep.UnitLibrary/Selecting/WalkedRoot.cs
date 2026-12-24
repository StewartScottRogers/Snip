namespace Snip.Ripgrep.Selecting;

/// <summary>A directory a walk starts from.</summary>
/// <param name="FullPath">Its full path.</param>
/// <param name="ShownPath">The path as rg names it.</param>
internal sealed record WalkedRoot(string FullPath, string ShownPath);
