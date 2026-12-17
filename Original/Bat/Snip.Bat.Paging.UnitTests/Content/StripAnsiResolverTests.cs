using Snip.Bat.Paging.Content;

namespace Snip.Bat.Paging.Tests.Content;

/// <summary>Pins StripAnsiResolver to bat 0.27.0, measured with --strip-ansi on Plain Text and Rust syntaxes.</summary>
[TestClass]
public sealed class StripAnsiResolverTests
{
    [TestMethod]
    [DataRow(StripAnsiMode.Never, false, false, false)]
    [DataRow(StripAnsiMode.Always, false, true, true)]
    [DataRow(StripAnsiMode.Always, true, true, false)]
    [DataRow(StripAnsiMode.Auto, false, true, false)]
    [DataRow(StripAnsiMode.Auto, false, false, true)]
    [DataRow(StripAnsiMode.Auto, true, false, false)]
    public void Resolve_Mode_MatchesBat(StripAnsiMode mode, bool showNonprintable, bool isPlainTextSyntax, bool expected)
    {
        Assert.AreEqual(expected, StripAnsiResolver.Resolve(mode, showNonprintable, isPlainTextSyntax));
    }
}
