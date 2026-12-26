namespace Snip.Gdu.Options;

/// <summary>A parsed value for one setting; only the field its kind names is meaningful.</summary>
/// <param name="Bool">The value of a <see cref="GduSettingKind.Bool"/> setting.</param>
/// <param name="Int">The value of a <see cref="GduSettingKind.Int"/> setting.</param>
/// <param name="Text">The value of a <see cref="GduSettingKind.String"/> setting.</param>
/// <param name="List">The value of a <see cref="GduSettingKind.StringList"/> setting.</param>
internal readonly record struct GduSettingValue(bool Bool, long Int, string Text, IReadOnlyList<string> List);
