using System.Text;
using Snip.Miller.Dsl.Functions;

namespace Snip.Miller.Help;

/// <summary>
/// What mlr 6.24.0's help prints about the DSL's built-in functions. The names and classes come from
/// <see cref="MillerFunctionNameTable"/>; this library adds each function's usage text.
/// </summary>
public static class MillerFunctionHelp
{
    private static readonly Dictionary<string, string> UsagesByName = new(MillerHelpAsset.Read("Functions"), StringComparer.Ordinal);

    // mlr lists names that start with a letter first, then the operators, each by byte value.
    private static readonly MillerFunctionDescriptor[] Functions =
        [.. MillerFunctionNameTable.All.OrderBy(function => char.IsAsciiLetter(function.Name[0]) ? 0 : 1).ThenBy(function => function.Name, StringComparer.Ordinal)];

    /// <summary>Gets the function names in the order of <c>mlr help list-functions</c>.</summary>
    public static IReadOnlyList<string> Names { get; } = [.. Functions.Select(function => function.Name)];

    /// <summary>Gets the class names in the order of <c>mlr help list-function-classes</c>.</summary>
    public static IReadOnlyList<string> ClassNames { get; } =
        [.. Functions.Select(function => ClassName(function.Class)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

    /// <summary>Gives the names in one class, in the order of <c>mlr help list-functions-in-class</c>.</summary>
    /// <param name="className">The class name, such as <c>math</c>.</param>
    /// <returns>The names; none when Miller has no such class.</returns>
    public static IEnumerable<string> NamesInClass(string className) =>
        Functions.Where(function => ClassName(function.Class) == className).Select(function => function.Name);

    /// <summary>Gives what <c>mlr help function</c> prints for one function.</summary>
    /// <param name="name">The function's name.</param>
    /// <param name="heading">Gives the name that heads a usage as it is written, with its colour if it has one.</param>
    /// <returns>The usage, or <see langword="null"/> when Miller has no such function.</returns>
    public static string? Usage(string name, Func<string, string> heading)
    {
        ArgumentNullException.ThrowIfNull(heading);
        return UsagesByName.TryGetValue(name, out string? usage) ? heading(name) + usage[name.Length..] : null;
    }

    /// <summary>Gives what <c>mlr help usage-functions</c> prints: every usage, with an empty line between two.</summary>
    /// <param name="heading">Gives the name that heads a usage as it is written, with its colour if it has one.</param>
    /// <returns>The usages.</returns>
    public static string AllUsages(Func<string, string> heading) => string.Join('\n', Names.Select(name => Usage(name, heading)));

    /// <summary>Gives what <c>mlr help usage-functions-by-class</c> prints: each class's name in capitals, then its usages.</summary>
    /// <param name="heading">Gives the name that heads a class or a usage as it is written, with its colour if it has one.</param>
    /// <returns>The usages.</returns>
    public static string AllUsagesByClass(Func<string, string> heading)
    {
        ArgumentNullException.ThrowIfNull(heading);
        StringBuilder text = new();
        foreach (string className in ClassNames)
        {
            text.Append('\n').Append(heading(className.ToUpperInvariant())).Append("\n\n").AppendJoin(string.Empty, NamesInClass(className).Select(name => Usage(name, heading)));
        }

        return text.ToString();
    }

    private static string ClassName(MillerFunctionClass functionClass) =>
        functionClass == MillerFunctionClass.HigherOrder ? "higher-order-functions" : functionClass.ToString().ToLowerInvariant();
}
