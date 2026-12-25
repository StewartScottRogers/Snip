using System.Diagnostics.CodeAnalysis;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>A <c>RAISE</c> that was reached, on its way to the trigger it ends, which makes of it what the statement does next.</summary>
/// <param name="action">What it does to the statement.</param>
/// <param name="message">The error's message; empty for IGNORE.</param>
[SuppressMessage("Design", "CA1032:Implement standard exception constructors", Justification = "Only a RAISE makes one, and only the trigger that holds it catches it.")]
[SuppressMessage("Design", "CA1064:Exceptions should be public", Justification = "It never leaves the library.")]
internal sealed class SqlRaisedException(SqlConflictResolution action, string message) : Exception(message)
{
    /// <summary>What it does to the statement.</summary>
    internal SqlConflictResolution Action { get; } = action;
}
