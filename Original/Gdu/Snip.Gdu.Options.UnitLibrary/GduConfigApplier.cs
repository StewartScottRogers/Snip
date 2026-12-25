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

    /// <summary>Applies the config file text, giving the document it holds; returns the lines of yaml.v3's error text, else null.</summary>
    public IReadOnlyList<string>? Apply(string text, out GduYamlNode? root)
    {
        root = GduYamlReader.Read(text, out string? syntaxError);
        if (syntaxError is not null)
        {
            return [syntaxError];
        }

        ApplyRoot(root);
        return typeErrors.Count == 0 ? null : ["yaml: unmarshal errors:", .. typeErrors.Select(error => "  " + error)];
    }

    private void ApplyRoot(GduYamlNode? root)
    {
        if (root is GduYamlMapping mapping)
        {
            ApplyMapping(mapping, "", GduConfigField.TopLevelStructs);
        }
        else if (root is not null && !IsNull(root))
        {
            typeErrors.Add(GduYamlDecoder.Mismatch(root, "app.Flags"));
        }
    }

    private static bool IsNull(GduYamlNode node) => node is GduYamlScalar { IsNull: true };

    // yaml.v3 leaves a Go bool, int or string as it was when the file says null, and empties a slice.
    private static bool LeavesValue(GduYamlNode node, GduSettingKind kind) =>
        IsNull(node) && kind is not (GduSettingKind.StringList or GduSettingKind.CleanupRules);

    private void ApplyMapping(GduYamlMapping mapping, string prefix, IReadOnlyDictionary<string, GduConfigField> fields)
    {
        if (HasRepeatedKey(mapping))
        {
            return;
        }

        foreach (GduYamlEntry entry in mapping.Entries)
        {
            ApplyEntry(entry, prefix + entry.Key, fields);
        }
    }

    // yaml.v3 names every pair of equal keys and then reads nothing of the mapping.
    private bool HasRepeatedKey(GduYamlMapping mapping)
    {
        int before = typeErrors.Count;
        foreach (IGrouping<string, GduYamlEntry> repeated in mapping.Entries.GroupBy(entry => entry.Key, StringComparer.Ordinal))
        {
            int[] lines = [.. repeated.Select(entry => entry.KeyLine)];
            typeErrors.AddRange(
                from first in Enumerable.Range(0, lines.Length)
                from later in Enumerable.Range(first + 1, lines.Length - first - 1)
                select string.Create(CultureInfo.InvariantCulture, $"line {lines[later]}: mapping key \"{repeated.Key}\" already defined at line {lines[first]}"));
        }

        return typeErrors.Count > before;
    }

    private void ApplyEntry(GduYamlEntry entry, string key, IReadOnlyDictionary<string, GduConfigField> fields)
    {
        if (GduSettings.FindConfigKey(key) is GduSetting setting)
        {
            ApplySetting(setting, entry.Value);
        }
        else if (fields.TryGetValue(entry.Key, out GduConfigField? field))
        {
            ApplyField(field, entry.Value, key);
        }
        else
        {
            AddUnknown(entry);
        }
    }

    private void AddUnknown(GduYamlEntry entry) =>
        unknownKeys.Add(string.Create(CultureInfo.InvariantCulture, $"{entry.Key} (line {entry.KeyLine})"));

    private void ApplySetting(GduSetting setting, GduYamlNode node)
    {
        if (LeavesValue(node, setting.Kind))
        {
            return;
        }

        string goType = setting.Kind switch
        {
            GduSettingKind.Bool => "bool",
            GduSettingKind.Int => setting.ConfigKey == "min-size" ? "int64" : "int",
            GduSettingKind.String => "string",
            _ => "[]string",
        };
        Options = setting.Apply(Options, Decode(node, setting.Kind, goType));
    }

    private void ApplyField(GduConfigField field, GduYamlNode node, string key)
    {
        if (field.Kind is GduSettingKind kind)
        {
            ApplyFileOnlySetting(kind, field.GoType, node, key);
        }
        else if (node is GduYamlMapping mapping)
        {
            ApplyMapping(mapping, key + ".", field.Fields);
        }
        else if (!IsNull(node))
        {
            typeErrors.Add(GduYamlDecoder.Mismatch(node, field.GoType));
        }
    }

    private void ApplyFileOnlySetting(GduSettingKind kind, string goType, GduYamlNode node, string key)
    {
        if (LeavesValue(node, kind))
        {
            return;
        }

        GduSettingValue value = kind == GduSettingKind.CleanupRules ? DecodeRules(node, goType) : Decode(node, kind, goType);
        Options = Options with { FileOnlySettings = new Dictionary<string, GduSettingValue>(Options.FileOnlySettings) { [key] = value } };
    }

    private GduSettingValue Decode(GduYamlNode node, GduSettingKind kind, string goType)
    {
        string? error = GduYamlDecoder.Decode(node, kind, goType, out GduSettingValue value);
        if (error is not null)
        {
            typeErrors.Add(error);
        }

        return value;
    }

    private GduSettingValue DecodeRules(GduYamlNode node, string goType)
    {
        List<IReadOnlyDictionary<string, GduSettingValue>> rules = [];
        if (node is GduYamlSequence sequence)
        {
            rules.AddRange(sequence.Items.Where(item => !IsNull(item)).Select(DecodeRule));
        }
        else if (!IsNull(node))
        {
            typeErrors.Add(GduYamlDecoder.Mismatch(node, goType));
        }

        return GduSettingValue.Zero with { Rules = rules };
    }

    private Dictionary<string, GduSettingValue> DecodeRule(GduYamlNode node)
    {
        Dictionary<string, GduSettingValue> rule = [];
        if (node is not GduYamlMapping mapping)
        {
            typeErrors.Add(GduYamlDecoder.Mismatch(node, "app.CleanupRule"));
            return rule;
        }

        IEnumerable<GduYamlEntry> entries = HasRepeatedKey(mapping) ? [] : mapping.Entries;
        foreach (GduYamlEntry entry in entries)
        {
            if (!GduConfigField.CleanupRule.TryGetValue(entry.Key, out GduConfigField? field))
            {
                AddUnknown(entry);
            }
            else if (!IsNull(entry.Value))
            {
                rule[entry.Key] = Decode(entry.Value, field.Kind!.Value, field.GoType);
            }
        }

        return rule;
    }
}
