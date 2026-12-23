namespace Snip.Miller.Verbs.Output;

/// <summary>
/// The files, folders and commands <c>tee</c> and <c>split</c> write to, in the output format the main flags and the
/// verb's own writer flags give. Everything the two verbs change outside the process goes through here.
/// </summary>
public interface IVerbOutputs
{
    /// <summary>Gets the output format's name, such as <c>csv</c>, which <c>split</c> ends its file names with.</summary>
    string FormatName { get; }

    /// <summary>Opens a file for records, creating it when it is missing.</summary>
    /// <param name="path">The file.</param>
    /// <param name="append">Whether to write after what the file holds rather than over it.</param>
    /// <returns>The open file.</returns>
    /// <exception cref="IOException">The file cannot be opened; the message is Go's (<c>open x: ...</c>).</exception>
    IVerbRecordOutput OpenFile(string path, bool append);

    /// <summary>Starts a shell command that reads the records from its standard input.</summary>
    /// <param name="command">The command line, exactly as the user gave it: never made from record data.</param>
    /// <returns>The command's input.</returns>
    /// <exception cref="IOException">The command cannot be started; the message is mlr's (<c>could not launch command "..."</c>).</exception>
    IVerbRecordOutput StartCommand(string command);

    /// <summary>Makes a folder and the missing folders above it. A folder that exists is left as it is.</summary>
    /// <param name="path">The folder.</param>
    /// <exception cref="IOException">It cannot be made; the message is Go's (<c>mkdir x: ...</c>).</exception>
    void CreateFolder(string path);
}
