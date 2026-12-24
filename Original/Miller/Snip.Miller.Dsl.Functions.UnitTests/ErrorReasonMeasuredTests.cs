using Snip.Miller.Dsl.Functions.MathFunctions;
using Snip.Miller.Dsl.Functions.SystemFunctions;

namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// The reason each function gives its error, measured with <c>mlr -n -x put 'end{emit {"c": abs("x")}}'</c> of the pinned mlr 6.24.0. What
/// these functions answer without <c>-x</c> is in the tests of each.
/// </summary>
[TestClass]
public sealed class ErrorReasonMeasuredTests
{
    [TestMethod]
    [DataRow("+", "1 s:x", "+: unacceptable types int, string with values 1, \"x\"")]
    [DataRow("+", "error 1", "+: unacceptable types error, int with values (error), 1")]
    [DataRow("-", "s:x", "-: unacceptable type string with value \"x\"")]
    [DataRow("-", "s:x 1", "-: unacceptable types string, int with values \"x\", 1")]
    [DataRow("*", "s:x 1", "*: unacceptable types string, int with values \"x\", 1")]
    [DataRow("/", "s:x 1", "/: unacceptable types string, int with values \"x\", 1")]
    [DataRow("//", "s:x 1", "//: unacceptable types string, int with values \"x\", 1")]
    [DataRow("%", "s:x 1", "%: unacceptable types string, int with values \"x\", 1")]
    [DataRow("**", "s:x 1", "**: unacceptable types string, int with values \"x\", 1")]
    [DataRow("pow", "s:x 1", "**: unacceptable types string, int with values \"x\", 1")]
    [DataRow(".+", "s:x 1", ".+: unacceptable types string, int with values \"x\", 1")]
    [DataRow("&", "1.5 1", "&: unacceptable types float, int with values 1.5, 1")]
    [DataRow(">>", "1.5 1", ">>>: unacceptable types float, int with values 1.5, 1")]
    [DataRow(">>>", "1.5 1", ">>: unacceptable types float, int with values 1.5, 1")]
    [DataRow(".", "1 array", ".: unacceptable types int, array with values 1, [1]")]
    [DataRow(".", "array 1", ".: unacceptable types array, int with values [1], 1")]
    [DataRow(".", "error s:y", ".: unacceptable types error, string with values (error), \"y\"")]
    [DataRow("madd", "1 2 0", "madd: zero modulus")]
    [DataRow("mexp", "2 -1 5", "mexp: negative exponent disallowed; got -1")]
    public void Arithmetic_Error_NamesWhatMlrNames(string name, string arguments, string expected) =>
        Assert.AreEqual(expected, MathCalls.Reason(name, arguments));

    [TestMethod]
    [DataRow("abs", "s:x", "abs: unacceptable type string with value \"x\"")]
    [DataRow("sgn", "true", "sgn: unacceptable type bool with value true")]
    [DataRow("exp", "s:x", "exp: unacceptable type string with value \"x\"")]
    [DataRow("cbrt", "s:x", "atan: unacceptable type string with value \"x\"")]
    [DataRow("atan2", "1 s:x", "atan2: unacceptable types int, string with values 1, \"x\"")]
    [DataRow("roundm", "s:x 1", "roundm: unacceptable types string, int with values \"x\", 1")]
    [DataRow("logifit", "1 2 s:x", "logifit: unacceptable types int, int with values 1, 2")]
    [DataRow("min", "error", "min: unacceptable types error, error with values (error), (error)")]
    [DataRow("max", "1 error", "max: unacceptable types int, error with values 1, (error)")]
    [DataRow("urandint", "1 s:x", "urandint: unacceptable value \"x\" with type string; needed type int")]
    [DataRow("urandrange", "s:x 1", "urandrange: unacceptable value \"x\" with type string; needed type int or float")]
    [DataRow("urandelement", "1", "urandelement: unacceptable value 1 with type int; needed type array")]
    [DataRow("urandelement", "emptyarray", "urandelement: received a zero-length array as input")]
    public void Math_Error_NamesWhatMlrNames(string name, string arguments, string expected) =>
        Assert.AreEqual(expected, MathCalls.Reason(name, arguments));

    [TestMethod]
    [DataRow("==", "1 error", "==: unacceptable types int, error with values 1, (error)")]
    [DataRow(">=", "error 1", ">=: unacceptable types error, int with values (error), 1")]
    [DataRow("<=>", "1 error", "<=>: unacceptable types int, error with values 1, (error)")]
    [DataRow("!", "1", "!: unacceptable type int with value 1")]
    [DataRow("&&", "true 1", "&&: unacceptable value 1 with type int; needed type absent or boolean")]
    [DataRow("&&", "1 true", "&&: unacceptable type int with value 1")]
    [DataRow("||", "absent 1", "||: unacceptable value 1 with type int; needed type absent or boolean")]
    [DataRow("^^", "1 true", "^^: unacceptable type int with value 1")]
    [DataRow("?:", "s:x 1 2", "?:: unacceptable value \"x\" with type string; needed type boolean")]
    [DataRow("=~", "s:x 1", "=~: unacceptable value 1 with type int; needed type string")]
    [DataRow("!=~", "s:x 1", "=~: unacceptable value 1 with type int; needed type string")]
    public void Boolean_Error_NamesWhatMlrNames(string name, string arguments, string expected) =>
        Assert.AreEqual(expected, MathCalls.Reason(name, arguments));

    [TestMethod]
    [DataRow("int", "s:x", "int: unacceptable value \"x\" with type string")]
    [DataRow("int", "map", "int: unacceptable type map with value {}")]
    [DataRow("int", "s:x 16", "int: unacceptable value \"x\" with type string")]
    [DataRow("int", "1 s:x", "int: unacceptable types int, string with values 1, \"x\"")]
    [DataRow("float", "s:x", "float: unacceptable value \"x\" with type string")]
    [DataRow("float", "map", "float: unacceptable type map with value {}")]
    [DataRow("boolean", "s:x", "boolean: unacceptable value \"x\" with type string")]
    [DataRow("boolean", "map", "boolean: unacceptable type map with value {}")]
    [DataRow("bytes", "1", "bytes: unacceptable type int with value 1")]
    public void Conversion_Error_NamesWhatMlrNames(string name, string arguments, string expected) =>
        Assert.AreEqual(expected, MathCalls.Reason(name, arguments));

    [TestMethod]
    [DataRow("system", "s:x", "system: disabled by --no-shell / MLR_NO_SHELL")]
    [DataRow("exec", "s:x", "exec: disabled by --no-shell / MLR_NO_SHELL")]
    public void SystemAndExec_CommandsDisabled_SaySo(string name, string arguments, string expected) =>
        Assert.AreEqual(expected, ReasonFrom(new ScriptedSystemRunner { CommandsAreDisabled = true }, name, MillerValue.FromString(arguments[2..])));

    [TestMethod]
    public void SystemFunctions_OtherErrors_NameWhatMlrNames()
    {
        ScriptedSystemRunner runner = new();

        Assert.AreEqual("system: unacceptable value 3 with type int; needed type string", ReasonFrom(runner, "system", MillerValue.FromInt(3)));
        Assert.AreEqual("exec: zero-length input given", ReasonFrom(runner, "exec"));
        Assert.AreEqual("system: unacceptable value 3 with type int; needed type string", ReasonFrom(runner, "stat", MillerValue.FromInt(3)));
        Assert.AreEqual("could not retrieve system hostname", ReasonFrom(runner, "hostname"));
        Assert.AreEqual("next() is only available in mlr script mode", ReasonFrom(runner, "next"));
    }

    /// <summary>mlr gives the operating system's or Go's own text here, which snip does not have yet: it gives no reason instead of one of its own.</summary>
    [TestMethod]
    public void SystemFunctions_CommandThatFailed_GiveNoReason()
    {
        Assert.IsNull(ReasonFrom(new ScriptedSystemRunner(), "system", MillerValue.FromString("x")));
        Assert.IsNull(ReasonFrom(new ScriptedSystemRunner(), "exec", MillerValue.FromString("x")));
    }

    private static string? ReasonFrom(ScriptedSystemRunner runner, string name, params MillerValue[] arguments)
    {
        using MillerErrorReasons reasons = MillerErrorReasons.StartRun();
        reasons.AreKept = true;
        SystemCalls calls = new(runner);
        MillerValue result = calls.Call(name, arguments);
        Assert.AreEqual(MillerValueKind.Error, result.Kind);
        return result.ErrorReason;
    }
}
