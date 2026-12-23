namespace Snip.Miller.Verbs.Output;

/// <summary>Writes each record <c>split</c> is given to the file its mode decides on.</summary>
internal interface ISplitWriter
{
    /// <summary>Writes a record.</summary>
    /// <param name="record">The record.</param>
    /// <exception cref="IOException">A file cannot be opened, or one that is full did not take every record.</exception>
    /// <exception cref="FormatException">The output format does not exist.</exception>
    /// <exception cref="OutputVerbStoppedException">mlr panics (<c>-n 0</c>).</exception>
    void Write(MillerMap record);

    /// <summary>Closes the files.</summary>
    /// <exception cref="OutputVerbStoppedException">A file did not take every record.</exception>
    void Close();
}
