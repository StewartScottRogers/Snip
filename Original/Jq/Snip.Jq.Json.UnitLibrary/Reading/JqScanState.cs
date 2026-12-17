namespace Snip.Jq.Json.Reading;

/// <summary>Where the scanner is: jv_parse.c's <c>JV_PARSER_*</c> states.</summary>
internal enum JqScanState
{
    Normal,
    InString,
    InStringEscape,
    WaitingForRecordSeparator,
}
