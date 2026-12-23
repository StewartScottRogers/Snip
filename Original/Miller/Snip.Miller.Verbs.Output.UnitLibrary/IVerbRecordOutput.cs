namespace Snip.Miller.Verbs.Output;

/// <summary>An open file, or the input of a running command, that records are written to.</summary>
public interface IVerbRecordOutput
{
    /// <summary>
    /// Writes a record. A record the format cannot take (CSV whose keys changed), or a failing disk, ends the writing:
    /// later records are dropped and <see cref="Close"/> reports it, as mlr 6.24.0 finds it out.
    /// </summary>
    /// <param name="record">The record, which the output may keep until it is closed.</param>
    /// <exception cref="FormatException">The output format does not exist; the message is mlr's without <c>mlr: </c>.</exception>
    void Write(MillerMap record);

    /// <summary>Writes what the format writes after the last record, and closes the file or the command's input.</summary>
    /// <exception cref="IOException">Not every record was written; the message says why, without <c>mlr: </c>.</exception>
    void Close();
}
