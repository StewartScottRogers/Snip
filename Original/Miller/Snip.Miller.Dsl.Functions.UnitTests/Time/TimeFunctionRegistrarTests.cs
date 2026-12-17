namespace Snip.Miller.Dsl.Functions.TimeFunctions;

[TestClass]
public sealed class TimeFunctionRegistrarTests
{
    [TestMethod]
    [DataRow("datediff", 3)]
    [DataRow("dhms2fsec", 1)]
    [DataRow("dhms2sec", 1)]
    [DataRow("fsec2dhms", 1)]
    [DataRow("fsec2hms", 1)]
    [DataRow("gmt2nsec", 1)]
    [DataRow("gmt2sec", 1)]
    [DataRow("hms2fsec", 1)]
    [DataRow("hms2sec", 1)]
    [DataRow("nsec2gmt", 1)]
    [DataRow("nsec2gmt", 2)]
    [DataRow("nsec2gmtdate", 1)]
    [DataRow("sec2dhms", 1)]
    [DataRow("sec2gmt", 1)]
    [DataRow("sec2gmt", 2)]
    [DataRow("sec2gmtdate", 1)]
    [DataRow("sec2hms", 1)]
    [DataRow("strfntime", 2)]
    [DataRow("strftime", 2)]
    [DataRow("strpntime", 2)]
    [DataRow("strptime", 2)]
    [DataRow("sysntime", 0)]
    [DataRow("systime", 0)]
    [DataRow("systimeint", 0)]
    [DataRow("upntime", 0)]
    [DataRow("uptime", 0)]
    public void Register_UtcAndDurationFunction_ResolvesWithMillersArity(string name, int argumentCount)
    {
        MillerFunctionRegistry registry = new();

        TimeFunctionRegistrar.Register(registry);

        Assert.AreEqual(MillerFunctionResolutionOutcome.Resolved, registry.Resolve(name, argumentCount).Outcome);
    }

    [TestMethod]
    public void Register_LocalTimeFunction_StaysNotYetPorted()
    {
        MillerFunctionRegistry registry = new();

        TimeFunctionRegistrar.Register(registry);

        Assert.AreEqual(MillerFunctionResolutionOutcome.NotYetPorted, registry.Resolve("sec2localtime", 1).Outcome);
        Assert.HasCount(24, registry.ImplementedNames);
    }
}
