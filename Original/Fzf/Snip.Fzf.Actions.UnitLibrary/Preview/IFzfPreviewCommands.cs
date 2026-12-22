namespace Snip.Fzf.Actions.Preview;

/// <summary>Runs the preview command, one at a time.</summary>
public interface IFzfPreviewCommands
{
    /// <summary>
    /// Cancels the running preview command, drops one still waiting and runs this one, with the <c>FZF_*</c> variables as they are now.
    /// The finder disposes the command once it has ended or will never run.
    /// </summary>
    /// <param name="request">The command and where its text starts.</param>
    void Run(FzfPreviewRequest request);

    /// <summary>Cancels the running preview command; what it printed stays.</summary>
    void Cancel();
}
