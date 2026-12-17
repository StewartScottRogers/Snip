using System.Globalization;

namespace Snip.Fd.Filters;

/// <summary>
/// fd's <c>-o</c>/<c>--owner</c> filter: <c>user</c>, <c>:group</c> or <c>user:group</c>, each a
/// name or a number, each optionally preceded by <c>!</c> to require a different owner. A half left
/// empty is not checked.
/// </summary>
/// <param name="User">The check on the entry's user id, or null to skip it.</param>
/// <param name="Group">The check on the entry's group id, or null to skip it.</param>
public sealed record OwnerFilter(OwnerCheck? User, OwnerCheck? Group)
{
    /// <summary>Reads an <c>-o</c> value as fd 10.5.2 does.</summary>
    /// <param name="text">The value as given.</param>
    /// <param name="accounts">Resolves a name that is not a number.</param>
    /// <param name="filter">The filter, or null when the value is valid but checks nothing (<c>""</c> or <c>":"</c>).</param>
    /// <param name="error">fd's reason the value is invalid, such as <c>'x' is not a recognized user name</c>; null when valid.</param>
    /// <returns>Whether <paramref name="text"/> is a valid owner value.</returns>
    public static bool TryParse(string text, IAccountLookup accounts, out OwnerFilter? filter, out string? error)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(accounts);
        filter = null;
        string[] halves = text.Split(':');
        if (halves.Length > 2)
        {
            error = $"more than one ':' present in owner string '{text}'. See 'fd --help'.";
            return false;
        }

        string groupText = halves.Length == 2 ? halves[1] : string.Empty;
        return TryParseHalves(halves[0], groupText, accounts, out filter, out error);
    }

    private static bool TryParseHalves(string userText, string groupText, IAccountLookup accounts, out OwnerFilter? filter, out string? error)
    {
        filter = null;
        if (!TryParseCheck(userText, "user", accounts.TryGetUserId, out OwnerCheck? user, out error)
            || !TryParseCheck(groupText, "group", accounts.TryGetGroupId, out OwnerCheck? group, out error))
        {
            return false;
        }

        filter = user is null && group is null ? null : new OwnerFilter(user, group);
        return true;
    }

    /// <summary>Whether <paramref name="entry"/>'s owner passes both checks.</summary>
    /// <param name="entry">The entry.</param>
    public bool IsMatch(FilterEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return (User is null || User.IsSatisfiedBy(entry.UserId)) && (Group is null || Group.IsSatisfiedBy(entry.GroupId));
    }

    private delegate bool NameLookup(string name, out uint id);

    private static bool TryParseCheck(string text, string kind, NameLookup lookup, out OwnerCheck? check, out string? error)
    {
        check = null;
        error = null;
        if (text.Length == 0)
        {
            return true;
        }

        bool isNegated = text[0] == '!';
        string idText = isNegated ? text[1..] : text;
        if (!TryParseNumber(idText, out uint id) && !lookup(idText, out id))
        {
            error = $"'{idText}' is not a recognized {kind} name";
            return false;
        }

        check = new OwnerCheck(id, isNegated);
        return true;
    }

    // Rust's u32 parse: one optional '+', then ASCII digits only.
    private static bool TryParseNumber(string text, out uint id)
    {
        string digits = text.StartsWith('+') ? text[1..] : text;
        return uint.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out id);
    }
}
