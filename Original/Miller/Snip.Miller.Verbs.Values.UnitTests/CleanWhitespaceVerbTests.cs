using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Values;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class CleanWhitespaceVerbTests
{
    [TestMethod]
    [DataRow(new string[0], "a b=3,ab=x y\n", DisplayName = "names and values")]
    [DataRow(new[] { "-k" }, "a b=3,ab= x   y \n", DisplayName = "-k")]
    [DataRow(new[] { "--keys-only" }, "a b=3,ab= x   y \n", DisplayName = "--keys-only")]
    [DataRow(new[] { "-v" }, " a  b =1,ab=x y,a b=3\n", DisplayName = "-v")]
    [DataRow(new[] { "--values-only" }, " a  b =1,ab=x y,a b=3\n", DisplayName = "--values-only")]
    [DataRow(new[] { "-k", "-v" }, " a  b =1,ab=x y,a b=3\n", DisplayName = "the last flag wins")]
    public void Run_Flags_CleansAsMiller(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(CleanWhitespaceVerb.Entry).Run(" a  b = 1  ,ab= x   y ,a b=3\n", flags));

    [TestMethod]
    public void TransformRecord_CleanedNumber_IsANumber() =>
        Assert.AreEqual(1L, SingleRecordRun.Change(CleanWhitespaceVerb.Entry, MillerValue.FromString(" 1 ")).IntValue);

    [TestMethod]
    public void TransformRecord_Array_IsItsJsonText() =>
        Assert.AreEqual("[\"a  b\"]", SingleRecordRun.Change(CleanWhitespaceVerb.Entry, MillerValue.FromArray([MillerValue.FromString("a  b")])).OutputText);

    [TestMethod]
    public void TransformRecord_Boolean_StaysABoolean() =>
        Assert.AreSame(MillerValue.True, SingleRecordRun.Change(CleanWhitespaceVerb.Entry, MillerValue.True));

    [TestMethod]
    public void Parse_UnknownFlag_IsRefused() =>
        Assert.AreEqual("mlr clean-whitespace: option \"-q\" not recognized\n", new VerbTestRun(CleanWhitespaceVerb.Entry).Parse("-q").StandardError);
}
