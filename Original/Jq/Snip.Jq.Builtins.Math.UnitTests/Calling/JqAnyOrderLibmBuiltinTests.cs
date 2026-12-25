using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Math.UnitTests.Calling;

/// <summary>A function of a high order, which takes long, is left behind when the run is cancelled (ADR-0439).</summary>
[TestClass]
public sealed class JqAnyOrderLibmBuiltinTests
{
    [TestMethod]
    [DataRow(2, true)]
    [DataRow(1e9, false)]
    [DataRow(-1e9, false)]
    public void Invoke_AnyOrder_AsksForAHighOneOnAThreadOfItsOwn(double order, bool sameThread)
    {
        using CancellationTokenSource cancelling = new();
        int asked = 0;
        Bessel builtin = new((given, argument) =>
        {
            asked = Environment.CurrentManagedThreadId;
            return given + argument;
        });

        JqValue result = builtin.Invoke(JqValue.Null, [new JqNumber(order), new JqNumber(1)], cancelling.Token);

        Assert.AreEqual(order + 1, ((JqNumber)result).Value);
        Assert.AreEqual(sameThread, asked == Environment.CurrentManagedThreadId);
    }

    [TestMethod]
    [Timeout(120_000)]
    public void Invoke_CancelledWhileTheFunctionWorks_Stops()
    {
        using CancellationTokenSource cancelling = new();
        Bessel builtin = new((_, _) =>
        {
            cancelling.Cancel();
            Thread.Sleep(TimeSpan.FromSeconds(1));
            return 0;
        });

        Assert.ThrowsExactly<OperationCanceledException>(() => builtin.Invoke(JqValue.Null, [new JqNumber(1e9), new JqNumber(1)], cancelling.Token));
    }

    private sealed class Bessel(Func<double, double, double> function) : JqAnyOrderLibmBuiltin("bessel", function);
}
