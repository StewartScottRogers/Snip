namespace Snip.Gdu.Options;

/// <summary>A parsed value for one setting; only the member its kind names is meaningful.</summary>
/// <param name="Bool">The value of a <see cref="GduSettingKind.Bool"/> setting.</param>
/// <param name="Int">The value of a <see cref="GduSettingKind.Int"/> setting.</param>
/// <param name="Text">The value of a <see cref="GduSettingKind.String"/> setting.</param>
/// <param name="List">The value of a <see cref="GduSettingKind.StringList"/> setting.</param>
internal readonly record struct GduSettingValue(bool Bool, long Int, string Text, IReadOnlyList<string> List)
{
    /// <summary>Go's zero value of every kind.</summary>
    public static GduSettingValue Zero { get; } = new(false, 0, "", []);

    /// <summary>The value of a <see cref="GduSettingKind.CleanupRules"/> setting: each rule's values by config key, those the file gives.</summary>
    public IReadOnlyList<IReadOnlyDictionary<string, GduSettingValue>> Rules { get; init; } = [];
}
