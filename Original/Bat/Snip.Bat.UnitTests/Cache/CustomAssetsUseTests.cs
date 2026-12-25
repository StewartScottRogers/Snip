using System.Buffers.Binary;
using Snip.Bat.UserFiles;
using Snip.SideEffects;
using Snip.UserSettings;

namespace Snip.Bat.Cache;

/// <summary>Runs that use a cache of custom syntaxes and themes, or build one by themselves, as the pinned bat 0.27.0 did, measured 2026-12-23.</summary>
[TestClass]
public sealed class CustomAssetsUseTests
{
    private static readonly string[] Coloured = ["--color=always", "--style=plain", "--paging=never"];
    private static readonly string[] Mine = [.. Coloured, "--theme=Mine", "a.foo"];

    // The keyword in Mine's colour, #010203, as an 8-bit terminal shows it.
    private const string Highlighted = "\u001b[38;5;16mfoo\u001b[0m";

    [TestMethod]
    public void Run_AfterABuild_FindsTheSyntaxAndTheTheme()
    {
        using AssetsDirectory directory = Built();

        StringAssert.Contains(directory.System.Run("--list-languages").Output, "\nFoo:foo\n");
        StringAssert.Contains(directory.System.Run("--list-languages", "--decorations=always").Output, "\nFoo ");
        StringAssert.Contains(directory.System.Run("--list-themes").Output, "\nMine\n");
        StringAssert.Contains(directory.System.Run("--list-themes", "--color=always", "--paging=never").Output, "\u001b[1mMine\u001b[0m");
        BatRunResult byExtension = directory.System.Run(Mine);
        Assert.AreEqual(new BatRunResult(0, byExtension.Output, string.Empty), byExtension);
        StringAssert.StartsWith(byExtension.Output, Highlighted);
        Assert.AreEqual(byExtension, directory.System.Run([.. Mine, "-l", "foo"]));
        Assert.AreEqual(byExtension, directory.System.Run([.. Mine, "-l", "Foo"]));
        Assert.AreEqual(byExtension, directory.System.Run([.. Mine, "-m", "*.foo:Foo"]));
        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), directory.System.Run("a.txt"));
    }

    [TestMethod]
    public void Run_NoCustomAssets_UsesTheBuiltInOnesAndBuildsNothing()
    {
        using AssetsDirectory directory = Built();
        File.Delete(directory.CacheFile);
        string[] before = directory.Contents();
        BatTestSystem without = new();

        Assert.AreEqual(without.Run("--list-themes"), directory.System.Run("--no-custom-assets", "--list-themes"));
        Assert.AreEqual(without.Run("--list-languages"), directory.System.Run("--no-custom-assets", "--list-languages"));
        Assert.AreEqual(new BatRunResult(1, string.Empty, BatRunResult.ErrorPrefix + "unknown syntax: 'Foo'\n"), directory.System.Run("--no-custom-assets", "-l", "Foo", "a.foo"));
        StringAssert.Contains(directory.System.Run(["--no-custom-assets", .. Mine]).Error, "Unknown theme 'Mine', using default.");
        Assert.AreEqual(0, directory.System.Run("--no-custom-assets", "--help").ExitCode);
        CollectionAssert.AreEqual(before, directory.Contents());
    }

    [TestMethod]
    public void Run_NoCustomAssetsWithACache_DoesNotReadIt()
    {
        using AssetsDirectory directory = Built();

        Assert.DoesNotContain("Mine", directory.System.Run("--no-custom-assets", "--list-themes").Output);
    }

    [TestMethod]
    public void Run_BlankCache_HoldsPlainTextAndTheCustomOnesAlone()
    {
        using AssetsDirectory directory = Built("--blank");

        Assert.AreEqual(new BatRunResult(0, "Mine\n", string.Empty), directory.System.Run("--list-themes"));
        Assert.AreEqual(new BatRunResult(0, "Foo:foo\nPlain Text:txt\n", string.Empty), new BatRunResult(0, FirstPatterns(directory.System.Run("--list-languages").Output), string.Empty));
        StringAssert.StartsWith(directory.System.Run(Mine).Output, Highlighted);
        Assert.AreEqual(new BatRunResult(1, string.Empty, BatRunResult.ErrorPrefix + "unknown syntax: 'Rust'\n"), directory.System.Run([.. Mine, "-m", "*.foo:Rust"]));
        Assert.AreEqual(new BatRunResult(1, string.Empty, BatRunResult.ErrorPrefix + "unknown syntax: 'show-nonprintable'\n"), directory.System.Run("-A", "a.foo"));

        // bat warns so too, then panics.
        Assert.AreEqual(
            new BatRunResult(1, string.Empty, $"{BatRunResult.WarningPrefix}Unknown theme 'Nord', using default.\n{BatRunResult.ErrorPrefix}something is very wrong if the default theme is missing\n"),
            directory.System.Run([.. Coloured, "--theme=Nord", "a.foo"]));
    }

    [TestMethod]
    public void Run_BlankCacheWithoutThemes_ListsNone()
    {
        using AssetsDirectory directory = new();
        _ = directory.System.Run("cache", "--build", "--blank");

        Assert.AreEqual(new BatRunResult(0, string.Empty, string.Empty), directory.System.Run("--list-themes"));
    }

    // bat's rules send .conf files to INI, which Snip does not bundle; once the user adds a syntax of that name they reach it.
    [TestMethod]
    public void Run_SyntaxOfANameSnipLeavesOut_IsReachedByBatsRules()
    {
        using AssetsDirectory directory = new();
        directory.Write("config/syntaxes/x.sublime-syntax", AssetsDirectory.FooSyntax.Replace("name: Foo", "name: INI", StringComparison.Ordinal));

        Assert.DoesNotContain("*.conf", new BatTestSystem().Run("--list-languages").Output.Split('\n').FirstOrDefault(line => line.StartsWith("INI", StringComparison.Ordinal), string.Empty));
        _ = directory.System.Run("cache", "--build");

        StringAssert.Contains(directory.System.Run("--list-languages").Output.Split('\n').Single(line => line.StartsWith("INI:", StringComparison.Ordinal)), ",");
    }

    [TestMethod]
    [DataRow("a.txt")]
    [DataRow("--list-languages")]
    [DataRow("--list-themes")]
    [DataRow("--help")]
    [DataRow("-h")]
    public void Run_CustomFilesAndNoCache_BuildsItOnceAndSaysSoOnStandardError(string argument)
    {
        using AssetsDirectory directory = new();
        directory.WriteSources();

        BatRunResult first = directory.System.Run(argument);
        BatRunResult second = directory.System.Run(argument);

        Assert.AreEqual("bat: custom themes or syntaxes found, building cache ...\n" + directory.Written, first.Error);
        Assert.AreEqual(first with { Error = string.Empty }, second);
        Assert.AreEqual(0, first.ExitCode);
    }

    [TestMethod]
    [DataRow("--config-dir")]
    [DataRow("--cache-dir")]
    [DataRow("--version")]
    [DataRow("--diagnostic")]
    public void Run_OptionsThatNeedNoAssets_BuildNothing(string option)
    {
        using AssetsDirectory directory = new();
        directory.WriteSources();

        _ = directory.System.Run(option);

        Assert.IsFalse(Directory.Exists(directory.Cache));
    }

    [TestMethod]
    public void Run_CustomFilesWhereSideEffectsAreRefused_UsesTheBuiltInOnesSilently()
    {
        using AssetsDirectory directory = new();
        directory.WriteSources();
        string[] before = directory.Contents();
        using SideEffectRefusalScope refusal = SideEffectGate.StartRefusing();

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), directory.System.Run("a.txt"));

        CollectionAssert.AreEqual(before, directory.Contents());
        Assert.IsNull(refusal.FirstRefusal);
    }

    [TestMethod]
    public void Run_BuildByItselfThatFails_SaysSoAndUsesTheBuiltInOnes()
    {
        using AssetsDirectory directory = new();
        string bad = directory.Write("config/syntaxes/x.sublime-syntax", "x");

        BatRunResult result = directory.System.Run("a.txt");

        Assert.AreEqual(
            new BatRunResult(
                0,
                "a\nb\n",
                "bat: custom themes or syntaxes found, building cache ...\n"
                + $"No themes were found in '{Path.Combine(directory.Config, "themes")}', using the default set\n"
                + $"bat: automatic cache build failed ({bad}: line 1: a syntax definition must be a mapping), falling back to integrated assets.\n"),
            result);
    }

    [TestMethod]
    public void Run_EmptySourceDirectories_BuildsNothing()
    {
        using AssetsDirectory directory = new();
        _ = Directory.CreateDirectory(Path.Combine(directory.Config, "syntaxes", "empty"));

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), directory.System.Run("a.txt"));
        Assert.IsFalse(Directory.Exists(directory.Cache));
    }

    [TestMethod]
    [DataRow("a.txt")]
    [DataRow("--list-languages")]
    [DataRow("--help")]
    public void Run_CacheOfAnotherFormat_IsAnError(string argument)
    {
        using AssetsDirectory directory = Built();
        byte[] file = File.ReadAllBytes(directory.CacheFile);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(16), 2);
        File.WriteAllBytes(directory.CacheFile, file);

        BatRunResult result = directory.System.Run(argument);

        Assert.AreEqual(
            new BatRunResult(
                1,
                string.Empty,
                $"{BatRunResult.ErrorPrefix}The binary caches for the user-customized syntaxes and themes in '{directory.Cache}' are not compatible with this version of snip view. "
                + "To solve this, either rebuild the cache (snip view cache --build) or remove the custom syntaxes/themes (snip view cache --clear).\n"
                + "For more information, see:\n\n  https://github.com/sharkdp/bat#adding-new-syntaxes--language-definitions\n"),
            result);
        Assert.AreEqual(0, directory.System.Run("cache", "--build").ExitCode);
        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), directory.System.Run("a.txt"));
    }

    [TestMethod]
    [DataRow("", "it is damaged")]
    [DataRow("another program's", "it is damaged")]
    [DataRow("snip view cache\n", "it is damaged")]
    [DataRow(null, null)]
    public void Run_CacheThatIsDamagedOrADirectory_WarnsAndUsesTheBuiltInOnes(string? text, string? reason)
    {
        using AssetsDirectory directory = new();
        if (text is null)
        {
            _ = Directory.CreateDirectory(directory.CacheFile);
            reason = directory.System.UserFilesOnDisk!.ReadStart(directory.CacheFile, 1).Error;
        }
        else
        {
            directory.Write("cache/snip-assets.bin", text);
        }

        string warning = $"{BatRunResult.WarningPrefix}The cache of custom syntaxes and themes '{directory.CacheFile}' cannot be read ({reason}), so only the built-in ones are used. Rebuild it with 'snip view cache --build'.\n";
        Assert.AreEqual(new BatRunResult(0, "a\nb\n", warning), directory.System.Run("a.txt"));
    }

    [TestMethod]
    public void Run_CacheLargerThanItMayBe_IsRefusedUnread()
    {
        BatTestSystem system = new();
        byte[] file = new byte[CustomAssetsFormat.LargestFile + 1];
        CustomAssetsFormat.Write(new CustomAssets(false, [], [])).CopyTo(file, 0);
        system.UserFiles.Files[Path.Combine("/cache/bat", "snip-assets.bin")] = file;

        StringAssert.Contains(system.Run("a.txt").Error, "it is damaged");
    }

    // Somebody else can write a cache in a shared directory, with a right hash and texts no build would let through.
    [TestMethod]
    public void Run_CacheWithTextsNoBuildAccepts_IsAnErrorWhenTheyAreNeeded()
    {
        using AssetsDirectory directory = new();
        _ = Directory.CreateDirectory(directory.Cache);
        File.WriteAllBytes(directory.CacheFile, CustomAssetsFormat.Write(new CustomAssets(false, [new("T", new string('<', 100))], [new("S", new string('[', 100_000))])));

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), directory.System.Run("a.txt"));
        Assert.AreEqual(new BatRunResult(1, string.Empty, BatRunResult.ErrorPrefix + "Could not parse cached syntax set\n"), directory.System.Run("--list-languages"));
        BatRunResult themed = directory.System.Run([.. Coloured, "--theme=T", "a.txt"]);
        Assert.AreEqual(1, themed.ExitCode);
        StringAssert.StartsWith(themed.Error, BatRunResult.ErrorPrefix);
    }

    [TestMethod]
    public void Run_TwoThemesOfOneNameInACache_UsesTheLast()
    {
        using AssetsDirectory directory = new();
        _ = Directory.CreateDirectory(directory.Cache);
        File.WriteAllBytes(directory.CacheFile, CustomAssetsFormat.Write(new CustomAssets(false, [new("Mine", "x"), new("Mine", AssetsDirectory.Theme("#010203"))], [new("Foo", AssetsDirectory.FooSyntax)])));

        StringAssert.StartsWith(directory.System.Run(Mine).Output, Highlighted);
    }

    // bat builds this one and then never ends.
    [TestMethod]
    public void Run_SyntaxThatIncludesItself_EndsAndHighlights()
    {
        using AssetsDirectory directory = new();
        directory.Write("config/syntaxes/Foo.sublime-syntax", AssetsDirectory.FooSyntax + "\n    - include: main\n    - include: scope:source.foo\n");
        directory.Write("config/themes/Mine.tmTheme", AssetsDirectory.Theme("#010203"));
        Assert.AreEqual(0, directory.System.Run("cache", "--build").ExitCode);

        StringAssert.StartsWith(directory.System.Run(Mine).Output, Highlighted);
    }

    private static AssetsDirectory Built(params string[] options)
    {
        AssetsDirectory directory = new();
        directory.WriteSources();
        BatRunResult result = directory.System.Run(["cache", "--build", .. options]);
        Assert.AreEqual(new BatRunResult(0, directory.Written, string.Empty), result);
        return directory;
    }

    // Each language with its first extension: bat's mapping rules add globs to Plain Text.
    private static string FirstPatterns(string list) => string.Concat(list.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.Split(',')[0] + "\n"));

    [TestMethod]
    public void Run_CacheWhileUserSettingsAreIgnored_IsNotRead()
    {
        using AssetsDirectory directory = Built();
        BatRunResult withoutCache = new BatTestSystem().Run("--list-themes");

        using IDisposable ignoring = UserSettingsGate.StartIgnoring();

        Assert.AreEqual(withoutCache, directory.System.Run("--list-themes"));
    }
}
