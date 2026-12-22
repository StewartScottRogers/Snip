using System.Globalization;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Session;

/// <summary>Builds sessions on a fake clock and writes a result's rows as text, values by commas and rows by semicolons.</summary>
internal static class SessionQueries
{
    internal static SqlSession NewSession(params string[] statements)
    {
        SqlSession session = new(new SteppingClock());
        foreach (string statement in statements)
        {
            session.Execute(statement);
        }

        return session;
    }

    internal static string RowsOf(SqlSession session, string sql) =>
        string.Join(';', session.Execute(sql).Rows.Select(row => string.Join(',', row.Select(Shown))));

    internal static string ErrorOf(SqlSession session, string sql) =>
        Assert.ThrowsExactly<SqlException>(() => session.Execute(sql)).Message;

    private static string Shown(SqlValue value) => value.IsNull ? "NULL" : SqlAffinityConversion.ToText(value).Text;

    /// <summary>A clock one second later at each reading, from 2026-12-21 00:00:01 UTC, so each reading can be told apart.</summary>
    internal sealed class SteppingClock : TimeProvider
    {
        private int readings;

        public override DateTimeOffset GetUtcNow() =>
            DateTimeOffset.Parse("2026-12-21T00:00:00Z", CultureInfo.InvariantCulture).AddSeconds(++readings);
    }
}
