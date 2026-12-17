namespace Snip.Walk;

/// <summary>The file or directory a path leads to once every link is followed.</summary>
/// <param name="Identity">Which file it is.</param>
/// <param name="Attributes">
/// Its attributes. On Unix only <see cref="FileAttributes.Directory"/> or <see cref="FileAttributes.Normal"/>.
/// </param>
public readonly record struct FollowedFile(FileIdentity Identity, FileAttributes Attributes);
