using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Movement;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>The finder's side of the mouse handling: a computed layout, a preview of numbered lines and the exit request.</summary>
internal sealed class FakeMouseFinder(TerminalSize terminal, FzfLayoutSettings settings, FakeListViewport viewport, Func<int> count, Func<int> marks)
    : IFzfMouseScreen, IFzfMousePreview, IFzfExitRequests, IFzfDispatchState
{
    private int drawnOffset;

    public FzfLayoutSettings LayoutSettings { get; set; } = settings;

    public FzfScreenLayout Layout => FzfScreenLayout.Compute(terminal, LayoutSettings);

    public int SignColumns => 2;

    public int PromptColumns => 2;

    public int QueryScroll { get; set; }

    public int AverageItemLines => 1 + viewport.Gap;

    public int LineCount { get; set; } = 100;

    public int Offset { get; private set; }

    public bool Follows { get; private set; }

    public List<int> Sizes { get; } = [];

    public FzfExitRequest? ExitRequest { get; private set; }

    public string Query => string.Empty;

    public long MarksVersion => marks();

    public void DrawList() => drawnOffset = viewport.Offset;

    public int? ItemPositionAt(int line)
    {
        int position = drawnOffset + (line / (1 + viewport.Gap));
        bool isGap = line % (1 + viewport.Gap) != 0;
        return position >= count() ? null : isGap ? 0 : position;
    }

    public void ScrollBy(int lines) => Offset = Math.Clamp(Offset + lines, (int)LayoutSettings.Preview.HeaderLines, LineCount - 1);

    public void ScrollTo(int offset, bool follow) => (Offset, Follows) = (offset, follow);

    public void Resize(int size)
    {
        Sizes.Add(size);
        LayoutSettings = LayoutSettings with { Preview = LayoutSettings.Preview with { Size = FzfSize.Fixed(size) } };
    }

    public void RequestExit(FzfExitRequest request) => ExitRequest = request;
}
