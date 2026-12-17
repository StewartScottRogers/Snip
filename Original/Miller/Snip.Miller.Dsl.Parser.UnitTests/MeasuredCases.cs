using System.Reflection;

namespace Snip.Miller.Dsl.Parser;

/// <summary>
/// Reads the cases measured from mlr 6.24.0 (embedded fixtures): each case is a line
/// <c>### program</c> followed by what mlr printed for it.
/// </summary>
internal static class MeasuredCases
{
    public static IEnumerable<object[]> Read(string resourceName)
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)!;
        using StreamReader reader = new(stream);
        string[] lines = reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        string? program = null;
        List<string> expected = [];
        foreach (string line in lines)
        {
            if (line.StartsWith("### ", StringComparison.Ordinal))
            {
                if (program is not null)
                {
                    yield return [program, string.Join("\n", expected)];
                }

                program = line[4..];
                expected = [];
            }
            else if (line.Length > 0)
            {
                expected.Add(line);
            }
        }

        yield return [program!, string.Join("\n", expected)];
    }
}
