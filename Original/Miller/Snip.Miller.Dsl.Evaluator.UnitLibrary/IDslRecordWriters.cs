namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// The main flags <c>put</c> and <c>filter</c> take for their redirected output (<c>put --ojson</c>), and
/// the record writers they make (mlr 6.24.0's <c>cli.FLAG_TABLE</c> over a copy of the main options).
/// </summary>
public interface IDslRecordWriters
{
    /// <summary>Parses the main flag at <paramref name="index"/>, as Go's <c>FLAG_TABLE.Parse</c> does.</summary>
    /// <param name="arguments">The command line.</param>
    /// <param name="index">The index of the flag.</param>
    /// <returns>The index after the flag and its values, or <c>-1</c> when it is not a main flag.</returns>
    /// <exception cref="MillerDslException">The flag is a main flag used wrongly (a value missing); the text is mlr's.</exception>
    int ParseWriterFlag(IReadOnlyList<string> arguments, int index);

    /// <summary>Makes a record writer for the main options with the verb's own writer flags applied over them.</summary>
    /// <param name="writerFlags">The main flags the verb took, each with its values, in order.</param>
    /// <returns>The writer.</returns>
    /// <exception cref="FormatException">The options name a format that cannot be written; the message is mlr's (<c>mlr: output file format "x" not found</c>).</exception>
    /// <exception cref="MillerDslException">The options name a format snip has not ported yet; its text and exit code reach the user unchanged.</exception>
    IDslRecordWriter Create(IReadOnlyList<string> writerFlags);
}
