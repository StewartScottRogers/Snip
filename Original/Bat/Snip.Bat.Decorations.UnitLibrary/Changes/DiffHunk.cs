namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// One hunk of a diff without context, numbered as a unified diff header numbers it.
/// </summary>
/// <param name="OldStart">The first old line, from 1, or the line before the hunk when <paramref name="OldLines"/> is 0.</param>
/// <param name="OldLines">How many old lines the hunk replaces.</param>
/// <param name="NewStart">The first new line, from 1, or the line before the hunk when <paramref name="NewLines"/> is 0.</param>
/// <param name="NewLines">How many new lines the hunk holds.</param>
public readonly record struct DiffHunk(int OldStart, int OldLines, int NewStart, int NewLines);
