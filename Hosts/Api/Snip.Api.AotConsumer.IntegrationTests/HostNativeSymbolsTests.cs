using Snip.Api.AotConsumer.Symbols;

namespace Snip.Api.AotConsumer;

/// <summary>The published consumer's native symbols against its native binary, on the host OS.</summary>
[TestClass]
public sealed class HostNativeSymbolsTests
{
    [TestMethod]
    [TestCategory("Integration")]
    public void Native_Symbols_Match_The_Binary()
    {
        (INativeSymbolFormat format, byte[] binary, byte[] symbols) = Load();

        bool matches = SymbolMatcher.Matches(format, binary, symbols);
        bool alteredMatches = SymbolMatcher.Matches(format, binary, SymbolMatcher.WithAlteredId(format, symbols));

        Assert.IsTrue(matches, $"Binary identity '{format.ReadBinaryId(binary)}' differs from symbol identity '{format.ReadSymbolId(symbols)}'.");
        Assert.IsNotNull(format.ReadBinaryId(binary));
        Assert.IsFalse(alteredMatches, "A symbol file with one byte of its identity altered still matched, so the matcher does not discriminate.");
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void Symbol_Table_Exposes_A_Sized_Function_In_An_Executable_Section()
    {
        (INativeSymbolFormat format, byte[] binary, byte[] symbols) = Load();

        IReadOnlyList<NativeFunction> functions = format.ReadFunctions(binary, symbols);

        NativeFunction[] entryPoints = [.. functions.Where(f => SymbolMatcher.IsEntryPointName(f.Name) && f.Size > 0 && f.InExecutableSection)];
        Assert.IsNotEmpty(
            entryPoints,
            $"No sized entry point in an executable section among {functions.Count} functions. Names containing 'Main': "
            + string.Join(", ", functions.Where(f => f.Name.Contains("Main", StringComparison.Ordinal)).Select(f => $"{f.Name} (size {f.Size}, executable {f.InExecutableSection})")));
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void Debug_Info_Is_Not_Disabled_By_Aot()
    {
        PublishedConsumer consumer = PublishedConsumer.Current;
        InconclusiveWhenNotPublished(consumer);
        string template = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Consumer", "AotConsumer.csproj.template"));
        string[] arguments = [.. PublishedConsumer.PublishArguments("out")];

        string? symbolFile = HostSymbols.SymbolFilePath(consumer);

        string[] forbidden = ["DebugType", "StripSymbols", "DebugSymbols", "NativeDebugSymbols"];
        foreach (string word in forbidden)
        {
            Assert.DoesNotContain(word, string.Join(' ', arguments), StringComparison.OrdinalIgnoreCase, "The publish command line mentions " + word);
            Assert.DoesNotContain(word, template, StringComparison.OrdinalIgnoreCase, "The consumer project mentions " + word);
        }

        Assert.IsNotNull(symbolFile, "No native symbol file was written.");
        Assert.IsGreaterThan(0, new FileInfo(symbolFile).Length, "The native symbol file is empty.");
        Assert.IsNotEmpty(HostSymbols.Format.ReadFunctions(File.ReadAllBytes(consumer.ExecutablePath), File.ReadAllBytes(symbolFile)), "The symbol file describes no function.");
    }

    private static (INativeSymbolFormat Format, byte[] Binary, byte[] Symbols) Load()
    {
        PublishedConsumer consumer = PublishedConsumer.Current;
        InconclusiveWhenNotPublished(consumer);
        string? symbolFile = HostSymbols.SymbolFilePath(consumer);
        Assert.IsNotNull(symbolFile, "No native symbol file beside the binary in " + consumer.PublishDirectory);
        return (HostSymbols.Format, File.ReadAllBytes(consumer.ExecutablePath), File.ReadAllBytes(symbolFile));
    }

    // The ILCompiler pack or the platform linker is missing: not a Snip failure (BL-267's first test reports a failed publish).
    private static void InconclusiveWhenNotPublished(PublishedConsumer consumer)
    {
        if (consumer.Publish.ExitCode == 0)
        {
            return;
        }

        string output = consumer.Publish.Output;
        bool offline = output.Contains("NU1101", StringComparison.Ordinal) && output.Contains("ILCompiler", StringComparison.OrdinalIgnoreCase);
        bool noLinker = output.Contains("Platform linker not found", StringComparison.OrdinalIgnoreCase)
            || output.Contains("Unable to find vswhere", StringComparison.OrdinalIgnoreCase);
        Assert.IsTrue(offline || noLinker, "dotnet publish failed:" + Environment.NewLine + output);
        Assert.Inconclusive("The Native AOT toolchain is not available on this machine:" + Environment.NewLine + output);
    }
}
