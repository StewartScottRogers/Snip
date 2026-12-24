namespace Snip.Eza.Git.Status;

/// <summary>
/// The submodules already looked into for one repository's status, however deep. Submodules can lead to each other or back to the
/// repository they are in, so each is looked into once and its answer kept; one met again while it is being looked into counts as clean.
/// </summary>
internal sealed class GitSubmoduleVisits
{
    // Each level is read inside the one before, which the stack bounds.
    private const int MaximumDepth = 32;
    private readonly Dictionary<(string GitDirectory, string WorkTreeDirectory, bool CountsUntracked), bool> answers = [];
    private int depth;

    /// <summary>Returns whether a submodule is clean.</summary>
    /// <param name="gitDirectory">Its git directory.</param>
    /// <param name="workTreeDirectory">Its working tree.</param>
    /// <param name="countsUntracked">Whether an untracked file is a change.</param>
    /// <param name="look">Looks into it.</param>
    /// <returns>The answer; <see langword="true"/> for one nested deeper than any real submodule.</returns>
    public bool IsClean(string gitDirectory, string workTreeDirectory, bool countsUntracked, Func<bool> look)
    {
        (string, string, bool) key = (gitDirectory, workTreeDirectory, countsUntracked);
        if (depth >= MaximumDepth || !answers.TryAdd(key, true))
        {
            return answers.GetValueOrDefault(key, true);
        }

        depth++;
        try
        {
            answers[key] = look();
        }
        finally
        {
            depth--;
        }

        return answers[key];
    }
}
