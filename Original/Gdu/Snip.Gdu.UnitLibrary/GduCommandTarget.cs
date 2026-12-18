namespace Snip.Gdu;

/// <summary>The command a gdu command line runs, and the arguments left for it.</summary>
/// <param name="Kind">Which command.</param>
/// <param name="Shell">The shell of <see cref="GduCommandKind.CompletionShell"/>, else null.</param>
/// <param name="Arguments">The arguments without the command's own name.</param>
internal sealed record GduCommandTarget(GduCommandKind Kind, string? Shell, IReadOnlyList<string> Arguments);
