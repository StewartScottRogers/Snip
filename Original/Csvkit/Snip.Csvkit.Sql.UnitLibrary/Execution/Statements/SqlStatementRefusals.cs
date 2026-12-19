namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>Refuses a clause outside the subset this engine runs, with an error that says so (ADR-0153).</summary>
internal static class SqlStatementRefusals
{
    /// <summary>Throws <paramref name="message"/> when the clause is present.</summary>
    internal static void Refuse(bool isPresent, string message)
    {
        if (isPresent)
        {
            throw new SqlException(message);
        }
    }
}
