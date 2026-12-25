using Snip.Ripgrep.Options.Flags;

namespace Snip.Ripgrep.Options.UnitTests.Flags;

[TestClass]
public sealed class RipgrepParseErrorTests
{
    [TestMethod]
    // No pattern
    [DataRow("", "rg: ripgrep requires at least one pattern to execute a search")]
    [DataRow("-i --in list", "rg: ripgrep requires at least one pattern to execute a search")]
    // Unknown flag
    [DataRow("--nope x", "rg: unrecognized flag --nope")]
    [DataRow("--nope=3 x", "rg: unrecognized flag --nope")]
    [DataRow("--xy x", "rg: unrecognized flag --xy")]
    [DataRow("-y x", "rg: unrecognized flag -y")]
    [DataRow("-iy x", "rg: unrecognized flag -y")]
    [DataRow("-i- x", "rg: unrecognized flag --")]
    [DataRow("--no-config --nope", "rg: unrecognized flag --nope")]
    // Missing value
    [DataRow("-e", "rg: missing value for flag -e: missing argument for option '-e'")]
    [DataRow("--regexp", "rg: missing value for flag --regexp: missing argument for option '--regexp'")]
    [DataRow("x --context-separator", "rg: missing value for flag --context-separator: missing argument for option '--context-separator'")]
    // A value given to a switch
    [DataRow("--hidden=yes x", "rg: invalid CLI arguments: unexpected argument for option '--hidden': \"yes\"")]
    [DataRow("--hidden= x", "rg: invalid CLI arguments: unexpected argument for option '--hidden': \"\"")]
    [DataRow("--hidden=a\"b\\ x", "rg: invalid CLI arguments: unexpected argument for option '--hidden': \"a\\\"b\\\\\"")]
    [DataRow("-x=3 x", "rg: invalid CLI arguments: unexpected argument for option '-x': \"3\"")]
    // Invalid number
    [DataRow("x -m x", "rg: error parsing flag -m: value is not a valid number: invalid digit found in string")]
    [DataRow("x -mx", "rg: error parsing flag -m: value is not a valid number: invalid digit found in string")]
    [DataRow("x --m x", "rg: error parsing flag -m: value is not a valid number: invalid digit found in string")]
    [DataRow("x --max-count=x", "rg: error parsing flag --max-count: value is not a valid number: invalid digit found in string")]
    [DataRow("x -m -1", "rg: error parsing flag -m: value is not a valid number: invalid digit found in string")]
    [DataRow("x -m +", "rg: error parsing flag -m: value is not a valid number: invalid digit found in string")]
    [DataRow("x -m=", "rg: error parsing flag -m: value is not a valid number: cannot parse integer from empty string")]
    [DataRow("x -m 99999999999999999999999", "rg: error parsing flag -m: value is not a valid number: number too large to fit in target type")]
    [DataRow("x -A x", "rg: error parsing flag -A: value is not a valid number: invalid digit found in string")]
    [DataRow("x -B x", "rg: error parsing flag -B: value is not a valid number: invalid digit found in string")]
    [DataRow("x -C x", "rg: error parsing flag -C: value is not a valid number: invalid digit found in string")]
    [DataRow("x -j x", "rg: error parsing flag -j: value is not a valid number: invalid digit found in string")]
    [DataRow("x --threads -1", "rg: error parsing flag --threads: value is not a valid number: invalid digit found in string")]
    [DataRow("x -d x", "rg: error parsing flag -d: value is not a valid number: invalid digit found in string")]
    [DataRow("x -M x", "rg: error parsing flag -M: value is not a valid number: invalid digit found in string")]
    [DataRow("x --max-bytes x", "rg: error parsing flag --max-bytes: value is not a valid number: invalid digit found in string")]
    // Invalid size
    [DataRow("x --max-filesize x", "rg: error parsing flag --max-filesize: invalid size: invalid format for size 'x', which should be a non-empty sequence of digits followed by an optional 'K', 'M' or 'G' suffix")]
    [DataRow("x --max-filesize=", "rg: error parsing flag --max-filesize: invalid size: invalid format for size '', which should be a non-empty sequence of digits followed by an optional 'K', 'M' or 'G' suffix")]
    [DataRow("x --max-filesize 1k", "rg: error parsing flag --max-filesize: invalid size: invalid format for size '1k', which should be a non-empty sequence of digits followed by an optional 'K', 'M' or 'G' suffix")]
    [DataRow("x --max-filesize +1", "rg: error parsing flag --max-filesize: invalid size: invalid format for size '+1', which should be a non-empty sequence of digits followed by an optional 'K', 'M' or 'G' suffix")]
    [DataRow("x --max-filesize G", "rg: error parsing flag --max-filesize: invalid size: invalid format for size 'G', which should be a non-empty sequence of digits followed by an optional 'K', 'M' or 'G' suffix")]
    [DataRow("x --dfa-size-limit x", "rg: error parsing flag --dfa-size-limit: invalid size: invalid format for size 'x', which should be a non-empty sequence of digits followed by an optional 'K', 'M' or 'G' suffix")]
    [DataRow("x --regex-size-limit 5X", "rg: error parsing flag --regex-size-limit: invalid size: invalid format for size '5X', which should be a non-empty sequence of digits followed by an optional 'K', 'M' or 'G' suffix")]
    [DataRow("x --max-filesize 99999999999999999999G", "rg: error parsing flag --max-filesize: invalid size: invalid integer found in size '99999999999999999999G': number too large to fit in target type")]
    [DataRow("x --max-filesize 99999999999G", "rg: error parsing flag --max-filesize: invalid size: size too big in '99999999999G'")]
    // Unrecognized choice
    [DataRow("x --sort=nope", "rg: error parsing flag --sort: choice 'nope' is unrecognized")]
    [DataRow("x --sortr nope", "rg: error parsing flag --sortr: choice 'nope' is unrecognized")]
    [DataRow("x --color=nope", "rg: error parsing flag --color: choice 'nope' is unrecognized")]
    [DataRow("--generate=nope", "rg: error parsing flag --generate: choice 'nope' is unrecognized")]
    [DataRow("x --engine=nope", "rg: error parsing flag --engine: unrecognized regex engine 'nope'")]
    // Other validation
    [DataRow("x --path-separator ab", "rg: error parsing flag --path-separator: A path separator must be exactly one byte, but the given separator is 2 bytes: ab\nIn some shells on Windows '/' is automatically expanded. Use '//' instead.")]
    [DataRow("x --colors bad", "rg: error parsing flag --colors: invalid color spec format: 'bad'. Valid format is '(path|line|column|match|highlight):(fg|bg|style):(value)'.")]
    [DataRow("x --colors match:fg:nope", "rg: error parsing flag --colors: unrecognized color name 'nope'. Choose from: black, blue, green, red, cyan, magenta, yellow, white")]
    [DataRow("x -E bad --nosuch", "rg: error parsing flag -E: grep config error: unknown encoding: bad")]
    [DataRow("x --colors bad --nosuch", "rg: error parsing flag --colors: invalid color spec format: 'bad'. Valid format is '(path|line|column|match|highlight):(fg|bg|style):(value)'.")]
    [DataRow("x --nosuch --colors bad", "rg: unrecognized flag --nosuch")]
    [DataRow("x --hyperlink-format nope", "rg: error parsing flag --hyperlink-format: invalid hyperlink format: at least a {path} variable is required in a hyperlink format, or otherwise use a valid alias: default, none, cursor, file, grep+, kitty, macvim, textmate, vscode, vscode-insiders, vscodium, zed")]
    [DataRow("x --hyperlink-format x://{path}:{column}", "rg: error parsing flag --hyperlink-format: invalid hyperlink format: the hyperlink format contains a {column} variable, but no {line} variable is present")]
    [DataRow("x -uuuu", "rg: error parsing flag -u: flag can only be repeated up to 3 times")]
    [DataRow("x --unrestricted -uuu", "rg: error parsing flag -u: flag can only be repeated up to 3 times")]
    public void Parse_InvalidCommandLine_ReportsRipgrepsTextAndExitCode2(string line, string expected)
    {
        RipgrepParseResult result = RipgrepCommandLineParser.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries), null, FakeRipgrepConfigFileReader.Empty);

        Assert.AreEqual(expected, result.Advice is null ? result.Error : result.Error + "\n" + result.Advice);
        Assert.AreEqual(2, result.ExitCode);
        Assert.IsNull(result.Settings);
    }

    [TestMethod]
    public void Parse_NullArguments_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => RipgrepCommandLineParser.Parse(null!, null, FakeRipgrepConfigFileReader.Empty));
        Assert.ThrowsExactly<ArgumentNullException>(() => RipgrepCommandLineParser.Parse([], null, null!));
    }
}
