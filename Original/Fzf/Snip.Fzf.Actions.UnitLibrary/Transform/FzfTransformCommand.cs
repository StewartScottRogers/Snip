using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// A transform's command, its placeholders and <c>FZF_*</c> variables read when it was asked for. As in fzf, it runs
/// even when no item matches, its exit code and standard error are ignored, and one that cannot start prints nothing.
/// </summary>
internal sealed class FzfTransformCommand : IDisposable
{
    private readonly FzfExpandedCommand command;
    private readonly FzfProcessRequest request;
    private readonly bool takesEveryLine;

    private FzfTransformCommand(FzfExpandedCommand command, FzfProcessRequest request, bool takesEveryLine)
    {
        this.command = command;
        this.request = request;
        this.takesEveryLine = takesEveryLine;
    }

    /// <summary>Expands <paramref name="template"/> for <paramref name="target"/> with the finder's state as it is now.</summary>
    /// <param name="context">The finder's services.</param>
    /// <param name="template">The command template.</param>
    /// <param name="target">What the output is for.</param>
    /// <param name="inBackground">Whether the command runs beside the finder, in a process group of its own.</param>
    /// <returns>The command; dispose it once it has run to delete its temporary files.</returns>
    public static FzfTransformCommand Prepare(FzfActionContext context, string template, IFzfTransformTarget target, bool inBackground)
    {
        FzfExpandedCommand command = context.Get<FzfPlaceholderExpander>().Expand(template, false, context.Get<IFzfPlaceholderState>());
        FzfProcessRequest request = new(context.Get<FzfShell>().CommandLineFor(command.Command, inBackground))
        {
            Environment = FzfChildEnvironment.For(context.Get<IFzfChildEnvironmentSource>().ReadEnvironmentState(), forPreview: false),
            StandardError = FzfOutputMode.Discard,
        };
        return new FzfTransformCommand(command, request, target.TakesEveryLine);
    }

    /// <summary>Runs the command.</summary>
    /// <param name="runner">Runs it.</param>
    /// <param name="cancellationToken">Kills it.</param>
    /// <returns>Its output, or the first line of it without its line end.</returns>
    public async Task<string> RunAsync(IFzfProcessRunner runner, CancellationToken cancellationToken)
    {
        FzfProcessResult result = await runner.RunAsync(request, cancellationToken).ConfigureAwait(false);
        string output = result.StandardOutputText;
        return takesEveryLine ? output : output.Split('\n', 2)[0].TrimEnd('\r');
    }

    /// <inheritdoc/>
    public void Dispose() => command.Dispose();
}
