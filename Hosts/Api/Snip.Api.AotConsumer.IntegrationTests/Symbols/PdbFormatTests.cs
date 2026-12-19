namespace Snip.Api.AotConsumer.Symbols;

[TestClass]
public sealed class PdbFormatTests
{
    private static readonly Guid Identity = new("bc5a72c9-cfc8-4515-b6c7-bae35b683ea5");
    private readonly PdbFormat _format = new();

    [TestMethod]
    [TestCategory("Integration")]
    public void Matches_PeAndPdbWithSameGuidAndAge_IsTrue()
    {
        byte[] pe = FixtureBuilders.Pe(Identity);
        byte[] pdb = FixtureBuilders.Pdb(Identity, 1, "Main", 10, 1, 0);

        bool matches = SymbolMatcher.Matches(_format, pe, pdb);

        Assert.IsTrue(matches);
        Assert.AreEqual(Identity + " age 1", _format.ReadBinaryId(pe));
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void Matches_PdbWithOneByteOfGuidAltered_IsFalse()
    {
        byte[] pe = FixtureBuilders.Pe(Identity);
        byte[] pdb = FixtureBuilders.Pdb(Identity, 1, "Main", 10, 1, 0);

        bool matches = SymbolMatcher.Matches(_format, pe, SymbolMatcher.WithAlteredId(_format, pdb));

        Assert.IsFalse(matches);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void Matches_PdbWithDifferentAge_IsFalse()
    {
        byte[] pe = FixtureBuilders.Pe(Identity);
        byte[] pdb = FixtureBuilders.Pdb(Identity, 2, "Main", 10, 1, 0);

        bool matches = SymbolMatcher.Matches(_format, pe, pdb);

        Assert.IsFalse(matches);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void ReadBinaryId_PeWithoutDebugDirectory_IsNull()
    {
        byte[] pe = FixtureBuilders.Pe(Identity, includeDebugDirectory: false);

        string? id = _format.ReadBinaryId(pe);

        Assert.IsNull(id);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void ReadSymbolId_BytesThatAreNotMsf_Throws()
    {
        byte[] notMsf = new byte[200];

        Assert.ThrowsExactly<InvalidDataException>(() => _format.ReadSymbolId(notMsf));
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void ReadFunctions_ProcedureInsideExecutableSection_IsSizedAndExecutable()
    {
        byte[] pe = FixtureBuilders.Pe(Identity);
        byte[] pdb = FixtureBuilders.Pdb(Identity, 1, "AotConsumer_Program___Main_", 16, 1, 0);

        IReadOnlyList<NativeFunction> functions = _format.ReadFunctions(pe, pdb);

        Assert.HasCount(1, functions);
        Assert.AreEqual(new NativeFunction("AotConsumer_Program___Main_", 16, true), functions[0]);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void ReadFunctions_ProcedureInDataSection_IsNotInExecutableSection()
    {
        byte[] pdb = FixtureBuilders.Pdb(Identity, 1, "Data", 16, 1, 0);

        IReadOnlyList<NativeFunction> functions = PdbFormat.ReadFunctions(pdb, [new SectionInfo(0x100, false)]);

        Assert.IsFalse(functions.Single().InExecutableSection);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void ReadFunctions_ProcedureRunningPastTheSection_IsNotInside()
    {
        byte[] pdb = FixtureBuilders.Pdb(Identity, 1, "Long", 0x200, 1, 0);

        IReadOnlyList<NativeFunction> functions = PdbFormat.ReadFunctions(pdb, [new SectionInfo(0x100, true)]);

        Assert.IsFalse(functions.Single().InExecutableSection);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void ReadFunctions_SegmentThatIsNotASection_IsNotInside()
    {
        byte[] pdb = FixtureBuilders.Pdb(Identity, 1, "Lost", 4, 9, 0);

        IReadOnlyList<NativeFunction> functions = PdbFormat.ReadFunctions(pdb, [new SectionInfo(0x100, true)]);

        Assert.IsFalse(functions.Single().InExecutableSection);
    }
}
