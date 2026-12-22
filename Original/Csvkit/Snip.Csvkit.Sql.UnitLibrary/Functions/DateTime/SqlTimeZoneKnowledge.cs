namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// What a time value is known to be in, so that <c>localtime</c> and <c>utc</c> convert it at most once:
/// <c>datetime('2024-01-15 12:00Z','utc')</c> changes nothing (observed, sqlite3 3.50.4).
/// </summary>
internal enum SqlTimeZoneKnowledge
{
    /// <summary>Nothing says; either modifier converts.</summary>
    Unknown,

    /// <summary>UTC: <c>now</c>, a value with a time zone suffix, or one <c>utc</c> converted.</summary>
    Utc,

    /// <summary>Local time, converted by <c>localtime</c>.</summary>
    Local,
}
