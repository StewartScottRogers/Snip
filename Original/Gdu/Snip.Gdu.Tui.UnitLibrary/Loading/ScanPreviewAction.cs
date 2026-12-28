using Snip.Gdu.Tui.Actions;

namespace Snip.Gdu.Tui.Loading;

/// <summary>Tab during a scan: previews what the scan has found so far. It does nothing while there is nothing to copy.</summary>
internal sealed class ScanPreviewAction : IKeyAction
{
    /// <inheritdoc/>
    public void Run(TuiSession session)
    {
        if (session.RunningScan is ScanTreeLoad scan && scan.Findings?.Copy() is { } found)
        {
            scan.Preview = new ScanPreview(session, found);
        }
    }
}
