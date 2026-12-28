using System.Text;

namespace Snip.Csvkit.Agatesql.Dialects.Mssql;

/// <summary>
/// Ports <c>_schema_elements</c>' walk over a schema (<c>dialects/mssql/base.py</c> lines 3040-3064): the schema split
/// at each dot outside brackets. Brackets are dropped, except that a part before the last one that had an opening
/// bracket gets a pair back.
/// </summary>
internal sealed class MssqlSchemaSplitter
{
    private readonly List<string> _parts = [];
    private readonly StringBuilder _symbol = new();
    private bool _insideBrackets;
    private bool _hadBrackets;

    /// <summary>Splits a schema into its parts.</summary>
    /// <param name="schema">The schema name.</param>
    /// <returns>The parts, the last of which is the owner; none for a schema with nothing but brackets.</returns>
    public static List<string> Split(string schema)
    {
        MssqlSchemaSplitter splitter = new();
        foreach (char character in schema)
        {
            splitter.Read(character);
        }

        if (splitter._symbol.Length > 0)
        {
            splitter._parts.Add(splitter._symbol.ToString());
        }

        return splitter._parts;
    }

    private void Read(char character)
    {
        switch (character)
        {
            case '[':
                _insideBrackets = true;
                _hadBrackets = true;
                break;
            case ']':
                _insideBrackets = false;
                break;
            case '.' when !_insideBrackets:
                EndPart();
                break;
            default:
                _symbol.Append(character);
                break;
        }
    }

    private void EndPart()
    {
        string part = _symbol.ToString();
        _parts.Add(_hadBrackets ? $"[{part}]" : part);
        _symbol.Clear();
        _hadBrackets = false;
    }
}
