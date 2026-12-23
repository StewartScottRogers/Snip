using Snip.Fzf.Options;

namespace Snip.Fzf.Filter;

[TestClass]
public sealed class FzfFilterSettingsTests
{
    [TestMethod]
    public void From_EveryOption_IsCarriedOver()
    {
        FzfOptions options = FzfOptions.Default with
        {
            Sort = false,
            Tiebreak = [FzfTiebreak.Begin],
            Tac = true,
            Sync = true,
            Read0 = true,
            Print0 = true,
            PrintQuery = true,
            HeaderLines = 2,
            Tail = 9,
            WithNth = new FzfFieldSelection("1", [new FzfFieldRange(1, 1)]),
            AcceptNth = new FzfFieldSelection("2", [new FzfFieldRange(2, 2)]),
            Delimiter = ":",
            Ansi = true,
        };

        FzfFilterSettings settings = FzfFilterSettings.From(options);

        Assert.IsFalse(settings.Sort);
        CollectionAssert.AreEqual(new[] { FzfTiebreak.Begin }, settings.Tiebreak.ToArray());
        Assert.IsTrue(settings is { Tac: true, Sync: true, Read0: true, Print0: true, PrintQuery: true, HeaderLines: 2, Tail: 9, Ansi: true });
        Assert.AreEqual(new FzfFieldRange(1, 1), settings.WithNth.Single());
        Assert.AreEqual(new FzfFieldRange(2, 2), settings.AcceptNth.Single());
        Assert.AreEqual(":", settings.Delimiter.Literal);
    }

    [TestMethod]
    public void From_ATemplate_IsCarriedOverInPlaceOfRanges()
    {
        FzfOptions options = FzfOptions.Default with { WithNth = new FzfFieldSelection("{1}", null), AcceptNth = new FzfFieldSelection("{2}", null) };

        FzfFilterSettings settings = FzfFilterSettings.From(options);

        FzfFilterItem item = FzfFilterItem.Create(0, "a b"u8.ToArray(), settings);

        Assert.IsEmpty(settings.WithNth);
        Assert.IsEmpty(settings.AcceptNth);
        Assert.AreEqual("a", item.MatchText);
        CollectionAssert.AreEqual("b"u8.ToArray(), item.Printed);
    }

    [TestMethod]
    public void From_DefaultOptions_HasNoFields()
    {
        FzfFilterSettings settings = FzfFilterSettings.From(FzfOptions.Default);

        Assert.IsEmpty(settings.WithNth);
        Assert.IsEmpty(settings.AcceptNth);
        Assert.IsNull(settings.WithNthTemplate);
        Assert.IsNull(settings.AcceptNthTemplate);
        Assert.IsTrue(settings.Delimiter.IsAwk);
    }
}
