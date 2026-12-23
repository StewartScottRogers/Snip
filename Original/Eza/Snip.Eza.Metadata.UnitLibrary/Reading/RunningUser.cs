namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// The user running the command, whose entries eza paints apart. Measured on eza 0.23.5 (Linux): the user is the real one,
/// not the effective one, and the groups are those the account database gives that user, not those the process runs with.
/// </summary>
/// <param name="UserId">The real user ID, or <see langword="null"/> when there is none (Windows).</param>
/// <param name="GroupIds">The user's primary group and the groups that name the user as a member; none for a user without an account.</param>
public sealed record RunningUser(long? UserId, IReadOnlyCollection<long> GroupIds)
{
    /// <summary>Gets the answer when there is no user to tell: nothing is the user's own.</summary>
    public static RunningUser Unknown { get; } = new(null, []);
}
