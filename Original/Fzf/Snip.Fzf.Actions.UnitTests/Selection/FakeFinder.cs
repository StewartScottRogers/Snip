using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Actions.Selection;

/// <summary>The finder's side of the selection actions, recording what they asked for.</summary>
internal sealed class FakeFinder : IFzfExitRequests, IFzfSearchSwitches, IFzfInputSwitch, IFzfPreviewWindowSwitch, IFzfItemExclusion, IFzfSourceProgress, IFzfListLayout, IFzfDispatchState
{
    public List<FzfExitRequest> ExitRequests { get; } = [];

    public FzfExitRequest? ExitRequest => ExitRequests.SingleOrDefault();

    public bool IsSorted { get; set; } = true;

    public bool IsSearchPaused { get; set; }

    public int Searches { get; private set; }

    public bool IsInputHidden { get; set; }

    public bool IsPreviewShown { get; set; }

    public List<IReadOnlyList<int>> Exclusions { get; } = [];

    public bool IsReading { get; set; }

    public FzfLayout Layout { get; set; } = FzfLayout.Default;

    public string Query { get; set; } = string.Empty;

    public long MarksVersion { get; set; }

    public void RequestExit(FzfExitRequest request) => ExitRequests.Add(request);

    public void SearchAgain() => Searches++;

    public void HidePreview() => IsPreviewShown = false;

    public void Exclude(IReadOnlyList<int> itemIndexes) => Exclusions.Add(itemIndexes);
}
