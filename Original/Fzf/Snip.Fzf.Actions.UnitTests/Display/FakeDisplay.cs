using Snip.Fzf.Session.Matching;

namespace Snip.Fzf.Actions.Display;

/// <summary>The finder's side of the display actions, with fzf's starting settings, recording what they asked for.</summary>
internal sealed class FakeDisplay : IFzfDisplaySettings, IFzfScreen, IFzfPrintQueue, IFzfRawSwitch
{
    public bool IsWrapped { get; set; }

    public bool IsWrappedByWord { get; set; }

    public bool IsMultiLine { get; set; }

    public bool IsHorizontallyScrolled { get; set; } = true;

    public bool IsHeaderShown { get; set; } = true;

    public bool IsFullScreen { get; set; }

    public bool IsZoomed { get; set; }

    public int PaneZooms { get; private set; }

    public int Redraws { get; private set; }

    public int Bells { get; private set; }

    public List<string> Printed { get; } = [];

    public bool IsRaw { get; set; }

    public FzfMatchResult Matches { get; set; } = FzfMatchResult.Empty;

    public FzfMatchResult AllItems { get; set; } = FzfMatchResult.Empty;

    /// <summary>Gets <c>$FZF_WRAP</c>, or <c>off</c> when fzf does not export it.</summary>
    public string Wrap => (IsWrapped, IsWrappedByWord) switch
    {
        (true, true) => "word",
        (true, false) => "char",
        (false, false) => "off",
        _ => throw new AssertFailedException("wrapping by word without wrapping"),
    };

    public void ToggleFloatingPaneZoom() => PaneZooms++;

    public void ClearAndRedraw() => Redraws++;

    public void RingBell() => Bells++;

    public void Add(string line) => Printed.Add(line);
}
