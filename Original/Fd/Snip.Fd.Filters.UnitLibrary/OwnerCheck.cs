namespace Snip.Fd.Filters;

/// <summary>One half of fd's <c>-o</c> filter: the owner's id must equal <paramref name="Id"/>, or with a <c>!</c> must not.</summary>
/// <param name="Id">The user or group id.</param>
/// <param name="IsNegated">Whether the value began with <c>!</c>, so the id must differ.</param>
public sealed record OwnerCheck(uint Id, bool IsNegated)
{
    /// <summary>Whether <paramref name="ownerId"/> passes; an unknown owner passes no check.</summary>
    /// <param name="ownerId">The entry's user or group id, or null when unknown.</param>
    public bool IsSatisfiedBy(uint? ownerId) => ownerId is uint id && (id == Id) != IsNegated;
}
