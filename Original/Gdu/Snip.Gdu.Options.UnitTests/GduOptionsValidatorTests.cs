namespace Snip.Gdu.Options;

[TestClass]
public sealed class GduOptionsValidatorTests
{
    private static readonly GduOptions None = new();

    [TestMethod]
    public void Validate_ConsistentOptions_IsNull()
    {
        Assert.IsNull(GduOptionsValidator.Validate(None, 2));
        Assert.IsNull(GduOptionsValidator.Validate(None with { ReadFromStorage = true, Db = "d" }, 1));
    }

    [TestMethod]
    public void Validate_EachBrokenRule_GivesGdusMessage()
    {
        (GduOptions Options, int Paths, string Message)[] cases =
        [
            (None with { MinSize = -1 }, 1, "--min-size must be non-negative"),
            (None with { NoPrefix = true, Si = true }, 1, "--no-prefix and --si cannot be used at once"),
            (None with { Interactive = true, NonInteractive = true }, 1, "--interactive and --non-interactive cannot be used at once"),
            (None with { Sequential = true, Db = "d" }, 1, "--sequential and --db cannot be used at once"),
            (None with { Web = true, OutputFile = "o" }, 1, "--web and --output-file cannot be used at once"),
            (None with { Web = true, ShowDisks = true }, 1, "--web and --show-disks cannot be used at once"),
            (None with { InputFile = "f", ReadFromStorage = true }, 1, "--input-file and --read-from-storage cannot be used at once"),
            (None with { ShowDisks = true, InputFile = "f" }, 1, "--show-disks and --input-file cannot be used at once"),
            (None with { ShowDisks = true, ReadFromStorage = true }, 1, "--show-disks and --read-from-storage cannot be used at once"),
            (None with { OutputFile = "o", ShowDisks = true }, 1, "--output-file and --show-disks cannot be used at once"),
            (None with { OutputFile = "o", InputFile = "f" }, 1, "--output-file and --input-file cannot be used at once"),
            (None with { OutputAttrs = "name" }, 1, "--output-attrs requires --output-file"),
            (None with { ReadFromStorage = true }, 1, "--read-from-storage requires --db"),
            (None with { OutputFile = "o" }, 2, "--output-file accepts only one directory to scan"),
            (None with { Db = "d" }, 2, "--db accepts only one directory to scan"),
        ];

        foreach ((GduOptions options, int paths, string message) in cases)
        {
            Assert.AreEqual(message, GduOptionsValidator.Validate(options, paths));
        }
    }

    [TestMethod]
    public void Validate_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => GduOptionsValidator.Validate(null!, 1));
    }
}
