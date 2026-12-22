namespace Snip.Fzf.Actions.Preview;

/// <summary>What laying out the screen did with the preview.</summary>
/// <param name="UsesAlternative">Whether the threshold chose the layout's alternative, shown or hidden.</param>
/// <param name="Height">The lines the preview's text has, inside its border and with its header lines, or <see langword="null"/> when there is no preview window.</param>
public readonly record struct FzfPreviewPlacement(bool UsesAlternative, int? Height);
