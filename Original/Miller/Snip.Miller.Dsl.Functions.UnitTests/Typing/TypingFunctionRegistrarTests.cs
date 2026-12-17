namespace Snip.Miller.Dsl.Functions.TypingFunctions;

/// <summary>
/// Expected values measured with <c>mlr -n put -f prog.mlr</c> (<c>end{print ...}</c>) on the pinned mlr 6.24.0:
/// absent is an unset oosvar (<c>@y</c>), error is <c>strptime("x","y")</c>, NaN is <c>0/0</c>, and funct is
/// <c>func(a) {return a}</c>.
/// </summary>
[TestClass]
public sealed class TypingFunctionRegistrarTests
{
    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    private static readonly string[] Predicates =
    [
        "is_absent", "is_array", "is_bool", "is_boolean", "is_bytes", "is_empty", "is_empty_map", "is_error", "is_float",
        "is_int", "is_map", "is_nan", "is_nonempty_map", "is_not_array", "is_not_empty", "is_not_map", "is_not_null",
        "is_null", "is_numeric", "is_present", "is_string",
    ];

    [TestMethod]
    public void Register_EmptyRegistry_ImplementsEveryTypingFunction()
    {
        MillerFunctionRegistry registry = new();

        TypingFunctionRegistrar.Register(registry);

        string[] expected = [.. Predicates, .. Predicates.Where(name => name != "is_nan").Select(name => "asserting_" + name[3..]), "typeof"];
        CollectionAssert.AreEquivalent(expected, registry.ImplementedNames.ToArray());
    }

    [TestMethod]
    public void Register_NullRegistry_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => TypingFunctionRegistrar.Register(null!));

    [TestMethod]
    [DataRow("absent", "absent", "is_absent is_not_array is_not_map is_null")]
    [DataRow("empty", "empty", "is_empty is_not_array is_not_map is_null is_present is_string")]
    [DataRow("string", "string", "is_not_array is_not_empty is_not_map is_not_null is_present is_string")]
    [DataRow("int", "int", "is_int is_not_array is_not_empty is_not_map is_not_null is_numeric is_present")]
    [DataRow("float", "float", "is_float is_not_array is_not_empty is_not_map is_not_null is_numeric is_present")]
    [DataRow("nan", "float", "is_float is_nan is_not_array is_not_empty is_not_map is_not_null is_numeric is_present")]
    [DataRow("boolean", "boolean", "is_bool is_boolean is_not_array is_not_empty is_not_map is_not_null is_present")]
    [DataRow("emptymap", "map", "is_empty_map is_map is_not_array is_not_empty is_not_null is_present")]
    [DataRow("map", "map", "is_map is_nonempty_map is_not_array is_not_empty is_not_null is_present")]
    [DataRow("emptyarray", "array", "is_array is_not_empty is_not_map is_not_null is_present")]
    [DataRow("array", "array", "is_array is_not_empty is_not_map is_not_null is_present")]
    [DataRow("error", "error", "is_error is_not_array is_not_empty is_not_map is_not_null is_present")]
    [DataRow("funct", "funct", "is_not_array is_not_empty is_not_map is_not_null is_present")]
    public void Predicates_EachKindOfValue_GiveMillersAnswers(string valueKey, string expectedType, string expectedTrue)
    {
        HashSet<string> trueNames = [.. expectedTrue.Split(' ')];

        Assert.AreEqual(expectedType, Call("typeof", valueKey).OutputText);
        foreach (string name in Predicates)
        {
            Assert.AreSame(MillerValue.FromBoolean(trueNames.Contains(name)), Call(name, valueKey), name);
        }
    }

    [TestMethod]
    [DataRow("absent", "is_absent is_not_array is_not_map is_null")]
    [DataRow("empty", "is_empty is_not_array is_not_map is_null is_present is_string")]
    [DataRow("emptymap", "is_empty_map is_map is_not_array is_not_empty is_not_null is_present")]
    [DataRow("array", "is_array is_not_empty is_not_map is_not_null is_present")]
    [DataRow("error", "is_error is_not_array is_not_empty is_not_map is_not_null is_present")]
    public void Asserting_CheckHolds_ReturnsItsArgument(string valueKey, string passingPredicates)
    {
        MillerValue argument = MakeValue(valueKey);

        foreach (string predicate in passingPredicates.Split(' ').Where(name => name.StartsWith("is_", StringComparison.Ordinal)))
        {
            Assert.AreSame(argument, CallWith("asserting_" + predicate[3..], argument), predicate);
        }
    }

    [TestMethod]
    public void Asserting_FunctionLiteralPresent_ReturnsTheArgumentSlot()
    {
        MillerValue result = CallFunct("asserting_present");

        Assert.AreSame(MillerValue.Absent, result);
    }

    [TestMethod]
    [DataRow("asserting_absent", "map", "mlr: is_absent type-assertion failed")]
    [DataRow("asserting_array", "map", "mlr: is_array type-assertion failed")]
    [DataRow("asserting_bool", "empty", "mlr: is_bool type-assertion failed")]
    [DataRow("asserting_boolean", "absent", "mlr: is_boolean type-assertion failed")]
    [DataRow("asserting_bytes", "empty", "mlr: is_bytes type-assertion failed")]
    [DataRow("asserting_empty", "absent", "mlr: is_empty type-assertion failed")]
    [DataRow("asserting_empty_map", "emptyarray", "mlr: is_empty_map type-assertion failed")]
    [DataRow("asserting_error", "empty", "mlr: is_error type-assertion failed")]
    [DataRow("asserting_float", "int", "mlr: is_float type-assertion failed")]
    [DataRow("asserting_int", "string", "mlr: is_int type-assertion failed")]
    [DataRow("asserting_map", "emptyarray", "mlr: is_map type-assertion failed")]
    [DataRow("asserting_nonempty_map", "emptymap", "mlr: is_non_empty_map type-assertion failed")]
    [DataRow("asserting_not_array", "emptyarray", "mlr: is_not_array type-assertion failed")]
    [DataRow("asserting_not_empty", "empty", "mlr: is_not_empty type-assertion failed")]
    [DataRow("asserting_not_map", "emptymap", "mlr: is_not_map type-assertion failed")]
    [DataRow("asserting_not_null", "absent", "mlr: is_not_null type-assertion failed")]
    [DataRow("asserting_null", "map", "mlr: is_null type-assertion failed")]
    [DataRow("asserting_numeric", "empty", "mlr: is_numeric type-assertion failed")]
    [DataRow("asserting_present", "absent", "mlr: is_present type-assertion failed")]
    [DataRow("asserting_string", "array", "mlr: is_string type-assertion failed")]
    public void Asserting_CheckFails_ThrowsMillersMessage(string name, string valueKey, string expectedMessage)
    {
        MillerTypeAssertionException exception = Assert.ThrowsExactly<MillerTypeAssertionException>(() => Call(name, valueKey));

        Assert.AreEqual(expectedMessage, exception.Message);
    }

    [TestMethod]
    public void Resolve_TypeofWithTwoArguments_GivesMillersCountError()
    {
        MillerFunctionResolution resolution = Registry.Resolve("typeof", 2);

        Assert.AreEqual("mlr: function typeof invoked with 2 arguments; expected 1", resolution.Message);
    }

    private static MillerValue Call(string name, string valueKey) =>
        valueKey == "funct" ? CallFunct(name) : CallWith(name, MakeValue(valueKey));

    private static MillerValue CallWith(string name, MillerValue argument) =>
        Registry.Resolve(name, 1).Implementation!(new MillerFunctionCall(name, [argument], MillerFunctionContextTests.CreateContext()));

    private static MillerValue CallFunct(string name)
    {
        Dictionary<int, MillerFunctionCallback> callbacks = new() { [0] = arguments => arguments[0] };
        return Registry.Resolve(name, 1).Implementation!(new MillerFunctionCall(name, [MillerValue.Absent], callbacks, MillerFunctionContextTests.CreateContext()));
    }

    private static MillerValue MakeValue(string valueKey) => valueKey switch
    {
        "absent" => MillerValue.Absent,
        "empty" => MillerValue.FromString(string.Empty),
        "string" => MillerValue.FromString("abc"),
        "int" => MillerValue.FromInt(1),
        "float" => MillerValue.FromFloat(1.5),
        "nan" => MillerValue.FromFloat(double.NaN),
        "boolean" => MillerValue.True,
        "emptymap" => MillerValue.FromMap(new MillerMap()),
        "map" => MillerValue.FromMap(OneEntryMap()),
        "emptyarray" => MillerValue.FromArray([]),
        "array" => MillerValue.FromArray([MillerValue.FromInt(1)]),
        _ => MillerValue.Error,
    };

    private static MillerMap OneEntryMap()
    {
        MillerMap map = new();
        map.Put("a", MillerValue.FromInt(1));
        return map;
    }
}
