namespace Snip.Jq.Options;

/// <summary>
/// The texts jq-1.8.2 writes about itself, from <c>usage()</c>, <c>die()</c> and <c>main()</c> in <c>src/main.c</c>,
/// measured from the pinned binaries. Every line ends in LF; the Windows build's text mode turns that into CR LF
/// unless <c>-b</c> came first.
/// </summary>
public static class JqUsageText
{
    /// <summary>The two lines <c>die()</c> writes to standard error after a usage error's message.</summary>
    public const string UsageErrorFooter =
        "Use jq --help for help with command-line options,\n" +
        "or see the jq manpage, or online docs at https://jqlang.org\n";

    /// <summary><c>-V</c>, <c>--version</c>: <c>jq-1.8.2</c> and a line feed.</summary>
    public const string Version = "jq-1.8.2\n";

    /// <summary>
    /// What jq writes to standard error, with exit code 2, when no program is given and both standard input and
    /// standard output are terminals: <c>usage(2, 1)</c>.
    /// </summary>
    public const string ShortUsage = UsageHeader + "For listing the command options, use jq --help.\n";

    private const string UsageHeader =
        "jq - commandline JSON processor [version 1.8.2]\n" +
        "\nUsage:\tjq [options] <jq filter> [file...]\n" +
        "\tjq [options] --args <jq filter> [strings...]\n" +
        "\tjq [options] --jsonargs <jq filter> [JSON_TEXTS...]\n\n" +
        "jq is a tool for processing JSON inputs, applying the given filter to\n" +
        "its JSON text inputs and producing the filter's results as JSON on\n" +
        "standard output.\n\n" +
        "The simplest filter is ., which copies jq's input to its output\n" +
        "unmodified except for formatting. For more advanced filters see\n" +
        "the jq(1) manpage (\"man jq\") and/or https://jqlang.org/.\n\n" +
        "Example:\n\n\t$ echo '{\"foo\": 0}' | jq .\n" +
        "\t{\n\t  \"foo\": 0\n\t}\n\n";

    private const string OptionsBeforeBinary =
        "Command options:\n" +
        "  -n, --null-input          use `null` as the single input value;\n" +
        "  -R, --raw-input           read each line as string instead of JSON;\n" +
        "  -s, --slurp               read all inputs into an array and use it as\n" +
        "                            the single input value;\n" +
        "  -c, --compact-output      compact instead of pretty-printed output;\n" +
        "  -r, --raw-output          output strings without escapes and quotes;\n" +
        "      --raw-output0         implies -r and output NUL after each output;\n" +
        "  -j, --join-output         implies -r and output without newline after\n" +
        "                            each output;\n" +
        "  -a, --ascii-output        output strings by only ASCII characters\n" +
        "                            using escape sequences;\n" +
        "  -S, --sort-keys           sort keys of each object on output;\n" +
        "  -C, --color-output        colorize JSON output;\n" +
        "  -M, --monochrome-output   disable colored output;\n" +
        "      --tab                 use tabs for indentation;\n" +
        "      --indent n            use n spaces for indentation (max 7 spaces);\n" +
        "      --unbuffered          flush output stream after each output;\n" +
        "      --stream              parse the input value in streaming fashion;\n" +
        "      --stream-errors       implies --stream and report parse error as\n" +
        "                            an array;\n" +
        "      --seq                 parse input/output as application/json-seq;\n" +
        "  -f, --from-file           load the filter from a file;\n" +
        "  -L, --library-path dir    search modules from the directory;\n" +
        "      --arg name value      set $name to the string value;\n" +
        "      --argjson name value  set $name to the JSON value;\n" +
        "      --slurpfile name file set $name to an array of JSON values read\n" +
        "                            from the file;\n" +
        "      --rawfile name file   set $name to string contents of file;\n" +
        "      --args                consume remaining arguments as positional\n" +
        "                            string values;\n" +
        "      --jsonargs            consume remaining arguments as positional\n" +
        "                            JSON values;\n" +
        "  -e, --exit-status         set exit status code based on the output;\n";

    private const string BinaryOption =
        "  -b, --binary              open input/output streams in binary mode;\n";

    private const string OptionsAfterBinary =
        "  -V, --version             show the version;\n" +
        "  --build-configuration     show jq's build configuration;\n" +
        "  -h, --help                show the help;\n" +
        "  --                        terminates argument processing;\n\n" +
        "Named arguments are also available as $ARGS.named[], while\n" +
        "positional arguments are available as $ARGS.positional[].\n";

    private const string LinuxConfigurationTail =
        "--disable-docs --with-oniguruma=builtin --enable-static --enable-all-static 'CFLAGS=-O2 -pthread -fstack-protector-all' ";

    private const string MacConfigurationTail =
        "--disable-docs --with-oniguruma=builtin --disable-shared --enable-static --enable-all-static 'CFLAGS=-O2 -pthread -fstack-protector-all' ";

    private static readonly Dictionary<string, string> BuildConfigurations = new(StringComparer.Ordinal)
    {
        ["win-x64"] = "--disable-docs --with-oniguruma=builtin --disable-shared --enable-static --enable-all-static 'CFLAGS=-O2 -pthread -fstack-protector-all -Wl,--stack,8388608' LDFLAGS=-s",
        ["linux-x64"] = "--host=x86_64-linux-gnu " + LinuxConfigurationTail + "host_alias=x86_64-linux-gnu CC=x86_64-linux-gnu-gcc LDFLAGS=-s CPP=x86_64-linux-gnu-cpp",
        ["linux-arm64"] = "--host=aarch64-linux-gnu " + LinuxConfigurationTail + "host_alias=aarch64-linux-gnu CC=aarch64-linux-gnu-gcc LDFLAGS=-s CPP=aarch64-linux-gnu-cpp",
        ["osx-x64"] = "--host=x86_64-apple-darwin23.6.0 " + MacConfigurationTail + "host_alias=x86_64-apple-darwin23.6.0 'CC=clang -target x86_64-apple-darwin23.6.0' LDFLAGS=-dead_strip",
        ["osx-arm64"] = "--host=arm64-apple-darwin23.6.0 " + MacConfigurationTail + "host_alias=arm64-apple-darwin23.6.0 'CC=clang -target arm64-apple-darwin23.6.0' LDFLAGS=-dead_strip",
    };

    /// <summary>
    /// <c>-h</c>, <c>--help</c>: jq's help, written to standard output with exit code 0. The Windows build lists
    /// <c>-b, --binary</c>; the Linux and macOS builds do not (they still accept it).
    /// </summary>
    /// <param name="includeBinaryOption"><see langword="true"/> for the Windows build's text.</param>
    /// <returns>The help text.</returns>
    public static string Help(bool includeBinaryOption)
    {
        string binary = includeBinaryOption ? BinaryOption : string.Empty;
        return UsageHeader + OptionsBeforeBinary + binary + OptionsAfterBinary;
    }

    /// <summary>
    /// <c>--build-configuration</c>: the <c>configure</c> arguments of the release binary for a platform, and a
    /// line feed. Each jq-1.8.2 release binary carries its own; a runtime identifier with no release binary
    /// (<c>win-arm64</c>, <c>linux-musl-x64</c>) gets the x64 build's text for its operating system.
    /// </summary>
    /// <param name="runtimeIdentifier">The .NET runtime identifier, such as <c>win-x64</c> or <c>osx-arm64</c>.</param>
    /// <returns>The build configuration line.</returns>
    public static string BuildConfiguration(string runtimeIdentifier)
    {
        ArgumentNullException.ThrowIfNull(runtimeIdentifier);
        string[] parts = runtimeIdentifier.Split('-');
        string operatingSystem = parts[0];
        string exact = operatingSystem + "-" + parts[^1];
        string configuration = BuildConfigurations.GetValueOrDefault(exact)
            ?? BuildConfigurations.GetValueOrDefault(operatingSystem + "-x64")
            ?? BuildConfigurations["linux-x64"];
        return configuration + "\n";
    }
}
