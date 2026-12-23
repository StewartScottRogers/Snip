using System.Globalization;
using System.Text;

namespace Snip.Gdu.Options;

/// <summary>
/// gdu's <c>writeConfig</c>: the config file's text, in yaml.v3's layout. It holds the settings that differ from the
/// baseline (the defaults and the system file) and every setting the user's own file holds, in the order of gdu's flags.
/// </summary>
internal static class GduConfigFileText
{
    private const string Nested = "    ";

    // What applies to a single run (oneOffSettings in config.go): saved only when the user's file already holds it.
    private static readonly HashSet<string> SingleRunKeys =
    [
        "input-file", "output-file", "output-attrs", "read-from-storage", "db", "since", "until", "max-age", "min-age", "min-size",
    ];

    /// <summary>Writes the file.</summary>
    /// <param name="current">The options to save.</param>
    /// <param name="baseline">The options before the user's file and the command line.</param>
    /// <param name="userFile">The user's file as read, or null.</param>
    /// <returns>The whole text; <c>{}</c> when there is nothing to save.</returns>
    public static string Format(GduOptions current, GduOptions baseline, GduYamlNode? userFile)
    {
        IEnumerable<GduFlagsNode> saveable = GduFlagsTree.Of(current).Where(node => !IsForThisRunOnly(node, userFile));
        StringBuilder text = new();
        AppendKept(text, saveable, GduFlagsTree.Of(baseline), userFile, string.Empty);
        return text.Length == 0 ? "{}\n" : text.ToString();
    }

    private static bool IsForThisRunOnly(GduFlagsNode node, GduYamlNode? userFile) =>
        node.Key is not string key || (SingleRunKeys.Contains(key) && EntryOf(userFile, key) is null);

    private static void AppendKept(StringBuilder text, IEnumerable<GduFlagsNode> current, IReadOnlyList<GduFlagsNode> baseline, GduYamlNode? user, string indent)
    {
        foreach (GduFlagsNode node in current)
        {
            GduFlagsNode before = baseline.First(candidate => candidate.GoName == node.GoName);
            GduYamlNode? entry = EntryOf(user, node.Key!);
            if (node.Kind is null)
            {
                AppendKeptStruct(text, node, before, entry, indent);
            }
            else if (entry is not null || ValueText(node, indent) != ValueText(before, indent))
            {
                text.Append(indent).Append(node.Key).Append(':').Append(ValueText(node, indent));
            }
        }
    }

    private static void AppendKeptStruct(StringBuilder text, GduFlagsNode node, GduFlagsNode before, GduYamlNode? entry, string indent)
    {
        StringBuilder fields = new();
        AppendKept(fields, node.Fields, before.Fields, entry, indent + Nested);
        if (fields.Length > 0)
        {
            text.Append(indent).Append(node.Key).Append(":\n").Append(fields);
        }
    }

    private static GduYamlNode? EntryOf(GduYamlNode? node, string key) =>
        node is GduYamlMapping mapping ? mapping.Entries.FirstOrDefault(entry => entry.Key == key)?.Value : null;

    // What follows a key's colon, its line endings included.
    private static string ValueText(GduFlagsNode leaf, string indent) => leaf.Kind switch
    {
        GduSettingKind.Bool => leaf.Value.Bool ? " true\n" : " false\n",
        GduSettingKind.Int => string.Create(CultureInfo.InvariantCulture, $" {leaf.Value.Int}\n"),
        GduSettingKind.String => $" {GduYamlScalarText.Format(leaf.Value.Text)}\n",
        GduSettingKind.StringList => ListText(leaf.Value.List, indent + Nested),
        _ => RulesText(leaf.Value.Rules, indent + Nested),
    };

    private static string ListText(IReadOnlyList<string> items, string indent) => items.Count == 0
        ? " []\n"
        : "\n" + string.Concat(items.Select(item => $"{indent}- {GduYamlScalarText.Format(item)}\n"));

    private static string RulesText(IReadOnlyList<IReadOnlyDictionary<string, GduSettingValue>> rules, string indent) => rules.Count == 0
        ? " []\n"
        : "\n" + string.Concat(rules.Select(rule => $"{indent}- {RuleText(rule, indent + "  ")}"));

    // Every field of a rule, those the file left out too; the first follows the dash.
    private static string RuleText(IReadOnlyDictionary<string, GduSettingValue> rule, string indent) =>
        string.Join(indent, GduFlagsTree.RuleFields.Select(field => $"{field.Key}:{RuleValueText(rule.GetValueOrDefault(field.Key, GduSettingValue.Zero), field.Key, indent)}"));

    private static string RuleValueText(GduSettingValue value, string key, string indent) =>
        key == "markers" ? ListText(value.List, indent + "  ") : $" {GduYamlScalarText.Format(value.Text)}\n";
}
