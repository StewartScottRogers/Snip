using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Values;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0, but for the é of utf8-to-latin1, which mlr writes as one byte (BL-640).</summary>
[TestClass]
public sealed class Latin1VerbsTests
{
    [TestMethod]
    public void Latin1ToUtf8_Strings_ReadsEachByteAsACharacter() =>
        Assert.AreEqual("a=Ã©,é=x,n=5,z=\n", new VerbTestRun(Latin1Verbs.Latin1ToUtf8).Run("a=é,é=x,n=5,z=\n"));

    [TestMethod]
    public void Utf8ToLatin1_Strings_GivesAnErrorOutsideLatin1() =>
        Assert.AreEqual("a=é,é=(error),n=5,z=\n", new VerbTestRun(Latin1Verbs.Utf8ToLatin1).Run("a=é,é=日,n=5,z=\n"));

    [TestMethod]
    [DataRow("latin1-to-utf8")]
    [DataRow("utf8-to-latin1")]
    public void TransformRecord_Map_StaysAsItIs(string verb)
    {
        MillerMap inner = new();
        inner.Put("x", MillerValue.FromString("é日"));

        MillerValue changed = SingleRecordRun.Change(ValuesVerbCatalogue.Verbs.Single(entry => entry.Name == verb), MillerValue.FromMap(inner));

        Assert.AreEqual("é日", changed.MapValue.Get("x").OutputText);
    }

    [TestMethod]
    [DataRow("latin1-to-utf8")]
    [DataRow("utf8-to-latin1")]
    public void Parse_AnyFlag_IsRefused(string verb) =>
        Assert.AreEqual($"mlr {verb}: option \"-q\" not recognized\n", new VerbTestRun(ValuesVerbCatalogue.Verbs.Single(entry => entry.Name == verb)).Parse("-q").StandardError);
}
