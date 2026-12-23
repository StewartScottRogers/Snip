namespace Snip.Gdu.Options;

/// <summary>
/// One key gdu's config file knows beneath the top level (the terminal UI's <c>style</c> and
/// <c>sorting</c>, <c>web</c>, <c>cleanup</c>): its Go type, and its own keys when it is a struct.
/// </summary>
/// <param name="GoType">The Go type yaml.v3 names in an error (<c>bool</c>, <c>app.Style</c>).</param>
/// <param name="Kind">The kind of a leaf, or null for a struct.</param>
/// <param name="Fields">A struct's own keys; empty for a leaf.</param>
internal sealed record GduConfigField(string GoType, GduSettingKind? Kind, IReadOnlyDictionary<string, GduConfigField> Fields)
{
    private static readonly GduConfigField Text = Leaf("string", GduSettingKind.String);
    private static readonly GduConfigField TextList = Leaf("[]string", GduSettingKind.StringList);
    private static readonly GduConfigField Flag = Leaf("bool", GduSettingKind.Bool);
    private static readonly GduConfigField Number = Leaf("int", GduSettingKind.Int);

    /// <summary>The structs beneath the top level, by key, from <c>cmd/gdu/app/app.go</c> and <c>cleanup.go</c> at v6.0.0.</summary>
    public static IReadOnlyDictionary<string, GduConfigField> TopLevelStructs { get; } = new Dictionary<string, GduConfigField>
    {
        ["style"] = Struct("app.Style", new()
        {
            ["footer"] = Struct("app.FooterColorStyle", new() { ["text-color"] = Text, ["background-color"] = Text, ["number-color"] = Text }),
            ["selected-row"] = Struct("app.ColorStyle", new() { ["text-color"] = Text, ["background-color"] = Text }),
            ["marked"] = Struct("app.ColorStyle", new() { ["text-color"] = Text, ["background-color"] = Text }),
            ["result-row"] = Struct("app.ResultRowColorStyle", new() { ["number-color"] = Text, ["directory-color"] = Text }),
            ["header"] = Struct("app.HeaderColorStyle", new() { ["text-color"] = Text, ["background-color"] = Text, ["hidden"] = Flag }),
            ["progress-modal"] = Struct("app.ProgressModalOpts", new() { ["current-item-path-max-len"] = Number, ["show-disk-progress-bar"] = Flag }),
            ["use-old-size-bar"] = Flag,
            ["show-bar-percentage"] = Flag,
            ["show-item-count-bar"] = Flag,
        }),
        ["sorting"] = Struct("app.Sorting", new() { ["by"] = Text, ["order"] = Text }),
        ["web"] = Struct("app.WebConfig", new() { ["listen"] = Text, ["open-browser"] = Flag, ["browser"] = Text }),
        ["cleanup"] = Struct("app.CleanupConfig", new() { ["exclude"] = TextList, ["rules"] = Leaf("[]app.CleanupRule", GduSettingKind.CleanupRules) }),
    };

    /// <summary>The keys of one of <c>cleanup</c>'s <c>rules</c>, from <c>cmd/gdu/app/cleanup.go</c> at v6.0.0.</summary>
    public static IReadOnlyDictionary<string, GduConfigField> CleanupRule { get; } = new Dictionary<string, GduConfigField>
    {
        ["category"] = Text,
        ["confidence"] = Text,
        ["dir"] = Text,
        ["file"] = Text,
        ["path"] = Text,
        ["under"] = Text,
        ["markers"] = TextList,
        ["hint"] = Text,
    };

    private static GduConfigField Leaf(string goType, GduSettingKind kind) => new(goType, kind, new Dictionary<string, GduConfigField>());

    private static GduConfigField Struct(string goType, Dictionary<string, GduConfigField> fields) => new(goType, null, fields);
}
