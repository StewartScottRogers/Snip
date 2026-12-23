namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>
/// Bytes beside every other kind of operand, on both sides, for the operators and functions whose answers come from a
/// disposition table. Measured on the pinned mlr 6.24.0 with <c>bytes("hi")</c>.
/// </summary>
[TestClass]
public sealed class BytesOperandTests
{
    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    private static readonly MillerValue Bytes = MillerValue.FromBytes("hi"u8.ToArray());

    private static readonly MillerValue[] EveryKind =
    [
        MillerValue.FromInt(1),
        MillerValue.FromFloat(1.5),
        MillerValue.True,
        MillerValue.Empty,
        MillerValue.FromString("abc"),
        MillerValue.FromArray([MillerValue.FromInt(1)]),
        MillerValue.FromMap(new MillerMap()),
        MillerValue.Error,
        MillerValue.Absent,
        MillerValue.Null,
        Bytes,
    ];

    [TestMethod]
    [DataRow("%", "error", "error")]
    [DataRow("&", "error", "error")]
    [DataRow("*", "error", "error")]
    [DataRow("**", "absent", "error")]
    [DataRow("+", "error", "error")]
    [DataRow("-", "error", "error")]
    [DataRow(".*", "error", "error")]
    [DataRow(".+", "error", "error")]
    [DataRow(".-", "error", "error")]
    [DataRow("./", "error", "error")]
    [DataRow("/", "error", "error")]
    [DataRow("//", "error", "error")]
    [DataRow("<<", "error", "error")]
    [DataRow(">>", "error", "error")]
    [DataRow(">>>", "error", "error")]
    [DataRow("^", "error", "error")]
    [DataRow("|", "error", "error")]
    [DataRow("atan2", "absent", "error")]
    [DataRow("max", "error", "null")]
    [DataRow("min", "error", "error")]
    [DataRow("pow", "absent", "error")]
    [DataRow("roundm", "absent", "error")]
    public void Call_BytesBesideEveryKind_GivesErrorExceptBesideAbsentOrNull(string name, string besideAbsent, string besideNull)
    {
        foreach (MillerValue other in EveryKind)
        {
            string expected = other.Kind switch
            {
                MillerValueKind.Absent => besideAbsent,
                MillerValueKind.Null => besideNull,
                _ => "error",
            };

            Assert.AreEqual(expected, Call(name, Bytes, other).TypeName, $"bytes {name} {other.TypeName}");
            Assert.AreEqual(expected, Call(name, other, Bytes).TypeName, $"{other.TypeName} {name} bytes");
        }
    }

    [TestMethod]
    [DataRow("+")]
    [DataRow("-")]
    [DataRow("~")]
    public void Call_UnaryOperatorOnBytes_GivesError(string name) =>
        Assert.AreEqual("error", Call(name, Bytes).TypeName);

    private static MillerValue Call(string name, params MillerValue[] arguments) =>
        Registry.Resolve(name, arguments.Length).Implementation!(new MillerFunctionCall(name, arguments, MillerFunctionContextTests.CreateContext()));
}
