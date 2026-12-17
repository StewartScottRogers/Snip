namespace Snip.Walk;

/// <summary>An entry the walk has described, and followed when it is a link to follow.</summary>
/// <param name="Entry">The entry as a visitor sees it.</param>
/// <param name="Identity">Which file it is, read when first needed.</param>
internal sealed record ExaminedEntry(WalkEntry Entry, Lazy<FileIdentity> Identity);
