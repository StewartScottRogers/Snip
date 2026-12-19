namespace Snip.Api.AotConsumer.Symbols;

[TestClass]
public sealed class ElfFormatTests
{
    private readonly ElfFormat _format = new();

    [TestMethod]
    [TestCategory("Integration")]
    public void Matches_SameBuildId_IsTrue()
    {
        byte[] binary = FixtureBuilders.Elf(FixtureBuilders.Id, "main", 8, 1);
        byte[] dbg = FixtureBuilders.Elf(FixtureBuilders.Id, "main", 8, 1);

        bool matches = SymbolMatcher.Matches(_format, binary, dbg);

        Assert.IsTrue(matches);
        Assert.AreEqual(Convert.ToHexString(FixtureBuilders.Id), _format.ReadBinaryId(binary));
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void Matches_DbgWithOneByteOfBuildIdAltered_IsFalse()
    {
        byte[] binary = FixtureBuilders.Elf(FixtureBuilders.Id, "main", 8, 1);
        byte[] dbg = FixtureBuilders.Elf(FixtureBuilders.Id, "main", 8, 1);

        bool matches = SymbolMatcher.Matches(_format, binary, SymbolMatcher.WithAlteredId(_format, dbg));

        Assert.IsFalse(matches);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void SymbolIdOffset_ElfWithoutBuildIdNote_Throws()
    {
        byte[] noNote = FixtureBuilders.Elf([], "main", 8, 1);

        Assert.IsNull(_format.ReadSymbolId(noNote));
        Assert.ThrowsExactly<InvalidDataException>(() => _format.SymbolIdOffset(noNote));
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void Parse_BytesThatAreNotElf64_Throws()
    {
        byte[] garbage = new byte[100];

        Assert.ThrowsExactly<InvalidDataException>(() => ElfFile.Parse(garbage));
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void ReadFunctions_FunctionInTextSection_IsSizedAndExecutable()
    {
        byte[] dbg = FixtureBuilders.Elf(FixtureBuilders.Id, "AotConsumer_Program___Main_", 49, 1);

        IReadOnlyList<NativeFunction> functions = _format.ReadFunctions([], dbg);

        Assert.AreEqual(new NativeFunction("AotConsumer_Program___Main_", 49, true), functions.Single());
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void ReadFunctions_FunctionInNonExecutableSection_IsNotExecutable()
    {
        byte[] dbg = FixtureBuilders.Elf(FixtureBuilders.Id, "data", 49, 2);

        IReadOnlyList<NativeFunction> functions = _format.ReadFunctions([], dbg);

        Assert.IsFalse(functions.Single().InExecutableSection);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void ReadFunctions_SymbolFileWithoutSymbolTable_FallsBackToTheBinary()
    {
        byte[] binary = FixtureBuilders.Elf(FixtureBuilders.Id, "main", 8, 1);
        byte[] dbg = BlankSymtabType(FixtureBuilders.Elf(FixtureBuilders.Id, "main", 8, 1));

        IReadOnlyList<NativeFunction> functions = _format.ReadFunctions(binary, dbg);

        Assert.AreEqual("main", functions.Single().Name);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void ReadFunctions_NeitherFileHasASymbolTable_IsEmpty()
    {
        byte[] stripped = BlankSymtabType(FixtureBuilders.Elf(FixtureBuilders.Id, "main", 8, 1));

        IReadOnlyList<NativeFunction> functions = _format.ReadFunctions(stripped, stripped);

        Assert.IsEmpty(functions);
    }

    // Turns the .symtab section header (index 3) into a SHT_PROGBITS one, so the file reads as having no symbol table.
    private static byte[] BlankSymtabType(byte[] elf)
    {
        byte[] copy = [.. elf];
        int table = (int)BitConverter.ToUInt64(copy, 0x28);
        copy[table + (3 * 64) + 4] = 1;
        return copy;
    }
}
