namespace Snip.Fzf.Source.Commands;

/// <summary>
/// One change an <see cref="FzfCommandSource"/> or a <see cref="Walking.FzfWalkerSource"/> makes to the finder's items,
/// to be shown as a whole. When
/// <see cref="ReplacesItems"/> is set the old items go first, then <see cref="Chunks"/> are added.
/// </summary>
/// <param name="Chunks">The chunks of records to add, in output order; empty when there are no more.</param>
/// <param name="ReplacesItems">Whether this is the first update of the command or walk, which drops every item shown before it.</param>
/// <param name="EndsCommand">Whether the command or walk has ended (fzf's <c>EvtReadFin</c>), so no more records will come from it.</param>
/// <param name="FailedCommand">
/// The command's text when it could not start or exited with a code other than 0, which fzf shows as
/// <c>[Command failed: ...]</c> while there are no items; otherwise <see langword="null"/>.
/// </param>
public sealed record FzfCandidateUpdate(
    IReadOnlyList<IReadOnlyList<byte[]>> Chunks,
    bool ReplacesItems,
    bool EndsCommand,
    string? FailedCommand);
