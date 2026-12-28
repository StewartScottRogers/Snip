using System.Text;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Gdu;

/// <summary>What <see cref="GduDeletingScreen"/> sends, against a made-up program: no program runs and nothing is deleted.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class GduDeletingScreenTests
{
    private const string Question = "Are you sure you want to delete \"doomed\"?";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task DeleteSelectedAsync_ListingAnotherDirectory_SendsNothing()
    {
        using MarkedTemporaryTree tree = MarkedTemporaryTreeTests.CreateWithTree();
        ScriptedProgram program = new();
        program.Show($" --- {tree.RootPath} ---");
        await using GduDeletingScreen screen = Screen(program, tree);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => screen.DeleteSelectedAsync("doomed"));

        Assert.AreEqual(string.Empty, program.Typed);
    }

    [TestMethod]
    public async Task EmptySelectedAsync_NoPathOnTheScreen_SendsNothing()
    {
        using MarkedTemporaryTree tree = MarkedTemporaryTreeTests.CreateWithTree();
        ScriptedProgram program = new();
        await using GduDeletingScreen screen = Screen(program, tree);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => screen.EmptySelectedAsync("doomed"));

        Assert.AreEqual(string.Empty, program.Typed);
    }

    [TestMethod]
    public async Task DeleteSelectedAsync_TreeUnmarked_SendsNothing()
    {
        using MarkedTemporaryTree tree = MarkedTemporaryTreeTests.CreateWithTree();
        File.Delete(tree.MarkerPath);
        ScriptedProgram program = new();
        program.Show($" --- {tree.TreePath} ---");
        await using GduDeletingScreen screen = Screen(program, tree);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => screen.DeleteSelectedAsync("doomed"));

        Assert.AreEqual(string.Empty, program.Typed);
    }

    [TestMethod]
    public async Task DeleteSelectedAsync_LinkAppearsWhileAsked_DoesNotAnswer()
    {
        using MarkedTemporaryTree outside = MarkedTemporaryTreeTests.CreateWithTree();
        using MarkedTemporaryTree tree = MarkedTemporaryTreeTests.CreateWithTree();
        ScriptedProgram program = new();
        program.Show($" --- {tree.TreePath} ---");
        program.OnKey = () =>
        {
            MarkedTemporaryTreeTests.Link(Path.Combine(tree.TreePath, "out"), outside.TreePath);
            program.Show($" --- {tree.TreePath} ---", Question);
        };
        await using GduDeletingScreen screen = Screen(program, tree);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => screen.DeleteSelectedAsync("doomed"));

        Assert.AreEqual("d", program.Typed);
    }

    [TestMethod]
    public async Task DeleteSelectedAsync_QuestionAboutAnotherItem_DoesNotAnswer()
    {
        using MarkedTemporaryTree tree = MarkedTemporaryTreeTests.CreateWithTree();
        ScriptedProgram program = new();
        program.Show($" --- {tree.TreePath} ---");
        program.OnKey = () => program.Show($" --- {tree.TreePath} ---", "Are you sure you want to delete \"other\"?");
        await using GduDeletingScreen screen = Screen(program, tree);

        await Assert.ThrowsExactlyAsync<TimeoutException>(() => screen.DeleteSelectedAsync("doomed"));

        Assert.AreEqual("d", program.Typed);
    }

    [TestMethod]
    public async Task DeleteSelectedAsync_MarkedTreeListed_AnswersYes()
    {
        using MarkedTemporaryTree tree = MarkedTemporaryTreeTests.CreateWithTree();
        ScriptedProgram program = new();
        program.Show($" --- {tree.TreePath} ---");
        program.OnKey = () => program.Show($" --- {tree.TreePath} ---", program.Typed.EndsWith('\r') ? string.Empty : Question);
        await using GduDeletingScreen screen = Screen(program, tree);

        await screen.DeleteSelectedAsync("doomed");

        Assert.AreEqual("d\u001b[C\r", program.Typed);
    }

    private GduDeletingScreen Screen(PtySession program, MarkedTemporaryTree tree) =>
        new(program, tree, TimeSpan.FromSeconds(1), TestContext.CancellationToken);

    // Shows the lines a test gives it, and keeps what is typed.
    private sealed class ScriptedProgram() : PtySession(new TerminalSize(Columns: 200, Rows: 40))
    {
        private readonly TypedKeys keyboard = new();

        public Action? OnKey
        {
            set => keyboard.Written = value;
        }

        public string Typed => Encoding.ASCII.GetString(keyboard.ToArray());

        public override int ExitCode => 0;

        protected override Stream Keyboard => keyboard;

        // The path in the second row, as the UI has it, and a dialog's text further down.
        public void Show(string path, string dialog = "") => ShowProgramOutput(Encoding.UTF8.GetBytes($"\u001b[2J\u001b[2;1H{path}\u001b[20;1H{dialog}"));

        public override Task ResizeAsync(TerminalSize size, CancellationToken cancellation) => Task.CompletedTask;

        public override Task<bool> WaitForExitAsync(TimeSpan timeout, CancellationToken cancellation) => Task.FromResult(true);

        public override Task KillAsync() => Task.CompletedTask;

        public override ValueTask DisposeAsync() => keyboard.DisposeAsync();

        protected override Task WaitForOutputEndAsync() => Task.CompletedTask;
    }

    private sealed class TypedKeys : MemoryStream
    {
        public Action? Written { get; set; }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            base.Write(buffer);
            Written?.Invoke();
        }
    }
}
