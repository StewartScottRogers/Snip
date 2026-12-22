using Snip.Fzf.Actions.Transform;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Process.Templates;
using Snip.Fzf.Render.Sections;
using Snip.Fzf.Session.Matching;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Settings;

/// <summary>
/// fzf's <c>--info-command</c>: the first line its command prints takes the counter's place, and the command gets the counter as
/// <c>FZF_INFO</c>. As in fzf 0.76.0's <c>printInfoImpl</c> (<c>src/terminal.go</c>, MIT) the finder waits for it. It runs again
/// when the counter, the results, the item under the cursor, the finder's size or the command itself changed.
/// </summary>
/// <param name="session">The finder's state.</param>
/// <param name="settings">Tells the command, which <c>change-info-command</c> changes.</param>
internal sealed class FzfInfoCommand(FzfFinderSession session, IFzfSettingsService settings)
{
    private Shown? shown;
    private string output = string.Empty;

    /// <summary>Puts the command's output in the counter's place.</summary>
    /// <param name="info">What the counter shows.</param>
    /// <param name="cancellationToken">Kills the command.</param>
    /// <returns>What it shows instead, or <paramref name="info"/> without a command.</returns>
    public async ValueTask<FzfInfoView> DescribeAsync(FzfInfoView info, CancellationToken cancellationToken)
    {
        if (settings.InfoCommand.Length == 0)
        {
            shown = null;
            return info;
        }

        Shown now = new(settings.InfoCommand, info.CounterText, session.Selection.Results, session.Selection.Cursor, session.Display.Size);
        if (now != shown)
        {
            shown = now;
            output = await RunAsync(info.CounterText, cancellationToken);
        }

        return info with { CommandOutput = output };
    }

    private async ValueTask<string> RunAsync(string counter, CancellationToken cancellationToken)
    {
        FzfPlaceholderExpander expander = session.Services.Get<FzfPlaceholderExpander>();
        using FzfExpandedCommand command = expander.Expand(settings.InfoCommand, forcePlus: false, session.Services.Get<IFzfPlaceholderState>());
        FzfEnvironmentState state = session.Services.Get<IFzfChildEnvironmentSource>().ReadEnvironmentState();
        FzfProcessRequest request = new(session.Services.Get<FzfShell>().CommandLineFor(command.Command, ownProcessGroup: false))
        {
            Environment = FzfChildEnvironment.For(state, forPreview: false, counter),
            StandardError = FzfOutputMode.Discard,
        };
        FzfProcessResult result = await session.Request.ProcessRunner.RunAsync(request, cancellationToken);
        return result.StandardOutputText.Split('\n', 2)[0].TrimEnd('\r');
    }

    private sealed record Shown(string Command, string Counter, FzfMatchResult Results, int Cursor, TerminalSize Size);
}
