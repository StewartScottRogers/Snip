namespace Snip.Miller.Dsl.Evaluator.Compilation;

/// <summary>
/// Where mlr 6.24.0 meets a tree its own code does not expect and stops through Go's
/// <c>lib.InternalCodingErrorIf</c>: it writes <see cref="StandardErrorText"/> and exits 1 at once,
/// whatever <c>-X</c> asked.
/// </summary>
internal sealed class DslInternalCodingErrorException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="DslInternalCodingErrorException"/> class.</summary>
    /// <param name="goFile">The Go file mlr names.</param>
    /// <param name="goLine">The line mlr names.</param>
    public DslInternalCodingErrorException(string goFile, int goLine)
        : base($"Internal coding error detected at file {goFile} line {goLine}\n")
    {
    }

    /// <summary>Gets what mlr writes on standard error, final newline included.</summary>
    public string StandardErrorText => this.Message;
}
