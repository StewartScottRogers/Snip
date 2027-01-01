namespace Snip.Gdu.Storage.Badger;

/// <summary>One version of a key, as a table or a log holds it.</summary>
/// <param name="Key">The key with its version: the user's key, then eight bytes.</param>
/// <param name="Meta">The bits that say what the value is.</param>
/// <param name="Value">The value, or where in a value log it lies.</param>
internal readonly record struct BadgerEntry(ReadOnlyMemory<byte> Key, byte Meta, ReadOnlyMemory<byte> Value)
{
    /// <summary>The key is deleted.</summary>
    public const byte Deleted = 1;

    /// <summary>The value is a pointer into a value log.</summary>
    public const byte ValuePointer = 2;

    /// <summary>The entry belongs to a transaction.</summary>
    public const byte InTransaction = 64;

    /// <summary>The entry ends a transaction.</summary>
    public const byte EndsTransaction = 128;

    /// <summary>The length of the version at the end of a key.</summary>
    public const int VersionLength = sizeof(ulong);
}
