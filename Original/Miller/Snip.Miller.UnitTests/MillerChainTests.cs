using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Verbs.Stats;

namespace Snip.Miller;

[TestClass]
public sealed class MillerChainTests
{
    /// <summary>A defect or a closed standard output is never held back behind a <c>tee</c>: it ends the run where it happens.</summary>
    [TestMethod]
    public void EndsTheRun_OnlyForTheFailuresARunReports()
    {
        Assert.IsTrue(MillerChain.EndsTheRun(new MillerDslException("x")));
        Assert.IsTrue(MillerChain.EndsTheRun(new VerbRuntimeException("x")));
        Assert.IsTrue(MillerChain.EndsTheRun(new MillerStopException("x")));
        Assert.IsTrue(MillerChain.EndsTheRun(new MillerFormatException("x")));
        Assert.IsFalse(MillerChain.EndsTheRun(new IOException("x")));
        Assert.IsFalse(MillerChain.EndsTheRun(new InvalidOperationException("x")));
    }
}
