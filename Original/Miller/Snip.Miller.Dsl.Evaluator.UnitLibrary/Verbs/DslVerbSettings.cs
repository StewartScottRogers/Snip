namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>What <c>put</c>'s or <c>filter</c>'s flags asked for (Go's locals in <c>transformerPutOrFilterParseCLI</c>).</summary>
internal sealed class DslVerbSettings
{
    /// <summary>Gets the DSL strings, from <c>-f</c>, <c>-e</c> or the positional expression, in order.</summary>
    public List<string> DslStrings { get; } = [];

    /// <summary>Gets or sets a value indicating whether <c>-f</c> or <c>-e</c> gave the DSL strings.</summary>
    public bool HaveDslStrings { get; set; }

    /// <summary>Gets the <c>-s name=value</c> presets, in order.</summary>
    public List<string> Presets { get; } = [];

    /// <summary>Gets the main flags taken for redirected output (<c>--ojson</c>, <c>-o json</c>), each with its values, in order.</summary>
    public List<string> WriterFlags { get; } = [];

    /// <summary>Gets or sets a value indicating whether <c>-x</c> inverts the filter.</summary>
    public bool InvertFilter { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-q</c> keeps records out of the output.</summary>
    public bool SuppressRecords { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-E</c> or <c>-v</c> echoes each DSL string.</summary>
    public bool EchoDslString { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-p</c> or <c>-v</c> prints each syntax tree.</summary>
    public bool PrintTree { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-d</c> prints each tree parenthesized over several lines.</summary>
    public bool PrintParexMultiLine { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-D</c> prints each tree parenthesized on one line.</summary>
    public bool PrintParexOneLine { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-X</c> exits after parsing.</summary>
    public bool ExitAfterParse { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>--explain</c> reports whether the program is valid and exits.</summary>
    public bool Explain { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-w</c> or <c>-W</c> prints warnings about locals read before they are assigned.</summary>
    public bool DoWarnings { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-W</c> (when it comes after any <c>-w</c>) ends the run when there are warnings.</summary>
    public bool WarningsAreFatal { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-z</c> asks for strict mode: reading an absent value stops the program.</summary>
    public bool StrictMode { get; set; }
}
