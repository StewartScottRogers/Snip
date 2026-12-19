using static Snip.Fzf.Render.Layout.FzfLayoutText;

namespace Snip.Fzf.Render.Layout;

/// <summary>
/// Section rectangles pinned from the screens fzf 0.76.0 drew. Measured on 2026-12-18 with the pinned fzf 0.76.0
/// (96b2a980, linux_amd64) in WSL under <c>script</c>, input <c>item01</c> to <c>item30</c>, Ctrl-C after 1.2 seconds:
/// <c>script -q -e -c "stty rows R cols C -onlcr; env -i PATH=/usr/bin:/bin SHELL=/bin/sh TERM=xterm-256color
/// FZF_DEFAULT_OPTS= ./fzf --no-color OPTIONS &lt; in.txt" /dev/null</c>, the bytes up to where fzf leaves its screen
/// replayed through <c>AnsiScreen</c>. A preview ran
/// <c>echo T$FZF_PREVIEW_TOP L$FZF_PREVIEW_LEFT C$FZF_PREVIEW_COLUMNS R$FZF_PREVIEW_LINES</c>, so its text window's
/// rectangle is on the screen. The comment by each case says where fzf drew each section (rows and columns from 0).
/// The layout format is <see cref="FzfLayoutText"/>'s.
/// </summary>
[TestClass]
public sealed class FzfScreenLayoutMeasuredTests
{
    [TestMethod]
    // Items on rows 0-21, the counter on 22, the prompt on 23: one list window holds both input lines.
    [DataRow("", 80, 24, "L [0,0,80,24]", 2)]
    // Items on rows 0-7, counter row 8, prompt row 9.
    [DataRow("", 40, 10, "L [0,0,40,10]", 2)]
    // Prompt row 0, counter row 1, item01 on row 2 and down to row 23.
    [DataRow("--layout=reverse", 80, 24, "L [0,0,80,24]", 2)]
    // Prompt row 0, counter row 1, items rows 2-9.
    [DataRow("--layout=reverse", 40, 10, "L [0,0,40,10]", 2)]
    // item01 on row 0 down to row 21, counter row 22, prompt row 23.
    [DataRow("--layout=reverse-list", 80, 24, "L [0,0,80,24]", 2)]
    // item01 row 0 to item08 row 7, counter row 8, prompt row 9.
    [DataRow("--layout=reverse-list", 40, 10, "L [0,0,40,10]", 2)]
    // Items rows 0-22, ">   < 30/30" on row 23: the counter shares the prompt line.
    [DataRow("--info=inline", 80, 24, "L [0,0,80,24]", 1)]
    // Items rows 0-8, prompt and counter on row 9.
    [DataRow("--info=inline", 40, 10, "L [0,0,40,10]", 1)]
    // Items rows 0-7, the separator on row 8, prompt and counter on row 9.
    [DataRow("--info=inline-right", 40, 10, "L [0,0,40,10]", 2)]
    // Items rows 0-7, a bare separator on row 8, prompt row 9.
    [DataRow("--info=hidden", 40, 10, "L [0,0,40,10]", 2)]
    // Items rows 0-7, separator and right-aligned counter on row 8, prompt row 9.
    [DataRow("--info=right", 40, 10, "L [0,0,40,10]", 2)]
    // Items rows 0-9, no prompt or counter.
    [DataRow("--no-input", 40, 10, "L [0,0,40,10]", 0)]
    public void Compute_LayoutAndInfo_KeepsTheInputInTheList(string options, int columns, int rows, string expected, int inputLines)
    {
        FzfScreenLayout layout = LayoutOf(options, columns, rows);

        Assert.AreEqual(expected, Describe(layout));
        Assert.AreEqual(inputLines, layout.InputLines);
        Assert.AreEqual(inputLines, layout.InputLinesInList);
        Assert.AreEqual(0, layout.HeaderLinesInList);
    }

    [TestMethod]
    // Items rows 0-20, H on row 21 between the list and the counter (22) and prompt (23).
    [DataRow("--header=H", 80, 24, "L [0,0,80,24]", 1)]
    // Items rows 0-6, H row 7, counter row 8, prompt row 9.
    [DataRow("--header=H", 40, 10, "L [0,0,40,10]", 1)]
    // Prompt row 0, counter row 1, H row 2, items rows 3-9.
    [DataRow("--header=H --layout=reverse", 40, 10, "L [0,0,40,10]", 1)]
    // Items rows 0-5, item02 and item01 as header lines on rows 6-7, counter row 8, prompt row 9.
    [DataRow("--header-lines=2", 40, 10, "L [0,0,40,10]", 2)]
    public void Compute_HeaderInTheList_GivesItNoWindow(string options, int columns, int rows, string expected, int headerLinesInList)
    {
        FzfScreenLayout layout = LayoutOf(options, columns, rows);

        Assert.AreEqual(expected, Describe(layout));
        Assert.AreEqual(headerLinesInList, layout.HeaderLinesInList);
    }

    [TestMethod]
    // Items rows 0-20, counter row 21, prompt row 22, H on the last row 23.
    [DataRow("--header=H --header-first", 80, 24, "L [0,0,80,21] I [21,0,80,2] H [23,0,80,1]")]
    // Items rows 0-6, counter row 7, prompt row 8, H row 9.
    [DataRow("--header=H --header-first", 40, 10, "L [0,0,40,7] I [7,0,40,2] H [9,0,40,1]")]
    // H row 0, prompt row 1, counter row 2, items rows 3-9.
    [DataRow("--header=H --header-first --layout=reverse", 40, 10, "L [3,0,40,7] I [1,0,40,2] H [0,0,40,1]")]
    // Items rows 0-5, counter row 6, prompt row 7, item02 and item01 rows 8-9.
    [DataRow("--header-lines=2 --header-first", 40, 10, "L [0,0,40,6] I [6,0,40,2] HL [8,0,40,2]")]
    // Items rows 0-4, header lines rows 5-6, counter row 7, prompt row 8, H row 9.
    [DataRow("--header=H --header-lines=2 --header-first", 40, 10, "L [0,0,40,5] I [7,0,40,2] H [9,0,40,1] HL [5,0,40,2]")]
    // H row 0, the input's box rows 1-4 (prompt row 2, counter row 3), items rows 5-9.
    [DataRow("--header=H --header-first --input-border --layout=reverse", 40, 10, "L [5,0,40,5] I [1,0,40,4]/[2,2,37,2]:Rounded H [0,0,40,1]")]
    public void Compute_HeaderFirst_PutsTheHeaderPastTheInput(string options, int columns, int rows, string expected)
    {
        Assert.AreEqual(expected, Describe(LayoutOf(options, columns, rows)));
    }

    [TestMethod]
    // List columns 0-39 (scroll bar column 38), preview box columns 40-79 rows 0-23; preview said T1 L42 C36 R22.
    [DataRow("--preview=x", 80, 24, "L [0,0,40,24] P [0,40,40,24]/[1,42,36,22]:Rounded")]
    // List columns 0-19, preview box columns 20-39; T1 L22 C16 R8.
    [DataRow("--preview=x", 40, 10, "L [0,0,20,10] P [0,20,20,10]/[1,22,16,8]:Rounded")]
    // Preview box columns 0-39, a blank column 40, list from column 41; T1 L2 C36 R22.
    [DataRow("--preview=x --preview-window=left", 80, 24, "L [0,41,39,24] P [0,0,40,24]/[1,2,36,22]:Rounded")]
    // Preview box columns 0-19, list from column 21; T1 L2 C16 R8.
    [DataRow("--preview=x --preview-window=left", 40, 10, "L [0,21,19,10] P [0,0,20,10]/[1,2,16,8]:Rounded")]
    // Preview box rows 0-11, items rows 12-21, counter 22, prompt 23; T1 L2 C76 R10.
    [DataRow("--preview=x --preview-window=up", 80, 24, "L [12,0,80,12] P [0,0,80,12]/[1,2,76,10]:Rounded")]
    // Preview box rows 0-4, items rows 5-7, counter 8, prompt 9; T1 L2 C36 R3.
    [DataRow("--preview=x --preview-window=up", 40, 10, "L [5,0,40,5] P [0,0,40,5]/[1,2,36,3]:Rounded")]
    // Items rows 0-9, counter 10, prompt 11, preview box rows 12-23; T13 L2 C76 R10.
    [DataRow("--preview=x --preview-window=down", 80, 24, "L [0,0,80,12] P [12,0,80,12]/[13,2,76,10]:Rounded")]
    // Items rows 0-2, counter 3, prompt 4, preview box rows 5-9; T6 L2 C36 R3.
    [DataRow("--preview=x --preview-window=down", 40, 10, "L [0,0,40,5] P [5,0,40,5]/[6,2,36,3]:Rounded")]
    public void Compute_PreviewAtEachPosition_SplitsTheScreenAsFzf(string options, int columns, int rows, string expected)
    {
        Assert.AreEqual(expected, Describe(LayoutOf(options, columns, rows)));
    }

    [TestMethod]
    // Preview box columns 56-79; T1 L58 C20 R22: 20 columns of text are the border's 4 and 20 more.
    [DataRow("--preview=x --preview-window=right:20", 80, 24, "L [0,0,56,24] P [0,56,24,24]/[1,58,20,22]:Rounded")]
    // Preview box rows 0-4; T1 L2 C76 R3.
    [DataRow("--preview=x --preview-window=up:3", 80, 24, "L [5,0,80,19] P [0,0,80,5]/[1,2,76,3]:Rounded")]
    // Preview box columns 0-23, list from column 25; T1 L2 C20 R22.
    [DataRow("--preview=x --preview-window=left:30%", 80, 24, "L [0,25,55,24] P [0,0,24,24]/[1,2,20,22]:Rounded")]
    // Items rows 0-3, counter 4, prompt 5, preview box rows 6-9; T7 L2 C36 R2.
    [DataRow("--preview=x --preview-window=down:40%", 40, 10, "L [0,0,40,6] P [6,0,40,4]/[7,2,36,2]:Rounded")]
    // 40 columns on the right are under the threshold of 60: the preview goes up at 40%, rows 0-8; T1 L2 C76 R7.
    [DataRow("--preview=x --preview-window=right,50%,<60(up,40%)", 80, 24, "L [9,0,80,15] P [0,0,80,9]/[1,2,76,7]:Rounded")]
    // Up at 40%, rows 0-3; T1 L2 C36 R2.
    [DataRow("--preview=x --preview-window=right,50%,<60(up,40%)", 40, 10, "L [4,0,40,6] P [0,0,40,4]/[1,2,36,2]:Rounded")]
    // Items rows 0-2, preview box rows 3-7 (T4 L2 C36 R3), counter row 8 without its separator, prompt row 9.
    [DataRow("--preview=x --preview-window=next", 40, 10, "L [0,0,40,3] I [8,0,40,2] P [3,0,40,5]/[4,2,36,3]:Rounded")]
    // Prompt row 0, counter row 1, preview box rows 2-6 (T3 L2 C36 R3), H row 7, items rows 8-9.
    [DataRow("--preview=x --preview-window=next --layout=reverse --header=H", 40, 10, "L [7,0,40,3] I [0,0,40,2] P [2,0,40,5]/[3,2,36,3]:Rounded")]
    // Hidden: the list takes the whole screen, items rows 0-7.
    [DataRow("--preview=x --preview-window=hidden", 40, 10, "L [0,0,40,10]")]
    // A line under the preview on row 4, its text rows 0-3 from column 0 (T0 L0 C39 R4), the scroll bar's column left free.
    [DataRow("--preview=x --preview-window=up,border-line --info=inline", 40, 10, "L [5,0,40,5] P [0,0,40,5]/[0,0,39,4]:Bottom")]
    public void Compute_PreviewSizesAndAlternatives_PlaceThePreviewAsFzf(string options, int columns, int rows, string expected)
    {
        Assert.AreEqual(expected, Describe(LayoutOf(options, columns, rows)));
    }

    [TestMethod]
    // Box rows 0-23 columns 0-79; items from row 1 column 2, the scroll bar on column 76 beside the right side.
    [DataRow("--border", 80, 24, "B [0,0,80,24]/[1,2,76,22]:Rounded L [1,2,77,22]")]
    // Box rows 0-9; items rows 1-6, counter row 7, prompt row 8.
    [DataRow("--border", 40, 10, "B [0,0,40,10]/[1,2,36,8]:Rounded L [1,2,37,8]")]
    // Box rows 0-9; prompt row 1, the preview box columns 20-37 inside it (T2 L22 C14 R6), items from row 3.
    [DataRow("--preview=x --layout=reverse --border", 40, 10, "B [0,0,40,10]/[1,2,36,8]:Rounded L [1,2,18,8] P [1,20,18,8]/[2,22,14,6]:Rounded")]
    // Sides on columns 0 and 39; the preview box columns 20-37 (T1 L22 C14 R8).
    [DataRow("--preview=x --border=vertical", 40, 10, "B [0,0,40,10]/[0,2,36,10]:Vertical L [0,2,18,10] P [0,20,18,10]/[1,22,14,8]:Rounded")]
    // The list's box rows 0-20, the input's box rows 21-23 with the prompt and counter on row 22.
    [DataRow("--style=full", 80, 24, "L [0,0,80,21]/[1,2,77,19]:Rounded I [21,0,80,3]/[22,2,77,1]:Rounded")]
    // The list's box rows 0-6, the input's rows 7-9.
    [DataRow("--style=full", 40, 10, "L [0,0,40,7]/[1,2,37,5]:Rounded I [7,0,40,3]/[8,2,37,1]:Rounded")]
    // Columns 0-39: footer box rows 0-2, list box 3-17, header box 18-20, input box 21-23; preview box columns 40-79 (T1 L42 C36 R22).
    [DataRow("--style=full --preview=x --header=H --footer=F", 80, 24, "L [3,0,40,15]/[4,2,37,13]:Rounded I [21,0,40,3]/[22,2,37,1]:Rounded H [18,0,40,3]/[19,2,37,1]:Rounded F [0,0,40,3]/[1,2,37,1]:Rounded P [0,40,40,24]/[1,42,36,22]:Rounded")]
    // Footer box rows 0-2, the list's box one row (3) with only its bottom, header box 4-6, input box 7-9; preview T1 L22 C16 R8.
    [DataRow("--style=full --preview=x --header=H --footer=F", 40, 10, "L [3,0,20,1]/[4,2,17,0]:Rounded I [7,0,20,3]/[8,2,17,1]:Rounded H [4,0,20,3]/[5,2,17,1]:Rounded F [0,0,20,3]/[1,2,17,1]:Rounded P [0,20,20,10]/[1,22,16,8]:Rounded")]
    // Input box rows 0-2, header box 3-5, the list's box one row (6), footer box 7-9.
    [DataRow("--style=full --header=H --footer=F --layout=reverse", 40, 10, "L [6,0,40,1]/[7,2,37,0]:Rounded I [0,0,40,3]/[1,2,37,1]:Rounded H [3,0,40,3]/[4,2,37,1]:Rounded F [7,0,40,3]/[8,2,37,1]:Rounded")]
    public void Compute_BorderAndFullStyle_BoxesEachSectionAsFzf(string options, int columns, int rows, string expected)
    {
        Assert.AreEqual(expected, Describe(LayoutOf(options, columns, rows)));
    }

    [TestMethod]
    // F on row 0, its line on row 1, items rows 2-7, counter row 8, prompt row 9.
    [DataRow("--footer=F", 40, 10, "L [2,0,40,8] F [0,0,40,2]/[0,0,40,1]:Bottom")]
    // Footer box rows 0-2, items rows 3-7.
    [DataRow("--footer=F --footer-border", 40, 10, "L [3,0,40,7] F [0,0,40,3]/[1,2,37,1]:Rounded")]
    // Items rows 0-5, the input's box rows 6-9 (counter row 7, prompt row 8); an empty header window sits on row 6.
    [DataRow("--input-border", 40, 10, "L [0,0,40,6] I [6,0,40,4]/[7,2,37,2]:Rounded H [6,0,40,0]")]
    // The list's box rows 0-9 holding the items, counter (row 7) and prompt (row 8).
    [DataRow("--list-border", 40, 10, "L [0,0,40,10]/[1,2,37,8]:Rounded")]
    // The finder's box rows 0-9: an empty list, the header box rows 1-4 (item01 row 2, H row 3), the input box rows 5-8.
    [DataRow("--border --list-border --input-border --header=H --header-border --header-lines=1 --footer=F", 40, 10, "B [0,0,40,10]/[1,2,36,8]:Rounded L [1,2,36,0]/[2,4,33,0]:Rounded I [5,2,36,4]/[6,4,33,2]:Rounded H [1,2,36,4]/[2,4,33,2]:Rounded F [1,2,36,0]/[1,2,35,0]:Bottom")]
    // Sharp box rows 1-22 columns 2-77; preview box columns 5-33 (T4 L7 C25 R16); from column 34: F row 3, its line row 4,
    // item01 row 5, list box rows 6-13, header box 14-16, input box 17-20.
    [DataRow("--border=sharp --margin=1,2 --padding=1 --list-border --input-border --header=H --header-border --header-lines=1 --footer=F --layout=reverse-list --preview=x --preview-window=left:25", 80, 24, "B [1,2,76,22]/[3,5,70,18]:Sharp L [6,34,41,8]/[7,36,38,6]:Rounded I [17,34,41,4]/[18,36,38,2]:Rounded H [14,34,41,3]/[15,36,38,1]:Rounded HL [5,34,41,1]/[5,34,40,1] F [3,34,41,2]/[3,34,40,1]:Bottom P [3,5,29,18]/[4,7,25,16]:Rounded")]
    public void Compute_SectionBorders_PlaceEachSectionAsFzf(string options, int columns, int rows, string expected)
    {
        Assert.AreEqual(expected, Describe(LayoutOf(options, columns, rows)));
    }

    [TestMethod]
    // The list's box rows 0-7: F row 1, a separator row 2, items rows 3-4, a separator row 5, H row 6; the input below,
    // indented two columns (prompt row 9).
    [DataRow("--list-border --header=H --header-border=inline --footer=F --footer-border=inline", "L [0,0,40,8]/[3,2,37,2]:Rounded I [8,0,40,2]/[8,2,38,2] H [5,0,40,2]/[6,2,37,1]:Inline F [1,0,40,2]/[1,2,37,1]:Inline")]
    // Prompt row 0, counter row 1, the list's box rows 2-9: H row 3, item01 row 4, a separator row 5, items rows 6-8.
    [DataRow("--list-border --header=H --header-border=inline --header-lines=1 --layout=reverse", "L [2,0,40,8]/[6,2,37,3]:Rounded I [0,0,40,2]/[0,2,38,2] H [3,0,40,3]/[3,2,37,2]:Inline")]
    public void Compute_InlineSections_SitInsideTheListBorder(string options, string expected)
    {
        Assert.AreEqual(expected, Describe(LayoutOf(options, 40, 10)));
    }

    [TestMethod]
    // 50% of 24 is 12, the least --min-height=10+ allows: items rows 0-9, counter 10, prompt 11.
    [DataRow("--height=50%", 80, 24, "L [0,0,80,12]")]
    // 20% is 4 lines, raised to 12 by --min-height=10+.
    [DataRow("--height=20%", 80, 24, "L [0,0,80,12]")]
    // --min-height=4 without + keeps the 4 lines: items rows 0-1, counter 2, prompt 3.
    [DataRow("--height=20% --min-height=4", 80, 24, "L [0,0,80,4]")]
    // Five lines: items rows 0-2, counter 3, prompt 4.
    [DataRow("--height=5", 80, 24, "L [0,0,80,5]")]
    // Ten rows less three: items rows 0-4, counter 5, prompt 6.
    [DataRow("--height=-3", 40, 10, "L [0,0,40,7]")]
    // Prompt row 0, counter row 1, items rows 2-5.
    [DataRow("--height=6 --layout=reverse", 40, 10, "L [0,0,40,6]")]
    // 30% is 7, raised to 14 by the border's two lines: box rows 0-13.
    [DataRow("--height=30% --border", 80, 24, "B [0,0,80,14]/[1,2,76,12]:Rounded L [1,2,77,12]")]
    // 40% is 9, raised to 24 by a preview above: preview box rows 0-11 (T1 L2 C76 R10), items rows 12-21.
    [DataRow("--height=40% --preview=x --preview-window=up", 80, 24, "L [12,0,80,12] P [0,0,80,12]/[1,2,76,10]:Rounded")]
    // 16 rows: fzf counts two border lines for the header lines; item02 and item01 rows 12-13, counter 14, prompt 15.
    [DataRow("--height=20% --header-lines=2", 80, 24, "L [0,0,80,16]")]
    // 14 rows with a phantom border: items rows 0-9, header lines rows 10-11, counter 12, prompt 13.
    [DataRow("--height=20% --header-lines=2 --header-lines-border=none", 80, 24, "L [0,0,80,10] I [12,0,80,2] HL [10,0,80,2]")]
    public void Compute_Height_LaysOutTheRowsFzfTakes(string options, int columns, int rows, string expected)
    {
        Assert.AreEqual(expected, Describe(LayoutOf(options, columns, rows)));
    }

    [TestMethod]
    // A line on row 5 above the preview's text rows 6-9 (T6 L0 C39 R4).
    [DataRow("--preview=x --preview-window=down,border-line", "L [0,0,40,5] P [5,0,40,5]/[6,0,39,4]:Top")]
    // The preview's text columns 0-17 (T0 L0 C18 R10), a line on column 19, the list from column 21.
    [DataRow("--preview=x --preview-window=left,border-line", "L [0,21,19,10] P [0,0,20,10]/[0,0,18,10]:Right")]
    // A line on column 20, the preview's text from column 22 (T0 L22 C17 R10).
    [DataRow("--preview=x --preview-window=right,border-line", "L [0,0,20,10] P [0,20,20,10]/[0,22,17,10]:Left")]
    // Items rows 0-2, a line on row 3, the preview's text rows 4-7 (T4 L0 C39 R4), counter row 8, prompt row 9.
    [DataRow("--preview=x --preview-window=next,border-line", "L [0,0,40,3] I [8,0,40,2] P [3,0,40,5]/[4,0,39,4]:Top")]
    // Prompt row 0, counter row 1, the preview's text rows 2-5 (T2 L0 C39 R4), a line on row 6, items rows 7-9.
    [DataRow("--preview=x --preview-window=next,border-line --layout=reverse", "L [7,0,40,3] I [0,0,40,2] P [2,0,40,5]/[2,0,39,4]:Bottom")]
    // The preview's text rows 3-7 without a border (T3 L0 C39 R5).
    [DataRow("--preview=x --preview-window=next,border-none", "L [0,0,40,3] I [8,0,40,2] P [3,0,40,5]/[3,0,39,5]")]
    // Hidden at next: items rows 0-7, counter (with its separator) row 8, prompt row 9.
    [DataRow("--preview=x --preview-window=next,hidden", "L [0,0,40,8] I [8,0,40,2]")]
    // A size of 0 hides the preview at any width: items rows 0-7.
    [DataRow("--preview=x --preview-window=right,0,<60(up,40%)", "L [0,0,40,10]")]
    // Below the threshold the hidden alternative applies: no preview.
    [DataRow("--preview=x --preview-window=right,50%,<60(up,40%,hidden)", "L [0,0,40,10]")]
    // The finder's box rows 0-9; the preview's box rows 1-8 columns 2-19 (T2 L4 C14 R6), the list from column 21.
    [DataRow("--preview=x --preview-window=left --border", "B [0,0,40,10]/[1,2,36,8]:Rounded L [1,21,18,8] P [1,2,18,8]/[2,4,14,6]:Rounded")]
    // The finder's box rows 0-9; the preview's box rows 1-3 (T2 L4 C32 R1), items rows 4-6, counter 7, prompt 8.
    [DataRow("--preview=x --preview-window=up --border", "B [0,0,40,10]/[1,2,36,8]:Rounded L [4,2,36,5] P [1,2,36,3]/[2,4,32,1]:Rounded")]
    // A border on the preview's right: the scroll bar keeps no column (T1 L22 C16 R8).
    [DataRow("--preview=x --no-scrollbar", "L [0,0,20,10] P [0,20,20,10]/[1,22,16,8]:Rounded")]
    // item01 and item02 on rows 0-1, prompt row 2, counter row 3, items rows 4-9.
    [DataRow("--header-lines=2 --header-first --layout=reverse", "L [4,0,40,6] I [2,0,40,2] HL [0,0,40,2]")]
    // item01 and item02 on rows 0-1, items rows 2-7, counter row 8, prompt row 9.
    [DataRow("--header-lines=2 --header-first --layout=reverse-list", "L [2,0,40,6] I [8,0,40,2] HL [0,0,40,2]")]
    // Items rows 0-6, counter row 7, prompt row 8, H row 9.
    [DataRow("--header=H --header-first --layout=reverse-list", "L [0,0,40,7] I [7,0,40,2] H [9,0,40,1]")]
    // Items rows 0-4, the input's box rows 5-8, H row 9.
    [DataRow("--header=H --header-first --layout=reverse-list --input-border", "L [0,0,40,5] I [5,0,40,4]/[6,2,37,2]:Rounded H [9,0,40,1]")]
    // Items rows 0-4, the header's box rows 5-7, counter row 8 without a separator, prompt row 9.
    [DataRow("--header=H --header-border", "L [0,0,40,5] I [8,0,40,2] H [5,0,40,3]/[6,2,37,1]:Rounded")]
    // Prompt row 0, counter row 1, the header's box rows 2-4, items rows 5-9.
    [DataRow("--header=H --header-border --layout=reverse", "L [5,0,40,5] I [0,0,40,2] H [2,0,40,3]/[3,2,37,1]:Rounded")]
    // The finder's box; items rows 1-3, the header's box rows 4-6, counter row 7, prompt row 8.
    [DataRow("--border --header=H --header-border", "B [0,0,40,10]/[1,2,36,8]:Rounded L [1,2,36,3] I [7,2,36,2] H [4,2,36,3]/[5,4,33,1]:Rounded")]
    // Items rows 0-6, a line on row 7, counter row 8, prompt row 9.
    [DataRow("--input-border=line", "L [0,0,40,7] I [7,0,40,3]/[8,0,40,2]:Top H [7,0,40,0]")]
    // Prompt row 0, counter row 1, a line on row 2, items rows 3-9.
    [DataRow("--input-border=line --layout=reverse", "L [3,0,40,7] I [0,0,40,3]/[0,0,40,2]:Bottom H [3,0,40,0]")]
    // Without a list border an inline header is a line: items rows 0-5, a line on row 6, H row 7.
    [DataRow("--header=H --header-border=inline", "L [0,0,40,6] I [8,0,40,2] H [6,0,40,2]/[7,0,40,1]:Top")]
    // The list's box rows 0-7: items rows 1-2, a separator row 3, item01 row 4, a separator row 5, H row 6.
    [DataRow("--list-border --header=H --header-lines=1 --header-border=inline --header-lines-border=inline", "L [0,0,40,8]/[1,2,37,2]:Rounded I [8,0,40,2]/[8,2,38,2] H [5,0,40,2]/[6,2,37,1]:Inline HL [3,0,40,2]/[4,2,37,1]:Inline")]
    // "-=-=..." on row 8 with --info=hidden.
    [DataRow("--separator=-= --info=hidden", "L [0,0,40,10]")]
    public void Compute_MoreSectionCases_PlaceEachSectionAsFzf(string options, string expected)
    {
        Assert.AreEqual(expected, Describe(LayoutOf(options, 40, 10)));
    }

    [TestMethod]
    public void Compute_NoSeparatorWithInlineRightInfo_TakesOneInputLine()
    {
        // Items rows 0-8, prompt and counter on row 9.
        FzfScreenLayout layout = LayoutOf("--no-separator --info=inline-right", 40, 10);

        Assert.AreEqual("L [0,0,40,10]", Describe(layout));
        Assert.AreEqual(1, layout.InputLines);
    }

    [TestMethod]
    public void Compute_InlineSectionsWithNoRoom_GiveEmptyWindows()
    {
        // 10 columns by 5 rows: the list's box rows 0-2 with one item on row 1; no H or F; counter row 3, prompt row 4.
        FzfScreenLayout layout = LayoutOf("--list-border --header=H --header-border=inline --footer=F --footer-border=inline", 10, 5);

        Assert.AreEqual("L [0,0,10,3]/[1,2,7,1]:Rounded I [3,0,10,2]/[3,2,8,2] H [2,2,7,0]:Inline F [1,2,7,0]:Inline", Describe(layout));
    }

    [TestMethod]
    // 100% is full screen: fzf took the alternate screen.
    [DataRow("--height=100%", 40, 10, "L [0,0,40,10]")]
    // ~50% with more items than fit takes its most, 12 rows.
    [DataRow("--height=~50%", 80, 24, "L [0,0,80,12]")]
    // 24 less 20% is 19 rows: items rows 0-16, counter 17, prompt 18.
    [DataRow("--height=-20%", 80, 24, "L [0,0,80,19]")]
    // 10 rows: items only.
    [DataRow("--height=20% --no-input", 80, 24, "L [0,0,80,10]")]
    // Margin row 0, padding row 1, items rows 2-10, header lines box 11-13, header box 14-16, input box 17-20, padding and margin below.
    [DataRow("--height=20% --input-border --header=H --header-border --header-lines=1 --header-lines-border --margin=1 --padding=1,0,2,0", 80, 24, "L [2,1,78,9] I [17,1,78,4]/[18,3,75,2]:Rounded H [14,1,78,3]/[15,3,75,1]:Rounded HL [11,1,78,3]/[12,3,75,1]:Rounded")]
    // The preview's text rows 0-9 (T0 L0 C79 R10), a line on row 10, items rows 11-20, counter 21, prompt 22.
    [DataRow("--height=20% --preview=x --preview-window=up,border-line", 80, 24, "L [11,0,80,12] P [0,0,80,11]/[0,0,79,10]:Bottom")]
    // 12 rows: items rows 0-8, a line on row 9, counter row 10, prompt row 11.
    [DataRow("--height=20% --input-border=line", 80, 24, "L [0,0,80,9] I [9,0,80,3]/[10,0,80,2]:Top H [9,0,80,0]")]
    // 14 rows: the list's box rows 0-13 with H on row 11 and the prompt on row 12.
    [DataRow("--height=20% --list-border --header=H --separator= --info=hidden", 80, 24, "L [0,0,80,14]/[1,2,77,12]:Rounded")]
    // 12 rows: "xxx..." on row 10, prompt row 11.
    [DataRow("--height=20% --separator=x --info=hidden", 80, 24, "L [0,0,80,12]")]
    // 12 rows, a percentage margin adding none: a row and 8 columns of margin, items from row 1 column 8, prompt row 10.
    [DataRow("--height=20% --margin=10%", 80, 24, "L [1,8,64,10]")]
    // 5 rows: the box rows 0-4, item01 row 1, counter row 2, prompt row 3.
    [DataRow("--height=5 --border", 80, 24, "B [0,0,80,5]/[1,2,76,3]:Rounded L [1,2,77,3]")]
    // The preview's box rows 0-4 (T1 L2 C36 R3), items rows 5-9 without an input.
    [DataRow("--no-input --preview=x --preview-window=up", 40, 10, "L [5,0,40,5] P [0,0,40,5]/[1,2,36,3]:Rounded")]
    // A size of 0 and no alternative: no preview, items rows 0-7.
    [DataRow("--preview=x --preview-window=0", 40, 10, "L [0,0,40,10]")]
    public void Compute_MoreHeights_LaysOutTheRowsFzfTakes(string options, int columns, int rows, string expected)
    {
        Assert.AreEqual(expected, Describe(LayoutOf(options, columns, rows)));
    }

    [TestMethod]
    // fzf drew ">" on its one row.
    [DataRow("", "L [0,0,10,1]")]
    // fzf drew "╰───╯╰───╯": the bottoms of the input's box and of the preview's.
    [DataRow("--preview=x --style=full", "L [0,0,5,0]/[1,2,2,0]:Rounded I [0,0,5,1]/[1,2,2,0]:Rounded P [0,5,5,1]/[1,7,1,0]:Rounded")]
    // fzf drew "╰────────╯", the border's bottom.
    [DataRow("--layout=reverse --border", "B [0,0,10,1]/[1,2,6,0]:Rounded L [1,2,7,0]")]
    // fzf drew "╰────────╯", the input box's bottom.
    [DataRow("--header=H --input-border --header-lines=2", "L [0,0,10,0] I [0,0,10,1]/[1,2,7,0]:Rounded H [0,0,10,0]")]
    public void Compute_OneRowTenColumns_LaysOutWithoutAnException(string options, string expected)
    {
        Assert.AreEqual(expected, Describe(LayoutOf(options, 10, 1)));
    }
}
