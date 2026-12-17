using static Snip.Miller.Dsl.Functions.StatsFunctions.StatsCalls;

namespace Snip.Miller.Dsl.Functions.StatsFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class StatsFunctionRegistrarTests
{
    private static readonly string[] StatsNames =
    [
        "antimode", "count", "distinct_count", "kurtosis", "maxlen", "mean", "meaneb", "median", "minlen", "mode", "null_count",
        "percentile", "percentiles", "skewness", "sort_collection", "sparkline", "stddev", "sum", "sum2", "sum3", "sum4", "variance",
    ];

    [TestMethod]
    public void Register_EmptyRegistry_ImplementsEveryStatsFunction()
    {
        MillerFunctionRegistry registry = new();

        StatsFunctionRegistrar.Register(registry);

        CollectionAssert.AreEquivalent(StatsNames, registry.ImplementedNames.ToArray());
    }

    [TestMethod]
    public void Register_NullRegistry_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => StatsFunctionRegistrar.Register(null!));

    [TestMethod]
    [DataRow("median", 1)]
    [DataRow("median", 2)]
    [DataRow("percentile", 2)]
    [DataRow("percentile", 3)]
    [DataRow("percentiles", 2)]
    [DataRow("percentiles", 3)]
    [DataRow("count", 1)]
    [DataRow("sparkline", 1)]
    public void Resolve_MillersArity_IsResolved(string name, int argumentCount) =>
        Assert.AreEqual(MillerFunctionResolutionOutcome.Resolved, MillerFunctionRegistrars.CreateRegistry().Resolve(name, argumentCount).Outcome);

    [TestMethod]
    public void Resolve_CountWithTwoArguments_GivesMillersCountError() =>
        Assert.AreEqual("mlr: function count invoked with 2 arguments; expected 1", MillerFunctionRegistrars.CreateRegistry().Resolve("count", 2).Message);

    [TestMethod]
    public void EveryFunction_AbsentCollection_GivesAbsent()
    {
        foreach (string name in StatsNames)
        {
            MillerValue[] arguments = name is "percentile" or "percentiles" ? [MillerValue.Absent, Numbers("50")] : [MillerValue.Absent];
            Assert.AreSame(MillerValue.Absent, Call(name, arguments), name);
        }
    }

    [TestMethod]
    public void EveryFunction_NotACollection_GivesError()
    {
        foreach (string name in StatsNames)
        {
            foreach (MillerValue notCollection in new[] { Number("3"), Text("abc"), MillerValue.Empty, MillerValue.Error, MillerValue.True })
            {
                MillerValue[] arguments = name is "percentile" or "percentiles" ? [notCollection, Numbers("50")] : [notCollection];
                Assert.AreSame(MillerValue.Error, Call(name, arguments), name);
            }
        }
    }
}
