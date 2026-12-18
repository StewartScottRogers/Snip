using System.Text.RegularExpressions;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// The objects jq's <c>match</c> yields: <c>offset</c> and <c>length</c> in code points, the matched
/// <c>string</c>, and one capture object per group with its <c>name</c>. Keys come in the order jq-1.8.2 writes them,
/// which differs for a capture that matched nothing (<c>offset</c>, <c>string</c>, <c>length</c>, <c>name</c>).
/// </summary>
internal static class JqMatchObjects
{
    /// <summary>Builds the object for one match.</summary>
    /// <param name="text">The string searched.</param>
    /// <param name="hit">The match.</param>
    /// <param name="groupNames">Each capturing group's name, or null.</param>
    /// <param name="counter">The code point counter over the string.</param>
    /// <returns>The match object.</returns>
    public static JqObject Create(string text, JqRegexHit hit, IReadOnlyList<string?> groupNames, JqCodePointCounter counter)
    {
        int offset = counter.Before(hit.Start);
        IEnumerable<JqValue> captures = groupNames.Select((name, group) => hit.Length == 0
            ? EmptyCapture(hit.Groups[group + 1].Success ? offset : -1, name)
            : Capture(text, hit.Groups[group + 1], name, counter));
        string matched = text.Substring(hit.Start, hit.Length);
        return Object(
            ("offset", Number(offset)),
            ("length", Number(JqCodePointCounter.Length(matched))),
            ("string", new JqString(matched)),
            ("captures", new JqArray(captures)));
    }

    private static JqValue Capture(string text, Group group, string? name, JqCodePointCounter counter)
    {
        if (!group.Success || group.Length == 0)
        {
            return EmptyCapture(group.Success ? counter.Before(group.Index) : -1, name);
        }

        return Object(
            ("offset", Number(counter.Before(group.Index))),
            ("length", Number(JqCodePointCounter.Length(text.AsSpan(group.Index, group.Length)))),
            ("string", new JqString(group.Value)),
            ("name", Name(name)));
    }

    private static JqObject EmptyCapture(int offset, string? name)
    {
        return Object(
            ("offset", Number(offset)),
            ("string", offset < 0 ? JqValue.Null : new JqString(string.Empty)),
            ("length", Number(0)),
            ("name", Name(name)));
    }

    private static JqObject Object(params (string Key, JqValue Value)[] members)
    {
        return new JqObject(members.Select(member => new KeyValuePair<string, JqValue>(member.Key, member.Value)));
    }

    private static JqNumber Number(int value) => new(value);

    private static JqValue Name(string? name) => name is null ? JqValue.Null : new JqString(name);
}
