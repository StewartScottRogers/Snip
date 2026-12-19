using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.Registry;

[TestClass]
public sealed class SqlFunctionRegistryTests
{
    [TestMethod]
    public void BuiltIn_AFunctionInItsOwnFile_IsFoundWithoutACentralList()
    {
        bool found = SqlFunctionRegistry.BuiltIn.TryFindScalar("SNIP_Registry_Probe", 1, out IScalarFunction? function);

        Assert.IsTrue(found, "RegistryProbeFunction.cs registers itself from a module initializer.");
        Assert.IsInstanceOfType<RegistryProbeFunction>(function);
        Assert.AreEqual("x", function.Invoke([SqlValue.FromText("x")]).Text);
    }

    [TestMethod]
    public void TryFindScalar_NameInAnyAsciiCaseAndCount_FindsIt()
    {
        SqlFunctionRegistry registry = new();
        FakeScalarFunction substr = new("substr", 2);
        registry.Add(substr);

        bool found = registry.TryFindScalar("SUBSTR", 2, out IScalarFunction? function);

        Assert.IsTrue(found);
        Assert.AreSame(substr, function);
    }

    [TestMethod]
    public void TryFindScalar_AnotherCount_IsNotFound()
    {
        SqlFunctionRegistry registry = new();
        registry.Add(new FakeScalarFunction("substr", 2));

        bool found = registry.TryFindScalar("substr", 4, out IScalarFunction? function);

        Assert.IsFalse(found);
        Assert.IsNull(function);
    }

    [TestMethod]
    public void TryFindScalar_FixedAndAnyCount_PrefersTheFixedCount()
    {
        SqlFunctionRegistry registry = new();
        FakeScalarFunction anyCount = new("char", SqlFunctionRegistry.AnyArgumentCount);
        FakeScalarFunction oneArgument = new("char", 1);
        registry.Add(anyCount);
        registry.Add(oneArgument);

        registry.TryFindScalar("char", 1, out IScalarFunction? forOne);
        registry.TryFindScalar("char", 3, out IScalarFunction? forThree);

        Assert.AreSame(oneArgument, forOne);
        Assert.AreSame(anyCount, forThree);
    }

    [TestMethod]
    public void TryFindScalar_DotlessI_IsNotAnAsciiI()
    {
        SqlFunctionRegistry registry = new();
        registry.Add(new FakeScalarFunction("instr", 2));

        bool found = registry.TryFindScalar("\u0131nstr", 2, out _);

        Assert.IsFalse(found);
    }

    [TestMethod]
    public void TryFindAggregate_NameAndCount_FindsItAndItAccumulates()
    {
        SqlFunctionRegistry registry = new();
        registry.Add(new FakeAggregateFunction("count", 1));

        bool found = registry.TryFindAggregate("Count", 1, out IAggregateFunction? function);
        ISqlAggregateAccumulator accumulator = function!.Start();
        accumulator.Step([SqlValue.Null]);
        accumulator.Step([SqlValue.Null]);

        Assert.IsTrue(found);
        Assert.AreEqual(2, accumulator.Finish().Integer);
    }

    [TestMethod]
    public void TryFindAggregate_AScalarName_IsNotFound()
    {
        SqlFunctionRegistry registry = new();
        registry.Add(new FakeScalarFunction("count", 1));

        bool found = registry.TryFindAggregate("count", 1, out _);

        Assert.IsFalse(found, "Scalar and aggregate functions are found apart.");
    }

    [TestMethod]
    public void Add_TheSameScalarTwice_Throws()
    {
        SqlFunctionRegistry registry = new();
        registry.Add(new FakeScalarFunction("abs", 1));

        InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(() => registry.Add(new FakeScalarFunction("ABS", 1)));

        Assert.AreEqual("A scalar function ABS taking 1 arguments is already registered.", exception.Message);
    }

    [TestMethod]
    public void Add_TheSameAggregateTwice_Throws()
    {
        SqlFunctionRegistry registry = new();
        registry.Add(new FakeAggregateFunction("sum", 1));

        Assert.ThrowsExactly<InvalidOperationException>(() => registry.Add(new FakeAggregateFunction("sum", 1)));
    }

    [TestMethod]
    public void Add_TheSameNameAsScalarAndAggregate_KeepsBoth()
    {
        SqlFunctionRegistry registry = new();
        registry.Add(new FakeScalarFunction("max", 2));
        registry.Add(new FakeAggregateFunction("max", 1));

        Assert.IsTrue(registry.TryFindScalar("max", 2, out _));
        Assert.IsTrue(registry.TryFindAggregate("max", 1, out _));
    }

    [TestMethod]
    public void HasName_AnyKnownName_IsTrueWhateverTheCount()
    {
        SqlFunctionRegistry registry = new();
        registry.Add(new FakeScalarFunction("substr", 2));
        registry.Add(new FakeAggregateFunction("total", 1));

        Assert.IsTrue(registry.HasName("SUBSTR"));
        Assert.IsTrue(registry.HasName("total"));
        Assert.IsFalse(registry.HasName("nosuch"));
    }

    [TestMethod]
    public void NullArguments_Throw()
    {
        SqlFunctionRegistry registry = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => registry.Add((IScalarFunction)null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => registry.Add((IAggregateFunction)null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => registry.Add(new FakeScalarFunction(null!, 1)));
        Assert.ThrowsExactly<ArgumentNullException>(() => registry.TryFindScalar(null!, 1, out _));
        Assert.ThrowsExactly<ArgumentNullException>(() => registry.HasName(null!));
    }
}
