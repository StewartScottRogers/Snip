namespace Snip.Gdu.Options;

/// <summary>
/// One key gdu's config file knows beneath the top level (the terminal UI's <c>style</c> and
/// <c>sorting</c>, <c>web</c>, <c>cleanup</c>): its Go type, and its own keys when it is a struct.
/// </summary>
/// <param name="GoType">The Go type yaml.v3 names in an error (<c>bool</c>, <c>app.Style</c>).</param>
/// <param name="Kind">The scalar kind of a leaf, or null for a struct.</param>
/// <param name="Fields">A struct's own keys; null for a leaf or for a struct read without checking its keys.</param>
internal sealed record GduConfigField(string GoType, GduSettingKind? Kind, IReadOnlyDictionary<string, GduConfigField>? Fields)
{
    private static readonly GduConfigField Text = new("string", GduSettingKind.String, null);
    private static readonly GduConfigField Flag = new("bool", GduSettingKind.Bool, null);
    private static readonly GduConfigField Number = new("int", GduSettingKind.Int, null);

    /// <summary>The structs beneath the top level, by key, from <c>cmd/gdu/app/app.go</c> at v6.0.0.</summary>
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
        ["cleanup"] = new("app.CleanupConfig", null, null),
    };

    private static GduConfigField Struct(string goType, Dictionary<string, GduConfigField> fields) => new(goType, null, fields);
}
