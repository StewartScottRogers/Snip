namespace Snip.Eza.Metadata.Reading;

/// <summary>Turns user and group IDs into the names the account database gives them.</summary>
internal interface IAccountNames
{
    /// <summary>Returns the name of user <paramref name="userId"/>.</summary>
    /// <param name="userId">The user ID.</param>
    /// <returns>The name, or null when the ID has none.</returns>
    string? UserName(uint userId);

    /// <summary>Returns the name of group <paramref name="groupId"/>.</summary>
    /// <param name="groupId">The group ID.</param>
    /// <returns>The name, or null when the ID has none.</returns>
    string? GroupName(uint groupId);
}
