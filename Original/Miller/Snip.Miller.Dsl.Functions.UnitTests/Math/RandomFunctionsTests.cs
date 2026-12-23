namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Miller's <c>urand</c> family, drawing from a fixed source. The answers for arguments that are not numbers,
/// and for equal endpoints, were measured with mlr 6.24.0: <c>mlr -n put 'end{print typeof(...), ...}'</c>.
/// </summary>
[TestClass]
public sealed class RandomFunctionsTests
{
    [TestMethod]
    [DataRow("urandint", "absent 3", "absent ")]
    [DataRow("urandint", "3 absent", "absent ")]
    [DataRow("urandint", "error 3", "error (error)")]
    [DataRow("urandint", "1.5 3", "error (error)")]
    [DataRow("urandint", "3 s:abc", "error (error)")]
    [DataRow("urandint", "empty 3", "error (error)")]
    [DataRow("urandint", "3 3", "int 3")]
    [DataRow("urandrange", "absent 3", "absent ")]
    [DataRow("urandrange", "3 absent", "absent ")]
    [DataRow("urandrange", "error 3", "error (error)")]
    [DataRow("urandrange", "s:abc 3", "error (error)")]
    [DataRow("urandrange", "3 empty", "error (error)")]
    [DataRow("urandrange", "true 3", "error (error)")]
    [DataRow("urandrange", "2 2", "float 2")]
    [DataRow("urandelement", "5", "error (error)")]
    [DataRow("urandelement", "absent", "error (error)")]
    [DataRow("urandelement", "map", "error (error)")]
    [DataRow("urandelement", "emptyarray", "error (error)")]
    [DataRow("urandelement", "empty", "error (error)")]
    public void Call_Arguments_GivesMillersAnswer(string name, string arguments, string expected)
    {
        string actual = MathCalls.Evaluate(name, arguments, new FixedRandomSource(0.5));

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("urand", "", 0.25, "float 0.25")]
    [DataRow("urandint", "1 6", 0.5, "int 4")]
    [DataRow("urandint", "6 1", 0.5, "int 4")]
    [DataRow("urandint", "1 6", 0.0, "int 1")]
    [DataRow("urandint", "1 6", 0.9999999999999999, "int 6")]
    [DataRow("urandint", "-3 -1", 0.5, "int -2")]
    [DataRow("urandrange", "2 4", 0.25, "float 2.5")]
    [DataRow("urandrange", "4 2.0", 0.25, "float 3.5")]
    public void Call_FixedDraw_GivesTheDrawScaledToTheRange(string name, string arguments, double draw, string expected)
    {
        string actual = MathCalls.Evaluate(name, arguments, new FixedRandomSource(draw));

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void Urand32_FixedDraw_GivesTheDrawAsAnInt()
    {
        string actual = MathCalls.Evaluate("urand32", string.Empty, new FixedRandomSource(0, uint32: uint.MaxValue));

        Assert.AreEqual("int 4294967295", actual);
    }

    [TestMethod]
    public void Urandelement_FixedDraw_GivesACopyOfTheElementAtTheDrawModuloTheLength()
    {
        MillerMap inner = new();
        inner.Put("k", MillerValue.FromInt(1));
        MillerValue map = MillerValue.FromMap(inner);
        MillerValue array = MillerValue.FromArray([MillerValue.FromString("a"), map, MillerValue.FromString("c")]);

        MillerValue picked = MathCalls.Call("urandelement", [array], new FixedRandomSource(0, int63: 7));

        Assert.AreEqual(MillerValueKind.Map, picked.Kind);
        Assert.AreNotSame(map, picked);
        Assert.AreEqual(1L, picked.MapValue.Get("k").IntValue);
    }

    [TestMethod]
    [DataRow("urand", "", "float 0.6046602879796196", "float 0.9405090880450124")]
    [DataRow("urand32", "", "int 2596996162", "int 4039455774")]
    [DataRow("urandint", "1 1000", "int 605", "int 941")]
    [DataRow("urandrange", "-2 5.5", "float 2.5349521598471467", "float 5.053818160337594")]
    public void Call_SeedOne_GivesMlrsNumbers(string name, string arguments, string first, string second)
    {
        MillerRandomSource source = new(1);

        Assert.AreEqual(first, MathCalls.Evaluate(name, arguments, source));
        Assert.AreEqual(second, MathCalls.Evaluate(name, arguments, source));
    }

    [TestMethod]
    public void Urandelement_SeedOne_PicksMlrsElements()
    {
        MillerRandomSource source = new(1);
        MillerValue array = MillerValue.FromArray([.. "abcde".Select(letter => MillerValue.FromString(letter.ToString()))]);

        Assert.AreEqual("a", MathCalls.Call("urandelement", [array], source).OutputText);
        Assert.AreEqual("b", MathCalls.Call("urandelement", [array], source).OutputText);
    }

    [TestMethod]
    public void Urand_ContextsOwnSource_DrawsOnTheUnitInterval()
    {
        for (int draw = 0; draw < 100; draw++)
        {
            double value = MathCalls.Call("urand", []).FloatValue;

            Assert.IsTrue(value is >= 0 and < 1);
        }
    }
}
