using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Formats.Json;
using Snip.Miller.Options;
using Snip.Miller.Verbs.Join;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// <c>join</c>'s left-file input flags (<c>-i csv</c>, <c>--ifs ;</c>, <c>--implicit-csv-header</c>) through Miller's
/// main flag table, over scratch options: they are applied for real when the left file is read.
/// </summary>
/// <param name="readFile">Reads a file a main flag names.</param>
internal sealed class MillerJoinLeftFileFormat(Func<string, MillerFileRead> readFile) : IJoinLeftFileFormat
{
    private const string UnknownFormat = "mlr: unrecognized input format";

    private readonly MillerOptions scratch = new();

    /// <summary>Gets a value indicating whether <c>--no-shell</c> was among the flags taken.</summary>
    public bool DisablesCommands => this.scratch.NoShell;

    /// <summary>Gets the type inference the last such flag among those taken asks for, or the default when there was none.</summary>
    public MillerTypeInference TypeInference => this.scratch.TypeInference;

    /// <summary>Gets what the colour flags among those taken ask for.</summary>
    public MillerVerbColours Colours => MillerVerbColours.Of(this.scratch);

    /// <inheritdoc/>
    public JoinLeftFileFlag TakeFlag(IReadOnlyList<string> arguments, int index)
    {
        MillerMainFlagParse parse = MillerMainFlags.Parse(arguments, index, this.scratch, readFile);
        if (!parse.IsMainFlag)
        {
            return JoinLeftFileFlag.NotAMainFlag(index);
        }

        return parse.ErrorMessage is null ? JoinLeftFileFlag.Taken(parse.End) : JoinLeftFileFlag.Failed(parse.ErrorMessage);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The flags are applied to default options and a reader made from them, as mlr's <c>FinalizeReaderOptions</c>
    /// checks them: an unknown format is reported here, with join's prefix; a bad separator regex or a format not
    /// yet ported when the left file is read, as mlr reports them.
    /// </remarks>
    public string? CheckFlags(IReadOnlyList<string> leftFileFormatFlags)
    {
        ArgumentNullException.ThrowIfNull(leftFileFormatFlags);
        MillerOptions options = new();
        for (int index = 0; index < leftFileFormatFlags.Count;)
        {
            index = MillerMainFlags.Parse(leftFileFormatFlags, index, options, readFile).End;
        }

        try
        {
            MillerRecordReaders.Create(options, new JsonListInput(), MillerFormatSettings.Columns(options.Reader), string.Empty);
            return null;
        }
        catch (MillerFormatException exception) when (exception.Message.StartsWith(UnknownFormat, StringComparison.Ordinal))
        {
            return exception.Message["mlr: ".Length..];
        }
        catch (MillerFormatException)
        {
            return null;
        }
        catch (FormatNotYetPortedException)
        {
            return null;
        }
    }
}
