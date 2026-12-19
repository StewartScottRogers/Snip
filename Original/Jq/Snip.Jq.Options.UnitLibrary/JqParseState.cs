using Snip.Jq.Json.Values;

namespace Snip.Jq.Options;

/// <summary>The variables of <c>main</c>'s option loop in jq-1.8.2's <c>src/main.c</c>, as the loop reads the arguments.</summary>
internal sealed class JqParseState(IReadOnlyList<string> arguments, IJqArgumentFileReader files)
{
    private readonly List<string> inputFiles = [];
    private readonly List<KeyValuePair<string, JqValue>> named = [];
    private readonly List<JqValue> positional = [];
    private List<string>? libraryPaths;

    /// <summary>Gets every argument after the program name.</summary>
    public IReadOnlyList<string> Arguments { get; } = arguments;

    /// <summary>Gets the reader of <c>--slurpfile</c> and <c>--rawfile</c> files.</summary>
    public IJqArgumentFileReader Files { get; } = files;

    /// <summary>Gets or sets the index of the argument being read (<c>i</c>).</summary>
    public int Index { get; set; }

    /// <summary>Gets or sets the rest of a bundle of short options after the one being read, or <see langword="null"/> (<c>text</c>).</summary>
    public string? ShortRemainder { get; set; }

    /// <summary>Gets or sets the flags read so far; the lists are filled in by <see cref="Build"/>.</summary>
    public JqCommandLine Flags { get; set; } = new();

    /// <summary>Gets or sets a value indicating whether the operands after the program are positional strings (<c>--args</c>).</summary>
    public bool FurtherArgumentsAreStrings { get; set; }

    /// <summary>Gets or sets a value indicating whether the operands after the program are positional JSON texts (<c>--jsonargs</c>).</summary>
    public bool FurtherArgumentsAreJson { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>--</c> ended option processing.</summary>
    public bool ArgumentsDone { get; set; }

    /// <summary>Gets the number of arguments after the one being read.</summary>
    public int ArgumentsAfterCurrent => Arguments.Count - Index - 1;

    /// <summary>Takes the argument after the one being read and moves past it.</summary>
    public string TakeNext()
    {
        Index++;
        return Arguments[Index];
    }

    public void AddInputFile(string path) => inputFiles.Add(path);

    public void AddPositional(JqValue value) => positional.Add(value);

    /// <summary>Starts the library path list if this is the first <c>-L</c>, and adds to it.</summary>
    public void AddLibraryPath(string path)
    {
        libraryPaths ??= [];
        libraryPaths.Add(path);
    }

    public bool HasNamed(string name) => named.Exists(member => member.Key == name);

    public void AddNamed(string name, JqValue value) => named.Add(new KeyValuePair<string, JqValue>(name, value));

    /// <summary>The command line read so far.</summary>
    public JqCommandLine Build()
    {
        return Flags with
        {
            InputFiles = [.. inputFiles],
            LibraryPaths = libraryPaths is null ? null : [.. libraryPaths],
            NamedArguments = new JqObject(named),
            PositionalArguments = new JqArray(positional),
        };
    }
}
