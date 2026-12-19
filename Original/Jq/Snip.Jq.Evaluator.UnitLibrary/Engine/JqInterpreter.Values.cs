using System.Text;
using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;
using JqArrayNode = Snip.Jq.Parser.Syntax.JqArray;
using JqArrayValue = Snip.Jq.Json.Values.JqArray;
using JqObjectNode = Snip.Jq.Parser.Syntax.JqObject;
using JqObjectValue = Snip.Jq.Json.Values.JqObject;
using JqStringNode = Snip.Jq.Parser.Syntax.JqString;
using JqStringValue = Snip.Jq.Json.Values.JqString;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// The nodes that build values: constants, strings and formats, arrays, objects, <c>$__loc__</c> and variables.
/// </summary>
internal sealed partial class JqInterpreter
{
    private static JqValue ConstantValue(JqConstant node) => node.Kind switch
    {
        JqConstantKind.True => JqValue.True,
        JqConstantKind.False => JqValue.False,
        JqConstantKind.Null => JqValue.Null,
        _ => NumberLiteral(node.Text),
    };

    private static JqNumber NumberLiteral(string text)
    {
        JqNumber.TryParseLiteral(Encoding.UTF8.GetBytes(text), out JqNumber? number);
        return number!;
    }

    private static JqObjectValue LocationValue(JqLocation node)
    {
        return new JqObjectValue([new("file", new JqStringValue("<top-level>")), new("line", new JqNumber(node.Line))]);
    }

    private JqValue VariableValue(JqVariable node, JqScope scope)
    {
        if (scope.TryFindVariable(node.Name, out JqValue? value))
        {
            return value;
        }

        return node.Name == "ENV" ? context.Environment : context.Variables[node.Name];
    }

    private JqValue Format(string name, JqValue value) => name switch
    {
        "text" => new JqStringValue(JqValueText.ToText(value)),
        "json" => new JqStringValue(JqValueText.ToJson(value)),
        _ => catalogue.TryFind("format", 1, out Catalogue.IJqBuiltin? format)
            ? format.Invoke(value, [new JqStringValue(name)])
            : throw new JqError($"{name} is not a valid format"),
    };

    private IEnumerable<JqValue> EvaluateString(JqStringNode node, JqValue input, JqScope scope)
    {
        JqNode[] interpolated = [.. node.Parts.Where(part => part is not JqStringText)];
        foreach (JqValue[] values in JqDriver<JqValue[]>.Outputs(new JqCombinationOutputs([.. interpolated.Select(part => Generator(part, input, scope))])))
        {
            StringBuilder text = new();
            int next = 0;
            foreach (JqNode part in node.Parts)
            {
                text.Append(part is JqStringText literal ? literal.Value : ((JqStringValue)Format(node.Format, values[next++])).Value);
            }

            yield return new JqStringValue(text.ToString());
        }
    }

    private JqArrayValue EvaluateArray(JqArrayNode node, JqValue input, JqScope scope)
    {
        IEnumerable<JqValue> elements = node.Content is null ? [] : Evaluate(node.Content, input, scope);
        return new JqArrayValue(elements);
    }

    private IEnumerable<JqValue> EvaluateObject(JqObjectNode node, JqValue input, JqScope scope)
    {
        return ObjectMembers(node.Entries, 0, input, scope).Select(members => new JqObjectValue(members));
    }

    private static string ObjectKey(JqValue key)
    {
        return key is JqStringValue text ? text.Value : throw new JqError($"Cannot use {JqValueText.Describe(key)} as object key");
    }

    private IEnumerable<JqValue> EntryValues(JqObjectEntry entry, JqValue key, JqValue input, JqScope scope)
    {
        return entry.Value is JqNode value ? Evaluate(value, input, scope) : [JqIndexing.Index(input, key)];
    }

    private IEnumerable<List<KeyValuePair<string, JqValue>>> ObjectMembers(IReadOnlyList<JqObjectEntry> entries, int index, JqValue input, JqScope scope)
    {
        if (index == entries.Count)
        {
            yield return [];
            yield break;
        }

        foreach (JqValue key in Evaluate(entries[index].Key, input, scope))
        {
            string name = ObjectKey(key);
            foreach (JqValue member in EntryValues(entries[index], key, input, scope))
            {
                foreach (List<KeyValuePair<string, JqValue>> rest in ObjectMembers(entries, index + 1, input, scope))
                {
                    rest.Insert(0, new(name, member));
                    yield return rest;
                }
            }
        }
    }
}
