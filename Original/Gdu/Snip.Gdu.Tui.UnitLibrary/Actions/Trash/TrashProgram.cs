using System.Text;
using Snip.Gdu.Options;
using Snip.Gdu.Tui.Actions.Deletion;
using Snip.Gdu.Tui.Processes;
using Snip.SideEffects;

namespace Snip.Gdu.Tui.Actions.Trash;

/// <summary>Runs a program that moves an item to the trash, away from the terminal, and looks whether the item is gone.</summary>
internal static class TrashProgram
{
    private const int LongestErrorOutput = 1024;

    /// <summary>Runs it, once <see cref="SideEffectGate"/> allows that.</summary>
    /// <param name="programs">Starts it.</param>
    /// <param name="files">The disk.</param>
    /// <param name="request">The program.</param>
    /// <param name="shownCommand">What a failure calls it: the command as configured, or the program.</param>
    /// <param name="path">The item's absolute path.</param>
    public static TrashResult Run(IChildProcesses programs, IDeletionFiles files, ChildProcessRequest request, string shownCommand, string path)
    {
        if (SideEffectGate.FindProgramRefusal(request.Program) is string refusal)
        {
            return TrashResult.Failed(refusal);
        }

        ChildProcessResult result = programs.Run(request);
        return result.Failure is null
            ? new TrashResult(files.KindOf(path) == DiskEntryKind.Missing, null)
            : TrashResult.Failed(FailureText(shownCommand, result.Failure, result.ErrorOutput));
    }

    // gdu's commandError: what the program wrote to standard error, trimmed and cut after 1024 bytes.
    private static string FailureText(string command, string failure, string errorOutput)
    {
        string message = errorOutput.Trim();
        byte[] bytes = Encoding.UTF8.GetBytes(message);
        if (bytes.Length > LongestErrorOutput)
        {
            message = Encoding.UTF8.GetString(bytes, 0, LongestErrorOutput) + "...";
        }

        string text = $"running trash command {GoQuote.Quote(command)}: {failure}";
        return message.Length == 0 ? text : $"{text}: {message}";
    }
}
