using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search.SingleByteEncodings;

[TestClass]
public sealed class SingleByteEncodingSearchTests
{
    // Measured against rg 16.0.0: printf 'Bucure\xbati\nother\n' | rg -n -E iso-8859-16 'Bucureș' prints "1:București" (ș as UTF-8 C8 99), exit 0.
    [TestMethod]
    public void Search_Iso885916File_MatchesItsTranscodedText()
    {
        SearcherOptions options = new() { Encoding = SearchEncoding.FromLabel("iso-8859-16") };

        SearchEvent found = Search("Bucureș", options, [.. "Bucure"u8, 0xBA, .. "ti\nother\n"u8]).Single();

        Assert.AreEqual(1L, found.LineNumber);
        CollectionAssert.AreEqual("București\n"u8.ToArray(), found.Line.ToArray());
    }

    // Measured against rg 16.0.0: printf 'a\x80b\nc\n' | rg -n -E x-user-defined 'a\x{F780}b' prints "1:a" EF 9E 80 "b", exit 0.
    [TestMethod]
    public void Search_XUserDefinedFile_MatchesThePrivateUseCodePoint()
    {
        SearcherOptions options = new() { Encoding = SearchEncoding.FromLabel("x-user-defined") };

        SearchEvent found = Search("a\\x{F780}b", options, [(byte)'a', 0x80, (byte)'b', (byte)'\n', (byte)'c', (byte)'\n']).Single();

        CollectionAssert.AreEqual(new byte[] { (byte)'a', 0xEF, 0x9E, 0x80, (byte)'b', (byte)'\n' }, found.Line.ToArray());
    }

    // Measured against rg 16.0.0: rg -n -E iso-8859-14 'Bucureẃ' on the same bytes prints "1:Bucureẃti", exit 0: byte 0xBA is U+1E83 there.
    [TestMethod]
    public void Search_Iso885914File_DecodesTheSameByteDifferently()
    {
        SearcherOptions options = new() { Encoding = SearchEncoding.FromLabel("iso-8859-14") };

        SearchEvent found = Search("Bucureẃ", options, [.. "Bucure"u8, 0xBA, .. "ti\nother\n"u8]).Single();

        CollectionAssert.AreEqual("Bucureẃti\n"u8.ToArray(), found.Line.ToArray());
    }

    private static List<SearchEvent> Search(string pattern, SearcherOptions options, byte[] bytes) =>
        [.. new LineSearcher(RipgrepMatcher.Build(new MatcherOptions { Patterns = [pattern] }), options).Search(new MemoryStream(bytes))];
}
