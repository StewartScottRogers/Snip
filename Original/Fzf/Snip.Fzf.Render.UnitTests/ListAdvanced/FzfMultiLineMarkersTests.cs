namespace Snip.Fzf.Render.ListAdvanced;

[TestClass]
public sealed class FzfMultiLineMarkersTests
{
    [TestMethod]
    [DataRow(null, null, "┃", "╻", "┃", "╹")]
    [DataRow("ab", null, "ab", "╻ ", "┃ ", "╹ ")]
    [DataRow("", null, "", "", "", "")]
    [DataRow(null, "", "", "", "", "")]
    [DataRow("x", "", "x", " ", " ", " ")]
    [DataRow(null, "ABCDEF", "┃ ", "AB", "CD", "EF")]
    [DataRow("ab", "123", "ab", "1 ", "2 ", "3 ")]
    [DataRow(null, "日本語", "┃ ", "日", "本", "語")]
    [DataRow(null, "a日日b", "┃  ", "a日", "日 ", "b  ")]
    public void Resolve_Signs_AreEquallyWide(string? marker, string? multiLineMarker, string single, string top, string middle, string bottom)
    {
        (string resolved, FzfMultiLineMarkers markers) = FzfMultiLineMarkers.Resolve(marker, multiLineMarker, "┃", FzfMultiLineMarkers.Unicode);

        Assert.AreEqual(single, resolved);
        Assert.AreEqual(new FzfMultiLineMarkers(top, middle, bottom), markers);
    }

    [TestMethod]
    public void Resolve_CharacterWithNoColumnsAfterTheLastPart_IsLeftOut()
    {
        (_, FzfMultiLineMarkers markers) = FzfMultiLineMarkers.Resolve(null, "abc\u200b", "┃", FzfMultiLineMarkers.Unicode);

        Assert.AreEqual("a", markers.Top);
        Assert.AreEqual("b", markers.Middle);
        Assert.StartsWith("c", markers.Bottom);
    }
}
