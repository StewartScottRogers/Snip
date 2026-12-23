using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// The registration of the date builtins: jq-1.8.2's <c>builtins</c> lists exactly these eleven date functions, and
/// <c>date</c>, <c>dateadd</c> and <c>datesub</c> (gone from jq-1.8) are compile errors.
/// </summary>
[TestClass]
public sealed class JqDateBuiltinsTests
{
    [TestMethod]
    [DataRow("now", 0)]
    [DataRow("mktime", 0)]
    [DataRow("gmtime", 0)]
    [DataRow("localtime", 0)]
    [DataRow("strftime", 1)]
    [DataRow("strflocaltime", 1)]
    [DataRow("strptime", 1)]
    [DataRow("todate", 0)]
    [DataRow("fromdate", 0)]
    [DataRow("todateiso8601", 0)]
    [DataRow("fromdateiso8601", 0)]
    public void Register_Catalogue_AddsTheBuiltin(string name, int arity)
    {
        JqBuiltinCatalogue catalogue = new();

        JqDateBuiltins.Register(catalogue, TimeProvider.System, JqDatePlatform.Linux);

        Assert.IsTrue(catalogue.TryFind(name, arity, out IJqBuiltin? builtin));
        Assert.AreEqual(name, builtin.Name);
        Assert.AreEqual(arity, builtin.Arity);
    }

    [TestMethod]
    [DataRow("1425599621|date", "date/0", 12)]
    [DataRow("1425599621|dateadd(\"seconds\";10)", "dateadd/2", 12)]
    [DataRow("1425599621|datesub(\"seconds\";10)", "datesub/2", 12)]
    public void Register_RemovedBuiltins_AreNotDefined(string program, string name, int column)
    {
        string expected = $"jq: error: {name} is not defined at <top-level>, line 1, column {column}:\n    {program}\n"
            + new string(' ', column + 3) + new string('^', name.Length - 2) + "\njq: 1 compile error\n";

        Assert.AreEqual(expected, DateProgramRunner.CompileErrors(program));
    }

    [TestMethod]
    public void Register_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqDateBuiltins.Register(null!, TimeProvider.System, JqDatePlatform.Linux));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqDateBuiltins.Register(new JqBuiltinCatalogue(), null!, JqDatePlatform.Linux));
    }

    [TestMethod]
    public void Register_NowAndLocalTime_ReadTheInjectedClockAndZone()
    {
        JqBuiltinCatalogue catalogue = new();
        JqDateBuiltins.Register(catalogue, new FixedClock(DateProgramRunner.MeasuredNow, FixedClock.Arizona), JqDatePlatform.Windows);
        catalogue.TryFind("now", 0, out IJqBuiltin? now);

        JqValue seconds = now!.Invoke(JqValue.Null, []);

        Assert.AreEqual(1425599621.5, ((JqNumber)seconds).Value);
        Assert.AreEqual("[2015,2,5,16,53,41.5,4,63]", DateProgramRunner.Run("now|localtime"));
    }
}
