using Snip.Fzf.Actions.Display;
using Snip.Fzf.Actions.Transform;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Finder.Settings;

[assembly: FzfFinderPart<FzfSettingsPart>]

namespace Snip.Fzf.Finder.Settings;

/// <summary>
/// The finder's options as actions change them at run time: the <c>change-*</c>, <c>transform-*</c> and
/// <c>bg-transform-*</c> settings, the display switches, and the <c>--info-command</c> counter.
/// </summary>
internal sealed class FzfSettingsPart : FzfFinderPart
{
    private FzfFinderSession session = null!;
    private FzfBackgroundTransforms transforms = null!;
    private Task receiving = Task.CompletedTask;
    private readonly CancellationTokenSource stopping = new();

    /// <inheritdoc/>
    public override void Attach(FzfFinderSession session)
    {
        this.session = session;
        FzfRunTimeSettings settings = new(session);
        session.Services.Provide<IFzfSettingsService>(settings);
        session.Services.Provide<IFzfDisplaySettings>(new FzfDisplaySwitches(session.Display));
        session.Display.DescribeInfo = new FzfInfoCommand(session, settings).DescribeAsync;
        transforms = new FzfBackgroundTransforms(session.Request.ProcessRunner);
        session.Services.Provide(transforms);
    }

    /// <inheritdoc/>
    public override void Show() => receiving = ReceiveAsync();

    /// <inheritdoc/>
    public override ValueTask AfterRoundAsync(CancellationToken cancellationToken)
    {
        transforms.StartQueued();
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public override async ValueTask StopAsync()
    {
        transforms.Cancel();
        await stopping.CancelAsync();
        await receiving.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        stopping.Dispose();
    }

    // Commands end on other threads; each result is a round of its own on the finder's loop.
    private async Task ReceiveAsync()
    {
        while (true)
        {
            FzfFinishedTransform transform = await transforms.Finished.ReadAsync(stopping.Token);
            session.Work.Post(cancellationToken => ApplyAsync(transform, cancellationToken));
        }
    }

    private async ValueTask ApplyAsync(FzfFinishedTransform transform, CancellationToken cancellationToken)
    {
        await session.Dispatcher.DispatchBackgroundResultAsync(token => transforms.ApplyAsync(transform, token), cancellationToken);
        await session.Rounds.FinishAsync(cancellationToken);
    }
}
