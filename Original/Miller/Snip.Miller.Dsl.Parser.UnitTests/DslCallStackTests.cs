using System.Runtime.CompilerServices;

namespace Snip.Miller.Dsl.Parser;

[TestClass]
public sealed class DslCallStackTests
{
    [TestMethod]
    public void Run_StackWithRoom_StaysOnTheThread()
    {
        int here = Environment.CurrentManagedThreadId;

        int ranOn = DslCallStack.Run(0, static _ => Environment.CurrentManagedThreadId);

        Assert.AreEqual(here, ranOn);
    }

    [TestMethod]
    public void Run_StackNearlyFull_GoesOnOnAFreshStack()
    {
        (int before, int after) = SmallStackThread.Run(() =>
        {
            int filled = 0;
            return AtNearlyFullStack(() =>
            {
                filled = Environment.CurrentManagedThreadId;
                return (filled, DslCallStack.Run(0, static _ => Environment.CurrentManagedThreadId));
            });
        });

        Assert.AreNotEqual(before, after);
    }

    [TestMethod]
    public void Run_StepWithoutResultAndStackNearlyFull_RunsIt()
    {
        List<int> ran = [];

        SmallStackThread.Run(() => AtNearlyFullStack(() =>
        {
            DslCallStack.Run(ran, static list => list.Add(1));
            return 0;
        }));

        Assert.HasCount(1, ran);
    }

    [TestMethod]
    public void Run_StepThrowsOnAFreshStack_ThrowsTheSameExceptionToTheCaller()
    {
        InvalidOperationException thrown = new("from the fresh stack");

        Exception caught = SmallStackThread.Run(() => AtNearlyFullStack(() =>
            Assert.ThrowsExactly<InvalidOperationException>(() => DslCallStack.Run(thrown, static exception => Throw(exception)))));

        Assert.AreSame(thrown, caught);
    }

    [TestMethod]
    public void Run_ContextOfTheCaller_ReachesTheFreshStack()
    {
        AsyncLocal<string> scope = new() { Value = "read only" };

        string? seen = SmallStackThread.Run(() =>
        {
            scope.Value = "inner";
            return AtNearlyFullStack(() => DslCallStack.Run(scope, static local => local.Value));
        });

        Assert.AreEqual("inner", seen);
    }

    [TestMethod]
    public void Run_WalkWithoutEnd_ThrowsAndLeavesTheThreadUsable()
    {
        int after = SmallStackThread.Run(() =>
        {
            DslNestingTooDeepException exception = Assert.ThrowsExactly<DslNestingTooDeepException>(() => WalkWithoutEnd(0));
            Assert.AreEqual("mlr: the DSL program nests or recurses too deeply.\n", exception.Message);
            return DslCallStack.Run(41, static value => value + 1);
        });

        Assert.AreEqual(42, after);
    }

    [TestMethod]
    public void Run_NullStep_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => DslCallStack.Run(0, (Func<int, int>)null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => DslCallStack.Run(0, (Action<int>)null!));
    }

    private static void Throw(Exception exception) => throw exception;

    // Each level takes a kilobyte or more, so that the walk fills every fresh stack in few levels.
    private static int WalkWithoutEnd(int level)
    {
        Span<byte> used = stackalloc byte[8192];
        used[level % used.Length] = 1;
        return DslCallStack.Run(level + 1, static next => WalkWithoutEnd(next)) + used[0];
    }

    /// <summary>Recurses until .NET counts the stack as nearly full, then runs <paramref name="step"/>.</summary>
    private static T AtNearlyFullStack<T>(Func<T> step)
    {
        Span<byte> used = stackalloc byte[256];
        used[0] = 1;
        T result = RuntimeHelpers.TryEnsureSufficientExecutionStack() ? AtNearlyFullStack(step) : step();
        used.Clear();
        return result;
    }
}
