namespace Snip.Eza.Render.Grid;

/// <summary>The outcome of <see cref="GridWidth.Resolve"/>.</summary>
/// <param name="Width">The width the grid fits, or <see langword="null"/> when there is none and each cell goes on its own line.</param>
/// <param name="ErrorMessage">The message eza writes to standard error before exiting with <see cref="GridWidth.InvalidColumnsExitCode"/>, or <see langword="null"/>.</param>
public sealed record GridWidthResolution(ulong? Width, string? ErrorMessage);
