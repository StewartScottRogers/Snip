namespace Snip.Jq.Json.Reading;

/// <summary>The last token the streaming parser saw: jv_parse.c's <c>enum last_seen</c>.</summary>
internal enum JqStreamLastSeen
{
    None,
    OpenArray,
    OpenObject,
    Colon,
    Comma,
    Value,
}
