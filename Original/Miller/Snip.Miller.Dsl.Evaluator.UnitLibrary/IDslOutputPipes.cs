namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// Starts the commands that <c>print</c>, <c>dump</c>, <c>tee</c> and <c>emit</c> redirect to with
/// <c>|</c> (mlr 6.24.0's <c>NewPipeWriteOutputHandler</c>, <c>pkg/output</c>).
/// </summary>
public interface IDslOutputPipes
{
    /// <summary>
    /// Starts a shell command whose standard input is the returned writer. The program disposes it
    /// at end of stream, which closes the command's input.
    /// </summary>
    /// <param name="command">The command line, as the program named it.</param>
    /// <returns>The writer to the command's standard input.</returns>
    /// <exception cref="IOException">The command cannot be started; mlr prints the message after <c>could not launch command "..." for pipe-to: </c>.</exception>
    TextWriter Start(string command);
}
