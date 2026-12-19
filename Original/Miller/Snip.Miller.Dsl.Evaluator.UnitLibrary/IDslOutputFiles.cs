namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// Opens the files that <c>print</c>, <c>dump</c>, <c>tee</c> and <c>emit</c> redirect to with
/// <c>&gt;</c> and <c>&gt;&gt;</c> (mlr 6.24.0's <c>FileOutputHandler</c>, <c>pkg/output</c>).
/// </summary>
public interface IDslOutputFiles
{
    /// <summary>
    /// Opens a file for writing, creating it when it is missing. The writer may hold what is written
    /// until it is disposed, as mlr's buffered handlers do; the program disposes it at end of stream.
    /// </summary>
    /// <param name="path">The file, as the program named it.</param>
    /// <param name="append"><see langword="true"/> for <c>&gt;&gt;</c>, which appends; <see langword="false"/> for <c>&gt;</c>, which truncates.</param>
    /// <returns>The writer.</returns>
    /// <exception cref="IOException">The file cannot be opened; the message is the one Go's open error gives (<c>open x: ...</c>), which mlr prints after <c>mlr: </c>.</exception>
    TextWriter Open(string path, bool append);
}
