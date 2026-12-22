namespace Snip.Fzf.Terminal.Platform.Unix;

/// <summary>Runs <c>stty</c> with the controlling terminal as its standard input.</summary>
internal interface IStty
{
    /// <summary>Runs <c>stty</c> with these arguments and waits for it.</summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns>How it ended; a <c>stty</c> that could not be started is a result with a non-zero exit code.</returns>
    SttyResult Run(params IReadOnlyList<string> arguments);
}
