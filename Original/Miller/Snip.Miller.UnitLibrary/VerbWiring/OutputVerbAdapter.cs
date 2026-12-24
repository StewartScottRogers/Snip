using Snip.Miller.Options;
using Snip.Miller.Verbs.Output;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// <c>tee</c> or <c>split</c>, from <c>Snip.Miller.Verbs.Output</c>: the main flags among its own go through the main flag
/// table, and what it writes through <see cref="MillerVerbOutputs"/>.
/// </summary>
/// <param name="entry">The verb's entry in its library's catalogue.</param>
internal sealed class OutputVerbAdapter(OutputVerbEntry entry) : IMillerVerb
{
    /// <inheritdoc/>
    public string Name => entry.Name;

    /// <inheritdoc/>
    public string Usage => entry.Usage;

    /// <inheritdoc/>
    public MillerVerbAnswer Scan(IReadOnlyList<string> arguments, int verbIndex, Func<string, MillerFileRead> readFile)
    {
        MainFlags mainFlags = new(readFile);
        OutputVerbParse parse = entry.Parse(arguments, verbIndex, mainFlags);
        return parse.Stop is null
            ? MillerVerbAnswer.Ran(parse.NextArgumentIndex, null) with { DisablesCommands = mainFlags.DisablesCommands, TypeInference = mainFlags.TypeInference, Colours = mainFlags.Colours }
            : MillerVerbAnswer.Stopped(parse.Stop.StandardOutput, parse.Stop.StandardError, parse.Stop.ExitCode);
    }

    /// <inheritdoc/>
    public MillerVerbAnswer Build(IReadOnlyList<string> arguments, MillerVerbSeams seams)
    {
        OutputVerbParse parse = entry.Parse(arguments, 0, new MainFlags(seams.ReadFile));
        try
        {
            MillerVerbOutputs outputs = new(seams, parse.WriterFlags);
            return MillerVerbAnswer.Ran(parse.NextArgumentIndex, new OutputVerbTransformer(parse.Construct!(outputs, FamilyVerbSurroundings.Of(seams))));
        }
        catch (OutputVerbStoppedException exception)
        {
            return MillerVerbAnswer.Failed(exception.StandardErrorText, exception.ExitCode);
        }
    }

    /// <summary>Miller's main flag table over scratch options: the flags are applied for real when the verb is built.</summary>
    private sealed class MainFlags(Func<string, MillerFileRead> readFile) : IVerbMainFlags
    {
        private readonly MillerOptions scratch = new();

        public bool DisablesCommands => this.scratch.NoShell;

        public MillerTypeInference TypeInference => this.scratch.TypeInference;

        public MillerVerbColours Colours => MillerVerbColours.Of(this.scratch);

        public VerbMainFlag Read(IReadOnlyList<string> arguments, int index)
        {
            MillerMainFlagParse parse = MillerMainFlags.Parse(arguments, index, this.scratch, readFile);
            return new VerbMainFlag(parse.IsMainFlag && parse.ErrorMessage is null ? parse.End : null, parse.ErrorMessage);
        }
    }
}
