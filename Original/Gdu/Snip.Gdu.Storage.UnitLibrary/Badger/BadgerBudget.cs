namespace Snip.Gdu.Storage.Badger;

/// <summary>
/// Bounds the memory reading a database may take. Blocks are compressed and keys share their beginnings, so a few bytes of a
/// crafted file could stand for gigabytes: what is decoded is counted against what the files hold on disk.
/// </summary>
internal sealed class BadgerBudget(long limit)
{
    private const long Floor = 64L * 1024 * 1024;
    private const long Ceiling = 2L * 1024 * 1024 * 1024;
    private const long PerFileByte = 64;

    private long _left = limit;

    /// <summary>The budget for a database whose files hold that many bytes.</summary>
    public static BadgerBudget ForFiles(long fileBytes) => new(Floor + Math.Min(Math.Max(fileBytes, 0), Ceiling / PerFileByte) * PerFileByte);

    /// <summary>Counts bytes about to be allocated.</summary>
    /// <exception cref="BadgerCorruptException">The budget is used up.</exception>
    public void Charge(long bytes)
    {
        _left -= bytes;
        if (_left < 0)
        {
            throw new BadgerCorruptException("the database expands to far more than its files hold");
        }
    }
}
