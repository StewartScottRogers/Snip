using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Render.Theme.FzfStylesMeasured;
using A = Snip.Fzf.Terminal.Model.CellAttributes;
using T = Snip.Fzf.Options.Typed.Theme.FzfTextAttributes;

namespace Snip.Fzf.Render.List;

[TestClass]
public sealed class FzfStyleMergeTests
{
    [TestMethod]
    [DataRow(T.Bold, T.Italic, T.Bold | T.Italic)]
    [DataRow(T.Bold, T.Regular | T.Italic, T.Italic)]
    [DataRow(T.Underline | T.UnderlineCurly, T.Underline | T.UnderlineDotted, T.Underline | T.UnderlineDotted)]
    public void Merge_TextAttributes_AddsOrReplacesAsFzfDoes(T under, T over, T merged)
    {
        T result = FzfStyleMerge.Merge(under, over);

        Assert.AreEqual(merged, result);
    }

    [TestMethod]
    [DataRow(A.Bold, T.Italic, A.Bold | A.Italic)]
    [DataRow(A.Bold, T.Regular | T.Dim, A.Dim)]
    public void Merge_DrawnAttributes_AddsOrReplacesAsFzfDoes(A under, T over, A merged)
    {
        A result = FzfStyleMerge.Merge(under, over);

        Assert.AreEqual(merged, result);
    }

    [TestMethod]
    public void MergeNonDefault_DefaultColours_KeepTheColoursUnder()
    {
        CellStyle merged = FzfStyleMerge.MergeNonDefault(Style(Ansi(1), Ansi(2), A.Bold), Style(Default, Default, A.Dim));

        Assert.AreEqual(Style(Ansi(1), Ansi(2), A.Bold | A.Dim), merged);
    }

    [TestMethod]
    public void Merge_Styles_TakesTheColoursOver()
    {
        CellStyle merged = FzfStyleMerge.Merge(Style(Ansi(1), Ansi(2), A.Bold), Style(Default, Ansi(3)));

        Assert.AreEqual(Style(Default, Ansi(3), A.Bold), merged);
    }

    [TestMethod]
    public void WithBackground_ColourAttribute_SetsTheBackgroundAndAddsTheAttributes()
    {
        CellStyle style = FzfStyleMerge.WithBackground(Style(Ansi(1)), new FzfColorAttribute(FzfColor.Ansi(238), T.Bold));

        Assert.AreEqual(Style(Ansi(1), Ansi(238), A.Bold), style);
    }

    [TestMethod]
    [DataRow(1, 0, A.None, false)]
    [DataRow(0, 2, A.None, true)]
    [DataRow(1, 0, A.Reverse, true)]
    [DataRow(0, 2, A.Reverse, false)]
    public void HasBackground_Style_LooksAtTheForegroundWhenReversed(int foreground, int background, A attributes, bool hasBackground)
    {
        CellStyle style = new(foreground == 0 ? Default : Ansi((byte)foreground), background == 0 ? Default : Ansi((byte)background), attributes);

        Assert.AreEqual(hasBackground, FzfStyleMerge.HasBackground(style));
    }
}
