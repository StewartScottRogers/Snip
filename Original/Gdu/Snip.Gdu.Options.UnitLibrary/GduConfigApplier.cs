using System.Globalization;

namespace Snip.Gdu.Options;

/// <summary>
/// yaml.v3's <c>Unmarshal</c> of one config file into gdu's settings: every key gdu knows lands in
/// its setting, every key it does not is listed with its line, and every value of the wrong type
/// or repeated key is an error that leaves the options as they were.
/// </summary>
internal sealed class GduConfigApplier(GduOptions initial)
{
    private readonly List<string> typeErrors = [];
    private readonly List<string> unknownKeys = [];

    /// <summary>The options with the file applied, once <see cref="Apply"/> returned no error.</summary>
    public GduOptions Options { get; private set; } = initial;

    /// <summary>The keys gdu does not know, as <c>key (line N)</c>.</summary>
    public IReadOnlyList<string> UnknownKeys => unknownKeys;

    /// <summary>Applies the config file text; returns yaml.v3's error text, else null.</summary>
    public string? Apply(string text)
    {
        GduYamlNode? root = GduYamlReader.Read(text, out string? syntaxError);
        if (syntaxError is not null)
        {
            return syntaxError;
        }

        ApplyRoot(root);
        return typeErrors.Count == 0 ? null : "yaml: unmarshal errors:\n  " + string.Join("\n  ", typeErrors);
    }

    private void ApplyRoot(GduYamlNode? root)
    {
        if (root is GduYamlMapping mapping)
        {
            ApplyMapping(mapping, "", null);
        }
        else if (root is not null && !IsNull(root))
        {
            typeErrors.Add(GduYamlDecoder.Mismatch(root, "app.Flags"));
        }
    }

    private static bool IsNull(GduYamlNode node) => node is GduYamlScalar { IsNull: true };

    private void ApplyMapping(GduYamlMapping mapping, string prefix, IReadOnlyDictionary<string, GduConfigField>? fields)
    {
        Dictionary<string, int> seen = [];
        foreach (GduYamlEntry entry in mapping.Entries)
        {
            if (seen.TryGetValue(entry.Key, out int firstLine))
            {
                typeErrors.Add(string.Create(CultureInfo.InvariantCulture, $"line {entry.KeyLine}: mapping key \"{entry.Key}\" already defined at line {firstLine}"));
                continue;
            }

            seen[entry.Key] = entry.KeyLine;
            ApplyEntry(entry, prefix, fields);
        }
    }

    private void ApplyEntry(GduYamlEntry entry, string prefix, IReadOnlyDictionary<string, GduConfigField>? fields)
    {
        GduSetting? setting = GduSettings.FindConfigKey(prefix + entry.Key);
        if (setting is not null)
        {
            ApplySetting(setting, entry.Value);
            return;
        }

        IReadOnlyDictionary<string, GduConfigField> known = fields ?? GduConfigField.TopLevelStructs;
        if (known.TryGetValue(entry.Key, out GduConfigField? field))
        {
            CheckField(field, entry.Value, prefix + entry.Key + ".");
            return;
        }

        unknownKeys.Add(string.Create(CultureInfo.InvariantCulture, $"{entry.Key} (line {entry.KeyLine})"));
    }

    private void ApplySetting(GduSetting setting, GduYamlNode node)
    {
        string goType = setting.Kind switch
        {
            GduSettingKind.Bool => "bool",
            GduSettingKind.Int => setting.ConfigKey == "min-size" ? "int64" : "int",
            GduSettingKind.String => "string",
            _ => "[]string",
        };
        string? error = GduYamlDecoder.Decode(node, setting.Kind, goType, out GduSettingValue value);
        if (error is not null)
        {
            typeErrors.Add(error);
            return;
        }

        Options = setting.Apply(Options, value);
    }

    private void CheckField(GduConfigField field, GduYamlNode node, string prefix)
    {
        if (field.Kind is GduSettingKind kind)
        {
            AddError(GduYamlDecoder.Decode(node, kind, field.GoType, out _));
        }
        else if (node is GduYamlMapping mapping)
        {
            CheckStruct(field, mapping, prefix);
        }
        else if (!IsNull(node))
        {
            typeErrors.Add(GduYamlDecoder.Mismatch(node, field.GoType));
        }
    }

    private void CheckStruct(GduConfigField field, GduYamlMapping mapping, string prefix)
    {
        if (field.Fields is not null)
        {
            ApplyMapping(mapping, prefix, field.Fields);
        }
    }

    private void AddError(string? error)
    {
        if (error is not null)
        {
            typeErrors.Add(error);
        }
    }
}
