namespace Snip.Walk;

/// <summary>One path a walk could not use. The walk goes on. The text an upstream prints for it is each port's to build.</summary>
/// <param name="Path">The path, written as <see cref="WalkEntry.Path"/> is.</param>
/// <param name="Depth">How far below its search root it is.</param>
/// <param name="Kind">What went wrong.</param>
/// <param name="Exception">What the system reported, or null for a <see cref="WalkProblemKind.LinkLoop"/>.</param>
/// <param name="LoopAncestorPath">The directory a <see cref="WalkProblemKind.LinkLoop"/> leads back to, otherwise null.</param>
public sealed record WalkProblem(string Path, int Depth, WalkProblemKind Kind, Exception? Exception, string? LoopAncestorPath);
