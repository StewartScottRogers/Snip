namespace Snip.Miller.Dsl.Evaluator;

/// <summary>Reads the DSL program files <c>put -f</c> and <c>filter -f</c> name.</summary>
public interface IDslProgramFileReader
{
    /// <summary>
    /// Reads a program file, or every <c>*.mlr</c> file in a directory in name order, as mlr 6.24.0's
    /// <c>LoadStringsFromFileOrDir</c> does.
    /// </summary>
    /// <param name="path">The file or directory.</param>
    /// <returns>Each file's text.</returns>
    /// <exception cref="IOException">The path cannot be read; the message is the one Go's file error gives, which mlr quotes.</exception>
    IReadOnlyList<string> ReadPrograms(string path);
}
