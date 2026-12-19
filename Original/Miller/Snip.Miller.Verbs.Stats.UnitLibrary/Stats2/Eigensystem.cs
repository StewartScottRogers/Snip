namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>A 2x2 real symmetric matrix's eigenvalues and eigenvectors, the dominant first.</summary>
/// <param name="Value1">The dominant eigenvalue.</param>
/// <param name="Value2">The other eigenvalue.</param>
/// <param name="Vector1X">The dominant eigenvector's first component.</param>
/// <param name="Vector1Y">The dominant eigenvector's second component.</param>
/// <param name="Vector2X">The other eigenvector's first component.</param>
/// <param name="Vector2Y">The other eigenvector's second component.</param>
internal sealed record Eigensystem(double Value1, double Value2, double Vector1X, double Vector1Y, double Vector2X, double Vector2Y);
