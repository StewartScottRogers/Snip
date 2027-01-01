using System.Text;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Gdu;

/// <summary>
/// One program's terminal UI, gdu's or <c>snip disk</c>'s, in which items are deleted and emptied. It sends no key but those of its
/// methods, and those that delete only while the screen lists a <see cref="MarkedTemporaryTree"/> that may be deleted in.
/// </summary>
/// <param name="session">The program in its terminal, which is wide enough to show the tree's path whole.</param>
/// <param name="tree">The only directory anything may be deleted in.</param>
/// <param name="timeout">How long to wait for a screen.</param>
/// <param name="cancellation">Ends the waits.</param>
internal sealed class GduDeletingScreen(PtySession session, MarkedTemporaryTree tree, TimeSpan timeout, CancellationToken cancellation) : IAsyncDisposable
{
    private const int PathRow = 1;
    private const string PathStart = " --- ";
    private const string PathEnd = " ---";

    /// <summary>Waits until the screen shows a text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>A task that ends then.</returns>
    public Task ShowAsync(string text) => WaitForAsync(GduScreenText.Contains(text), $"'{text}'");

    /// <summary>Deletes the selected item, which must be the one named.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>A task that ends when it is no longer listed.</returns>
    /// <exception cref="InvalidOperationException">The screen does not list a tree that may be deleted in: nothing that deletes was sent.</exception>
    public Task DeleteSelectedAsync(string name) =>
        ChangeSelectedAsync("d", "delete", name, screen => GduScreenText.Lacks(name)(screen) && GduScreenText.Lacks("Deleting ")(screen));

    /// <summary>Empties the selected file, which must be the one named.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>A task that ends when it is listed with no size.</returns>
    /// <exception cref="InvalidOperationException">As for <see cref="DeleteSelectedAsync"/>.</exception>
    public Task EmptySelectedAsync(string name) => ChangeSelectedAsync(
        "e",
        "empty",
        name,
        screen => GduScreenText.Lacks("Emptying ")(screen)
            && Enumerable.Range(0, screen.Size.Rows).Select(screen.RowText).Any(row => row.Contains(name, StringComparison.Ordinal) && row.Contains(" 0 B ", StringComparison.Ordinal)));

    /// <summary>Quits, and waits for the program to end with exit code 0.</summary>
    /// <returns>A task that ends then.</returns>
    public async Task QuitAsync()
    {
        Send("q");
        Assert.IsTrue(await session.WaitForExitAsync(timeout, cancellation), $"The program did not exit. The screen was:\n{session.CopyScreen()}");
        Assert.AreEqual(0, session.ExitCode, $"The exit code. The screen was:\n{session.CopyScreen()}");
    }

    /// <summary>Ends the program, whatever state it is in.</summary>
    /// <returns>A task that ends then.</returns>
    public ValueTask DisposeAsync() => session.DisposeAsync();

    // Checked before the key and again before the answer "yes", which is what deletes. The question names what is selected.
    private async Task ChangeSelectedAsync(string key, string verb, string name, Func<ScreenFrame, bool> done)
    {
        string question = $"Are you sure you want to {verb} \"{name}\"?";
        ThrowUnlessDeletingIsAllowed();
        Send(key);
        await WaitForAsync(GduScreenText.Contains(question), $"'{question}'");
        ThrowUnlessDeletingIsAllowed();

        // The first button is "no": the arrow chooses "yes".
        Send(PtyScript.BytesOfKey("right"));
        Send("\r");
        await WaitForAsync(screen => GduScreenText.Lacks(question)(screen) && done(screen), $"the {verb}ing of '{name}' done");
    }

    private void ThrowUnlessDeletingIsAllowed()
    {
        string row = session.CopyScreen().RowText(PathRow).TrimEnd();
        string? listed = row.Length > PathStart.Length + PathEnd.Length && row.StartsWith(PathStart, StringComparison.Ordinal) && row.EndsWith(PathEnd, StringComparison.Ordinal)
            ? row[PathStart.Length..^PathEnd.Length]
            : null;
        string? refusal = listed is null ? $"the screen does not say what it lists: '{row}'" : tree.RefusalToDeleteIn(listed);
        if (refusal is not null)
        {
            throw new InvalidOperationException($"No key that deletes is sent: {refusal}.");
        }
    }

    private void Send(string keys) => session.Send(Encoding.ASCII.GetBytes(keys));

    private Task WaitForAsync(Func<ScreenFrame, bool> condition, string expectation) =>
        session.WaitForScreenAsync(condition, expectation, timeout, cancellation);
}
