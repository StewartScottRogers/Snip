namespace Snip.Diff;

/// <summary>What a command line asks for.</summary>
/// <param name="Old">The first operand.</param>
/// <param name="New">The second operand.</param>
/// <param name="Context">The lines of context of the unified format, or <see langword="null"/> for the normal format.</param>
internal sealed record DiffOptions(string Old, string New, int? Context);
