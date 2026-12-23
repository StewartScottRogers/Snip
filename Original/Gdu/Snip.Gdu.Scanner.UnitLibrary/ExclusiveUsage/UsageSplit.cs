namespace Snip.Gdu.Scanner.ExclusiveUsage;

/// <summary>A file's disk usage in two parts.</summary>
/// <param name="Exclusive">The bytes only this file uses, which deleting it frees.</param>
/// <param name="Shared">The bytes it shares with other files or snapshots.</param>
public readonly record struct UsageSplit(long Exclusive, long Shared);
