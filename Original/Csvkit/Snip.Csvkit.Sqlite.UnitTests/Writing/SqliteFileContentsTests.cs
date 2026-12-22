using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

[TestClass]
public sealed class SqliteFileContentsTests
{
    [TestMethod]
    public void IsSameAs_AnotherByteAnywhere_IsFalse()
    {
        byte[] bytes = new byte[300];
        SqliteFileContents contents = SqliteFileContents.Of(new MemoryStream(bytes));
        byte[] otherHeader = [.. bytes];
        otherHeader[27] = 1;
        byte[] otherPage = [.. bytes];
        otherPage[299] = 1;

        Assert.IsTrue(contents.IsSameAs(SqliteFileContents.Of(new MemoryStream(bytes))));
        Assert.IsFalse(contents.IsSameAs(SqliteFileContents.Of(new MemoryStream(otherHeader))));
        Assert.IsFalse(contents.IsSameAs(SqliteFileContents.Of(new MemoryStream(otherPage))));
    }

    [TestMethod]
    public void IsSameAs_CommitWhileTheRestWasBeingRead_IsFalse()
    {
        byte[] bytes = new byte[300];
        SqliteFileContents contents = SqliteFileContents.Of(new MemoryStream(bytes));

        SqliteFileContents current = SqliteFileContents.Of(new StreamChangedOnceRead([.. bytes]));

        CollectionAssert.AreEqual(contents.Digest, current.Digest);
        Assert.IsFalse(contents.IsSameAs(current));
    }

    /// <summary>A file whose change counter goes up as soon as its end has been read.</summary>
    private sealed class StreamChangedOnceRead : MemoryStream
    {
        private readonly byte[] bytes;

        internal StreamChangedOnceRead(byte[] bytes)
            : base(bytes)
        {
            this.bytes = bytes;
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            int read = base.Read(buffer, offset, count);
            if (Position == Length)
            {
                bytes[27] = 1;
            }

            return read;
        }
    }
}
