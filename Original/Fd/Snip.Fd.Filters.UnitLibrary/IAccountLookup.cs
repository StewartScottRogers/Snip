namespace Snip.Fd.Filters;

/// <summary>
/// Turns a user or group name into its numeric id, as the platform's account database knows it.
/// <see cref="OwnerFilter"/> asks it only for a name that is not a number.
/// </summary>
public interface IAccountLookup
{
    /// <summary>Looks up the user id of the user named <paramref name="name"/>.</summary>
    /// <param name="name">The user name.</param>
    /// <param name="userId">The user's id, or 0 when there is no such user.</param>
    /// <returns>Whether a user of that name exists.</returns>
    bool TryGetUserId(string name, out uint userId);

    /// <summary>Looks up the group id of the group named <paramref name="name"/>.</summary>
    /// <param name="name">The group name.</param>
    /// <param name="groupId">The group's id, or 0 when there is no such group.</param>
    /// <returns>Whether a group of that name exists.</returns>
    bool TryGetGroupId(string name, out uint groupId);
}
