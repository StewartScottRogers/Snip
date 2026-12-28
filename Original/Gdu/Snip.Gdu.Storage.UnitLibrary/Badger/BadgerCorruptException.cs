namespace Snip.Gdu.Storage.Badger;

/// <summary>A file of a badger database holds what the format does not allow, or what <c>snip disk</c> cannot read.</summary>
internal sealed class BadgerCorruptException(string message) : Exception(message)
{
    /// <summary>For damage with no closer description.</summary>
    public BadgerCorruptException()
        : this("the database is damaged")
    {
    }
}
