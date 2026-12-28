using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Dialects.Oracle;

/// <summary>
/// SQLAlchemy 2.1.10's <c>OracleIdentifierPreparer</c> (<c>dialects/oracle/base.py</c> lines 2049-2062): Oracle's
/// reserved words, and a name starting with <c>_</c> quoted as one starting with a digit or <c>$</c> is.
/// </summary>
internal sealed class OracleIdentifierPreparer() : SqlIdentifierPreparer(OracleReservedWords.Words)
{
    /// <summary>Ports <c>_requires_quotes</c> with <c>illegal_initial_characters</c> (lines 2051-2053), which adds <c>_</c>.</summary>
    /// <param name="value">The name.</param>
    /// <returns><see langword="true"/> when the name must be quoted.</returns>
    public override bool RequiresQuotes(string value) => base.RequiresQuotes(value) || value.StartsWith('_');
}
