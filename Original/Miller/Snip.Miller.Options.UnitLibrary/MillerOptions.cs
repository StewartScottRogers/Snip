namespace Snip.Miller.Options;

/// <summary>
/// Everything Miller's main flags and <c>.mlrrc</c> set (Go's <c>TOptions</c>, plus the
/// settings upstream keeps in process-wide state: colours, type inference, record hashing,
/// shell-out and time zone).
/// </summary>
public sealed class MillerOptions
{
    /// <summary>Gets the input options.</summary>
    public MillerReaderOptions Reader { get; } = new();

    /// <summary>Gets the output options.</summary>
    public MillerWriterOptions Writer { get; } = new();

    /// <summary>Gets the input file names, from <c>--from</c>, <c>--mfrom</c>, <c>--files</c> and the end of the command line.</summary>
    public List<string> FileNames { get; } = [];

    /// <summary>Gets the DSL files to load before the main program (<c>--load</c>, <c>--mload</c>).</summary>
    public List<string> DslPreloadFileNames { get; } = [];

    /// <summary>Gets or sets how often to print a record-count progress line, or zero for never.</summary>
    public long NrProgressMod { get; set; }

    /// <summary>Gets or sets a value indicating whether each input file is rewritten in place (<c>-I</c>).</summary>
    public bool DoInPlace { get; set; }

    /// <summary>Gets or sets a value indicating whether no input is read (<c>-n</c>).</summary>
    public bool NoInput { get; set; }

    /// <summary>Gets or sets the random seed, or <see langword="null"/> when none was given.</summary>
    public long? RandomSeed { get; set; }

    /// <summary>Gets or sets a value indicating whether the elapsed time is printed (<c>--time</c>).</summary>
    public bool PrintElapsedTime { get; set; }

    /// <summary>Gets or sets when output is coloured.</summary>
    public MillerColorization Colorization { get; set; }

    /// <summary>Gets or sets a value indicating whether terminal escapes in data are passed through.</summary>
    public bool PassTerminalEscapes { get; set; }

    /// <summary>Gets or sets the key colour name, or <see langword="null"/> for the default.</summary>
    public string? KeyColor { get; set; }

    /// <summary>Gets or sets the value colour name, or <see langword="null"/> for the default.</summary>
    public string? ValueColor { get; set; }

    /// <summary>Gets or sets the filter-pass colour name, or <see langword="null"/> for the default.</summary>
    public string? PassColor { get; set; }

    /// <summary>Gets or sets the filter-fail colour name, or <see langword="null"/> for the default.</summary>
    public string? FailColor { get; set; }

    /// <summary>Gets or sets the help colour name, or <see langword="null"/> for the default.</summary>
    public string? HelpColor { get; set; }

    /// <summary>Gets or sets a value indicating whether the DSL may not run shell commands (<c>--no-shell</c>).</summary>
    public bool NoShell { get; set; }

    /// <summary>Gets or sets how field values are type-inferred.</summary>
    public MillerTypeInference TypeInference { get; set; }

    /// <summary>Gets or sets whether records are hashed, or <see langword="null"/> for the default.</summary>
    public bool? HashRecords { get; set; }

    /// <summary>Gets or sets the time zone for local-time functions (<c>--tz</c>), or <see langword="null"/>.</summary>
    public string? TimeZone { get; set; }

    /// <summary>Gets or sets a value indicating whether errors are written as JSON (<c>--errors-json</c>).</summary>
    public bool ErrorsJson { get; set; }
}
