using Snip.Miller.Options;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// One ported verb as the command drives it, in Miller's two passes: <see cref="Scan"/> measures its arguments while
/// the command line is split (help and flag errors stop the run there), and <see cref="Build"/> makes its transformer
/// once the main options are known (a DSL program is parsed only then).
/// </summary>
internal interface IMillerVerb
{
    /// <summary>Gets the verb's name.</summary>
    string Name { get; }

    /// <summary>Gets what <c>mlr {verb} --help</c> and <c>mlr help verb {verb}</c> print, final newline included.</summary>
    string Usage { get; }

    /// <summary>Gets a value indicating whether, as the first verb of the chain, this one makes mlr read no input (<c>seqgen</c>).</summary>
    bool IgnoresInput => false;

    /// <summary>Gets a value indicating whether this verb makes the CSV and TSV readers pass over a line of another length than the header whose fields are all empty (<c>skip-trivial-records</c>).</summary>
    bool SkipsTrivialInputLines => false;

    /// <summary>Measures the verb's arguments, as Go's parser does with <c>doConstruct</c> false.</summary>
    /// <param name="arguments">The whole command line, bundled short flags split.</param>
    /// <param name="verbIndex">The index of the verb's name.</param>
    /// <param name="files">Reads a file a flag names: a verb's own file is read in both passes, as in mlr.</param>
    /// <returns>Where the arguments end, or the help or error that stops the run.</returns>
    MillerVerbAnswer Scan(IReadOnlyList<string> arguments, int verbIndex, IMillerFiles files);

    /// <summary>Makes the verb's transformer, as Go's parser does with <c>doConstruct</c> true.</summary>
    /// <param name="arguments">The verb's name followed by its arguments.</param>
    /// <param name="seams">The main options and what the verbs read and write.</param>
    /// <remarks>Only a verb whose <see cref="Scan"/> succeeded is built, so its arguments parse again, unless a file they name changed meanwhile or was a pipe.</remarks>
    /// <returns>The transformer, or what stops the run.</returns>
    MillerVerbAnswer Build(IReadOnlyList<string> arguments, MillerVerbSeams seams);
}
