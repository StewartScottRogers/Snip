using System.Collections;
using System.Reflection;
using Snip.Ripgrep.Options.Flags;

namespace Snip.Ripgrep.Options.UnitTests.Flags;

/// <summary>Describes one property of <see cref="RipgrepSettings"/> as short text, so a data row can name its expected value.</summary>
internal static class RipgrepSettingDescriber
{
    public static string Describe(RipgrepSettings settings, string propertyName)
    {
        PropertyInfo property = typeof(RipgrepSettings).GetProperty(propertyName)
            ?? throw new ArgumentException($"No setting {propertyName}.", nameof(propertyName));
        return DescribeValue(property.GetValue(settings));
    }

    private static string DescribeValue(object? value) => value switch
    {
        null => "null",
        string text => text,
        IEnumerable items => "[" + string.Join(",", items.Cast<object?>().Select(DescribeValue)) + "]",
        RipgrepTypeChange or RipgrepPatternSource or RipgrepPathSource or RipgrepSort =>
            string.Join(":", value.GetType().GetProperties().Where(p => p.Name != "EqualityContract").Select(p => DescribeValue(p.GetValue(value)))),
        _ => value.ToString()!,
    };
}
