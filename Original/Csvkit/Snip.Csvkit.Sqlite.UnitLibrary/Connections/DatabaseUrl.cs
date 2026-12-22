using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Sqlite.Connections;

/// <summary>
/// A database URL's parts, as SQLAlchemy 2.1.10's <c>make_url</c> finds them (<c>engine/url.py</c> <c>_parse_url</c>); a
/// part the URL does not have is null. The password is never in <see cref="ToString"/>, so not in any message.
/// </summary>
internal sealed class DatabaseUrl
{
    // url.py lines 915-936. As re.match, it need not reach the text's end.
    private static readonly Regex Pattern = new(
        """
        \A(?<name>[\w+]+)://
        (?:
            (?<username>[^:/]*)
            (?::(?<password>[^@]*))?
        @)?
        (?:
            (?:
                \[(?<ipv6host>[^/?]+)\] |
                (?<ipv4host>[^/:?]+)
            )?
            (?::(?<port>[^/?]*))?
        )?
        (?:/(?<database>[^?]*))?
        (?:\?(?<query>.*))?
        """,
        RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant);

    private DatabaseUrl(Match match)
    {
        DriverName = match.Groups["name"].Value;
        UserName = Unquoted(match, "username");
        Password = Unquoted(match, "password");
        Host = TextOf(match, "ipv4host") ?? TextOf(match, "ipv6host");
        Port = FindPort(match);
        Database = Unquoted(match, "database");
        Query = PercentEncoding.ParseQuery(match.Groups["query"].Value)
            .GroupBy(pair => pair.Key, pair => pair.Value)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<string>)[.. group]);
    }

    /// <summary>The dialect, or <c>dialect+driver</c>: what is before <c>://</c>.</summary>
    internal string DriverName { get; }

    /// <summary>The user name.</summary>
    internal string? UserName { get; }

    /// <summary>The password. Keep it out of every message.</summary>
    internal string? Password { get; }

    /// <summary>The host, without the brackets of an IPv6 address.</summary>
    internal string? Host { get; }

    /// <summary>The port.</summary>
    internal BigInteger? Port { get; }

    /// <summary>What follows the first slash after the host: for sqlite the file's path.</summary>
    internal string? Database { get; }

    /// <summary>The query string's values by name; a name given twice has both.</summary>
    internal IReadOnlyDictionary<string, IReadOnlyList<string>> Query { get; }

    /// <summary>Parses a URL.</summary>
    /// <exception cref="PythonException">SQLAlchemy's <c>ArgumentError</c>, or <c>int</c>'s <c>ValueError</c> for the port.</exception>
    internal static DatabaseUrl Parse(string text)
    {
        Match match = Pattern.Match(text);
        return match.Success
            ? new DatabaseUrl(match)
            : throw new PythonException("ArgumentError", "Could not parse SQLAlchemy URL from given URL string");
    }

    /// <summary><c>str(url)</c> (<c>render_as_string</c>): the URL with <c>***</c> for the password.</summary>
    /// <returns>The text.</returns>
    public override string ToString()
    {
        StringBuilder text = new($"{DriverName}://");
        AppendUser(text);
        AppendServer(text);
        if (Database is not null)
        {
            text.Append('/').Append(PercentEncoding.Quote(Database, " +/"));
        }

        if (Query.Count > 0)
        {
            text.Append('?').AppendJoin('&', Query.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .SelectMany(pair => pair.Value.Select(value => $"{PercentEncoding.QuotePlus(pair.Key)}={PercentEncoding.QuotePlus(value)}")));
        }

        return text.ToString();
    }

    private void AppendUser(StringBuilder text)
    {
        if (UserName is null)
        {
            return;
        }

        text.Append(PercentEncoding.Quote(UserName, " +"));
        text.Append(Password is null ? "@" : ":***@");
    }

    private void AppendServer(StringBuilder text)
    {
        if (Host is not null)
        {
            text.Append(Host.Contains(':') ? $"[{Host}]" : Host);
        }

        if (Port is not null)
        {
            text.Append(':').Append(Port);
        }
    }

    private static BigInteger? FindPort(Match match) => TextOf(match, "port") is string port ? PythonConversions.ToInteger(port) : null;

    private static string? TextOf(Match match, string group) => match.Groups[group] is { Success: true } found ? found.Value : null;

    private static string? Unquoted(Match match, string group) => TextOf(match, group) is string text ? PercentEncoding.Unquote(text) : null;

}
