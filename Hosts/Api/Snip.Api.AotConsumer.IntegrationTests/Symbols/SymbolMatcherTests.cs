namespace Snip.Api.AotConsumer.Symbols;

[TestClass]
public sealed class SymbolMatcherTests
{
    private sealed class FakeFormat(string? binaryId, string? symbolId) : INativeSymbolFormat
    {
        public string? ReadBinaryId(byte[] binary) => binaryId;

        public string? ReadSymbolId(byte[] symbols) => symbolId;

        public int SymbolIdOffset(byte[] symbols) => 1;

        public IReadOnlyList<NativeFunction> ReadFunctions(byte[] binary, byte[] symbols) => [];
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void Matches_EqualIds_IsTrue()
    {
        bool matches = SymbolMatcher.Matches(new FakeFormat("AB", "AB"), [], []);

        Assert.IsTrue(matches);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void Matches_DifferentIds_IsFalse()
    {
        bool matches = SymbolMatcher.Matches(new FakeFormat("AB", "AC"), [], []);

        Assert.IsFalse(matches);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void Matches_BinaryWithoutAnId_IsFalseEvenWhenBothAreNull()
    {
        bool matches = SymbolMatcher.Matches(new FakeFormat(null, null), [], []);

        Assert.IsFalse(matches);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void WithAlteredId_Symbols_FlipsOnlyTheIdByte()
    {
        byte[] symbols = [1, 2, 3];

        byte[] altered = SymbolMatcher.WithAlteredId(new FakeFormat("A", "A"), symbols);

        CollectionAssert.AreEqual(new byte[] { 1, 0xFD, 3 }, altered);
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, symbols);
    }

    [TestMethod]
    [TestCategory("Integration")]
    [DataRow("AotConsumer_Program___Main_", true)]
    [DataRow("main", true)]
    [DataRow("_main", true)]
    [DataRow("__managed__Main", true)]
    [DataRow("S_P_CoreLib_Foo", false)]
    public void IsEntryPointName_Name_RecognisesTheConsumersMain(string name, bool expected)
    {
        bool actual = SymbolMatcher.IsEntryPointName(name);

        Assert.AreEqual(expected, actual);
    }
}
