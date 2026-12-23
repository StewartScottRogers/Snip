using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>Every section on screens too small for them, where fzf's windows run past the terminal's edge: what does not fit is left out.</summary>
[TestClass]
public sealed class FzfSmallScreenTests
{
    [TestMethod]
    [DataRow("--layout=default")]
    [DataRow("--layout=reverse")]
    [DataRow("--layout=reverse-list")]
    [DataRow("--style=full")]
    [DataRow("--style=full", "--layout=reverse", "--header-first")]
    [DataRow("--info=inline-right", "--border")]
    [DataRow("--info=inline", "--list-border", "--header-border=inline")]
    [DataRow("--list-border", "--header-border=inline", "--header-lines-border=inline", "--footer-border=inline", "--header-label=HL", "--footer-label=FL", "--list-label=LL")]
    [DataRow("--layout=reverse-list", "--list-border", "--header-border=inline", "--footer-border=inline", "--preview=x", "--preview-window=down,5")]
    [DataRow("--info=right", "--margin=1", "--padding=1")]
    [DataRow("--style=full", "--preview=x", "--preview-window=up,5")]
    public void Paint_AnySmallScreen_KeepsTheCursorOnIt(params string[] arguments)
    {
        for (int columns = 1; columns <= 12; columns++)
        {
            for (int rows = 1; rows <= 12; rows++)
            {
                SectionPainting painting = new(columns, rows, [.. arguments, "--header=H1\nH2", "--header-lines=1", "--footer=F1\nF2"])
                {
                    Input = new FzfInputView("query", 5),
                    Info = new FzfInfoView(3, 10) { IsReading = true },
                    HeaderLines = [new FzfListItem("item")],
                };

                (ScreenFrame frame, FzfPaintedInput input) = painting.Paint();

                Assert.IsTrue(input.Cursor is null || (input.Cursor.Value.Row < frame.Size.Rows && input.Cursor.Value.Column < frame.Size.Columns), $"{columns} x {rows}: {input.Cursor}");
            }
        }
    }
}
