using System.Text;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Aggregates;

/// <summary>
/// <c>group_concat(X)</c>, <c>group_concat(X,Y)</c> and <c>string_agg(X,Y)</c> (<c>lang_aggfunc.html</c>): the TEXT
/// concatenation of every non-NULL X in the order the rows arrive, with Y (a comma when omitted) between them; NULL when
/// every X is NULL. Observed, sqlite3 3.50.4: the separator placed before a value is that value's own row's Y, and a
/// NULL Y is an empty separator (<c>a</c>, <c>b</c> with NULL and <c>c</c> with <c>'3'</c> give <c>ab3c</c>); numbers are
/// written as SQLite writes them as TEXT (<c>1.0e+20</c>) and a BLOB as its bytes read as UTF-8 text; empty strings
/// count, so two <c>''</c> give <c>','</c>.
/// </summary>
/// <param name="name">The function's name.</param>
/// <param name="argumentCount">1 or 2.</param>
internal sealed class SqlConcatenationFunction(string name, int argumentCount) : IAggregateFunction
{
    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int ArgumentCount => argumentCount;

    /// <inheritdoc/>
    public ISqlAggregateAccumulator Start() => new Concatenation();

    private static string TextOf(SqlValue value) => value.StorageClass switch
    {
        SqlStorageClass.Null => string.Empty,
        SqlStorageClass.Blob => Encoding.UTF8.GetString(value.Blob.Span),
        _ => SqlAffinityConversion.ToText(value).Text,
    };

    private sealed class Concatenation : ISqlAggregateAccumulator
    {
        private StringBuilder? text;

        public void Step(IReadOnlyList<SqlValue> arguments)
        {
            if (arguments[0].IsNull)
            {
                return;
            }

            if (text is null)
            {
                text = new StringBuilder();
            }
            else
            {
                text.Append(arguments.Count == 2 ? TextOf(arguments[1]) : ",");
            }

            text.Append(TextOf(arguments[0]));
        }

        public SqlValue Finish() => text is null ? SqlValue.Null : SqlValue.FromText(text.ToString());
    }
}
