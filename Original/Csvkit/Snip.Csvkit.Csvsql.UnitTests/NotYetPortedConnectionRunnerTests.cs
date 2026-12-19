using Snip.Csvkit.Csvsql.Execution;

namespace Snip.Csvkit.Csvsql.UnitTests;

/// <summary>The connection branch's answer until BL-332 ports it.</summary>
[TestClass]
public sealed class NotYetPortedConnectionRunnerTests
{
    [TestMethod]
    public void Default_IsTheNotYetPortedRunner()
    {
        Assert.IsInstanceOfType<NotYetPortedConnectionRunner>(CsvsqlConnectionRunners.Default);
    }

    [TestMethod]
    public void Run_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new NotYetPortedConnectionRunner().Run(null!));
    }
}
