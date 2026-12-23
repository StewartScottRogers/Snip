namespace Snip.Eza.Render.Grid;

/// <summary>What <see cref="GridRows.Resolve"/> read.</summary>
/// <param name="Minimum">The fewest lines the grid-details view is used for; 0 when the variable is unset.</param>
/// <param name="ErrorMessage">The line eza prints for an invalid value, or <see langword="null"/>.</param>
public sealed record GridRowsResolution(ulong Minimum, string? ErrorMessage);
