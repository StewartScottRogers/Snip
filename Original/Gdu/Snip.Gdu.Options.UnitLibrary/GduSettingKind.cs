namespace Snip.Gdu.Options;

/// <summary>The Go type of a gdu setting, which decides how its value is parsed.</summary>
internal enum GduSettingKind
{
    /// <summary>A Go <c>bool</c>: a flag needs no value.</summary>
    Bool,

    /// <summary>A Go <c>int</c> or <c>int64</c>.</summary>
    Int,

    /// <summary>A Go <c>string</c>.</summary>
    String,

    /// <summary>A Go <c>[]string</c>: pflag's string slice, read as one CSV record.</summary>
    StringList,

    /// <summary>A Go <c>[]app.CleanupRule</c>: the config file's <c>cleanup.rules</c>, which no flag sets.</summary>
    CleanupRules,
}
