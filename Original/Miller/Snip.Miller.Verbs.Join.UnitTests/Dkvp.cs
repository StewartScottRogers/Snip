using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>Reads and writes the DKVP lines the tests' fixtures are written in, as mlr's default format does.</summary>
internal static class Dkvp
{
    internal static MillerMap Parse(string line)
    {
        MillerMap record = new();
        foreach (string pair in line.Split(','))
        {
            string[] nameAndValue = pair.Split('=', 2);
            record.Put(nameAndValue[0], MillerValue.InferFromText(nameAndValue[1]));
        }

        return record;
    }

    internal static string Show(MillerMap record) => string.Join(",", record.Select(field => field.Key + "=" + field.Value.OutputText));
}
