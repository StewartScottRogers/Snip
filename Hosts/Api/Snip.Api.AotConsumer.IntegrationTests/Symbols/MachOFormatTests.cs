namespace Snip.Api.AotConsumer.Symbols;

[TestClass]
public sealed class MachOFormatTests
{
    private readonly MachOFormat _format = new();

    [TestMethod]
    [TestCategory("Integration")]
    public void Matches_SameUuid_IsTrue()
    {
        byte[] binary = FixtureBuilders.MachO(FixtureBuilders.Id, "_main", 0x1000);
        byte[] dwarf = FixtureBuilders.MachO(FixtureBuilders.Id, "_main", 0x1000);

        bool matches = SymbolMatcher.Matches(_format, binary, dwarf);

        Assert.IsTrue(matches);
        Assert.AreEqual(Convert.ToHexString(FixtureBuilders.Id), _format.ReadBinaryId(binary));
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void Matches_DwarfWithOneByteOfUuidAltered_IsFalse()
    {
        byte[] binary = FixtureBuilders.MachO(FixtureBuilders.Id, "_main", 0x1000);
        byte[] dwarf = FixtureBuilders.MachO(FixtureBuilders.Id, "_main", 0x1000);

        bool matches = SymbolMatcher.Matches(_format, binary, SymbolMatcher.WithAlteredId(_format, dwarf));

        Assert.IsFalse(matches);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void Parse_BytesThatAreNotMachO64_Throws()
    {
        byte[] garbage = new byte[100];

        Assert.ThrowsExactly<InvalidDataException>(() => MachOFile.Parse(garbage));
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void ReadSymbolId_MachOWithoutUuidCommand_IsNullAndOffsetThrows()
    {
        byte[] noUuid = FixtureBuilders.MachO(FixtureBuilders.Id, "_main", 0x1000);
        noUuid[32 + 152] = 0x7F;

        Assert.IsNull(_format.ReadSymbolId(noUuid));
        Assert.ThrowsExactly<InvalidDataException>(() => _format.SymbolIdOffset(noUuid));
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void ReadFunctions_SymbolInTextSection_IsSizedToTheSectionEndAndExecutable()
    {
        byte[] dwarf = FixtureBuilders.MachO(FixtureBuilders.Id, "_main", 0x1010);

        IReadOnlyList<NativeFunction> functions = _format.ReadFunctions([], dwarf);

        Assert.AreEqual(new NativeFunction("_main", 0xF0, true), functions.Single());
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void ReadFunctions_SectionWithoutInstructions_IsNotExecutable()
    {
        byte[] dwarf = FixtureBuilders.MachO(FixtureBuilders.Id, "_data", 0x1010, executable: false);

        IReadOnlyList<NativeFunction> functions = _format.ReadFunctions([], dwarf);

        Assert.IsFalse(functions.Single().InExecutableSection);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void ReadFunctions_SymbolOutsideItsSection_IsNotInside()
    {
        byte[] dwarf = FixtureBuilders.MachO(FixtureBuilders.Id, "_far", 0x5000);

        IReadOnlyList<NativeFunction> functions = _format.ReadFunctions([], dwarf);

        Assert.IsFalse(functions.Single().InExecutableSection);
        Assert.AreEqual(0UL, functions.Single().Size);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void ReadFunctions_SymbolFileWithoutSymbolTable_FallsBackToTheBinaryAndThenToEmpty()
    {
        byte[] binary = FixtureBuilders.MachO(FixtureBuilders.Id, "_main", 0x1000);
        byte[] dwarf = DropSymtab(FixtureBuilders.MachO(FixtureBuilders.Id, "_main", 0x1000));

        IReadOnlyList<NativeFunction> fallback = _format.ReadFunctions(binary, dwarf);
        IReadOnlyList<NativeFunction> none = _format.ReadFunctions(dwarf, dwarf);

        Assert.AreEqual("_main", fallback.Single().Name);
        Assert.IsEmpty(none);
    }

    // Renames the LC_SYMTAB command (the third, after the segment and the UUID) to an unknown command.
    private static byte[] DropSymtab(byte[] machO)
    {
        byte[] copy = [.. machO];
        copy[32 + 152 + 24] = 0x7F;
        return copy;
    }
}
