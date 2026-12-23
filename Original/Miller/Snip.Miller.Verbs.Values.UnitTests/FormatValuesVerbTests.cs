using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Values;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class FormatValuesVerbTests
{
    [TestMethod]
    [DataRow(new string[0], "a=31,b=2.500000,c=abc,d=\n", DisplayName = "defaults")]
    [DataRow(new[] { "-n" }, "a=31.000000,b=2.500000,c=abc,d=\n", DisplayName = "-n")]
    [DataRow(new[] { "-n", "-f", "%d" }, "a=31,b=2,c=abc,d=\n", DisplayName = "-n with an integer format")]
    [DataRow(new[] { "-i", "%08llx", "-f", "%.3le", "-s", "[%5s]" }, "a=0000001f,b=2.500e+00,c=[  abc],d=[     ]\n", DisplayName = "all three")]
    [DataRow(new[] { "-i", "%s", "-f", "%s!", "-s", "%d" }, "a=0x1F,b=2.5!,c=abc,d=\n", DisplayName = "text formats keep a number's text, number formats a string")]
    [DataRow(new[] { "-s", "%_d" }, "a=31,b=2.500000,c=abc,d=\n", DisplayName = "a grouping format is a number's")]
    [DataRow(new[] { "-i", "%99999999999d" }, "a=%!(NOVERB)%!(EXTRA int64=31),b=2.500000,c=abc,d=\n", DisplayName = "a width too large to read")]
    public void Run_Flags_FormatsAsMiller(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(FormatValuesVerb.Entry).Run("a=0x1F,b=2.5,c=abc,d=\n", flags));

    [TestMethod]
    public void TransformRecord_Boolean_StaysAsItIs() =>
        Assert.AreSame(MillerValue.True, SingleRecordRun.Change(FormatValuesVerb.Entry, MillerValue.True, "-s", "<%s>"));

    [TestMethod]
    [DataRow(new[] { "-i", "%d%s" }, "mlr: unhandled format string \"%d%s\": needs no \"%\" after the first\n")]
    [DataRow(new[] { "-f", "" }, "mlr: unhandled format string \"\": no leading \"%\"\n")]
    [DataRow(new[] { "-f", "z", "-i", "y", "-s", "x" }, "mlr: unhandled format string \"x\": no leading \"%\"\n")]
    public void Construct_FormatItCannotUse_StopsWithTheMessageOnBothStreams(string[] flags, string expected)
    {
        VerbTestRun run = new(FormatValuesVerb.Entry);

        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => run.Parse(flags).Construct(run.Surroundings()));

        Assert.AreEqual((expected, expected), (exception.StandardOutputText, exception.StandardErrorText));
    }

    [TestMethod]
    [DataRow("-i")]
    [DataRow("-f")]
    [DataRow("-s")]
    public void Parse_FlagWithoutValue_IsRefused(string flag) =>
        Assert.AreEqual($"mlr format-values: option \"{flag}\" missing argument(s)\n", new VerbTestRun(FormatValuesVerb.Entry).Parse(flag).StandardError);
}
