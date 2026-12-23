using System.Collections;
using System.Text;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>Writes a decoded value as Go's <c>%#v</c> does, for the error that names a list or map used as a key: <c>[]interface {}{1, "a"}</c>.</summary>
internal sealed class YamlGoSyntax
{
    /// <summary>The length at which the text stops growing, since aliases can make it far longer than the input.</summary>
    internal const int MaximumLength = 1 << 24;

    private readonly StringBuilder text = new();

    /// <summary>Writes a value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Its text, cut off when it is very long.</returns>
    public static string Write(YamlValue value)
    {
        YamlGoSyntax syntax = new();
        NestedSteps.Run(syntax.Append(value));
        return syntax.text.ToString();
    }

    private IEnumerator? Append(YamlValue value)
    {
        if (value is not YamlScalarValue scalar)
        {
            return this.AppendCollection((YamlCollectionValue)value);
        }

        this.text.Append(scalar.GoSyntax);
        return null;
    }

    private IEnumerator AppendCollection(YamlCollectionValue collection)
    {
        this.text.Append(collection.GoTypeName);
        char separator = '{';
        foreach ((string key, YamlValue item) in ItemsOf(collection))
        {
            if (this.text.Length > MaximumLength)
            {
                yield break;
            }

            this.text.Append(separator == '{' ? "{" : ", ").Append(key);
            separator = ',';
            yield return this.Append(item);
        }

        this.text.Append(separator == '{' ? "{}" : "}");
    }

    private static IEnumerable<(string Key, YamlValue Item)> ItemsOf(YamlCollectionValue collection) => collection is YamlMapValue map
        ? map.Entries.Values.OrderBy(entry => entry.Key, YamlKeyOrder.Instance).Select(entry => (entry.Key.GoSyntax + ":", entry.Value))
        : ((YamlListValue)collection).Items.Select(item => (string.Empty, item));
}
