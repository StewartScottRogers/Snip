namespace Snip.Bat.Themes.Engine;

/// <summary>A TextMate theme as syntect holds it.</summary>
/// <param name="Name">The theme's <c>name</c> setting, when it has one.</param>
/// <param name="Settings">The global settings.</param>
/// <param name="Items">The scoped items in file order; entries syntect cannot read are left out.</param>
public sealed record Theme(string? Name, ThemeSettings Settings, IReadOnlyList<ThemeItem> Items);
