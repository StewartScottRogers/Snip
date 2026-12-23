namespace Snip.Gdu.Options;

/// <summary>One field of gdu's <c>app.Flags</c>, with the value a run gives it.</summary>
/// <param name="GoName">The field's name in Go, which the log prints.</param>
/// <param name="Key">Its config file key, or null when the file cannot hold it.</param>
/// <param name="Kind">The kind of a leaf, or null for a struct.</param>
/// <param name="Value">A leaf's value.</param>
/// <param name="Fields">A struct's own fields, in Go's order.</param>
internal sealed record GduFlagsNode(string GoName, string? Key, GduSettingKind? Kind, GduSettingValue Value, IReadOnlyList<GduFlagsNode> Fields)
{
    /// <summary>A bool field.</summary>
    public static GduFlagsNode Bool(string goName, string? key, bool value) => new(goName, key, GduSettingKind.Bool, GduSettingValue.Zero with { Bool = value }, []);

    /// <summary>An integer field.</summary>
    public static GduFlagsNode Int(string goName, string key, long value) => new(goName, key, GduSettingKind.Int, GduSettingValue.Zero with { Int = value }, []);

    /// <summary>A string field.</summary>
    public static GduFlagsNode Text(string goName, string? key, string value) => new(goName, key, GduSettingKind.String, GduSettingValue.Zero with { Text = value }, []);

    /// <summary>A string list field.</summary>
    public static GduFlagsNode List(string goName, string key, IReadOnlyList<string> value) =>
        new(goName, key, GduSettingKind.StringList, GduSettingValue.Zero with { List = value }, []);

    /// <summary>A struct field.</summary>
    public static GduFlagsNode Struct(string goName, string key, params IReadOnlyList<GduFlagsNode> fields) => new(goName, key, null, GduSettingValue.Zero, fields);
}
