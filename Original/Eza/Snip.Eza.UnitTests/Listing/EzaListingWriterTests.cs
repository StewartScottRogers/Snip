using Snip.Eza.Metadata;
using Snip.Eza.Sorting;

namespace Snip.Eza.Listing;

[TestClass]
public sealed class EzaListingWriterTests
{
    [TestMethod]
    public void IsGitIgnored_WhileGitIgnoreIsNotPorted_IsFalse()
    {
        Assert.IsFalse(EzaListingWriter.IsGitIgnored(new EzaEntry("a", new EntryMetadata(EntryKind.File, 0))));
    }
}
