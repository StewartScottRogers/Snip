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
        "text" => new JqStringValue(JqValueText.ToText(value, Cancellation)),
        "json" => new JqStringValue(JqValueText.ToJson(value, Cancellation)),
        _ => catalogue.TryFind("format", 1, out Catalogue.IJqBuiltin? format)
            ? format.Invoke(value, [new JqStringValue(name)], Cancellation)
            : throw new JqError($"{name} is not a valid format"),
    };

    private JqMappedOutputs<JqValue[], JqValue> EvaluateString(JqStringNode node, JqValue input, JqScope scope)
    {
        IEnumerable<JqNode> interpolated = node.Parts.Where(part => part is not JqStringText);
        return new JqMappedOutputs<JqValue[], JqValue>(
            new JqCombinationOutputs([.. interpolated.Select(part => Generator(part, input, scope))]),
            values => Interpolate(node, values));
    }

    private JqStringValue Interpolate(JqStringNode node, JqValue[] values)
    {
        StringBuilder text = new();
        int next = 0;
        foreach (JqNode part in node.Parts)
        {
            text.Append(part is JqStringText literal ? literal.Value : ((JqStringValue)Format(node.Format, values[next++])).Value);
        }

        return new JqStringValue(text.ToString());
    }

    private JqGenerator<JqValue> EvaluateArray(JqArrayNode node, JqValue input, JqScope scope)
    {
        if (node.Content is null)
        {
            return new JqSingleOutput<JqValue>(new JqArrayValue([]));
        }

        List<JqValue> elements = [];
        return new JqDrainedOutputs<JqValue, JqValue>(
            Generate(node.Content, input, scope),
            elements.Add,
            () => new JqSingleOutput<JqValue>(new JqArrayValue(elements)));
    }

    private JqGenerator<JqValue> EvaluateObject(JqObjectNode node, JqValue input, JqScope scope)
    {
        return CompleteObject(node.Entries, 0, new KeyValuePair<string, JqValue>[node.Entries.Count], input, scope);
    }

    private static string ObjectKey(JqValue key)
    {
        return key is JqStringValue text ? text.Value : throw new JqError($"Cannot use {JqValueText.Describe(key)} as object key");
    }

    private JqGenerator<JqValue> EntryValues(JqObjectEntry entry, JqValue key, JqValue input, JqScope scope)
    {
        return entry.Value is JqNode value ? Generate(value, input, scope) : new JqSingleOutput<JqValue>(JqIndexing.Index(input, key, Cancellation));
    }

    // Gives an object for every combination of the entries from an index on, the first varying slowest; the members
    // before the index hold their current values, and each entry's outputs overwrite its own member.
    private JqGenerator<JqValue> CompleteObject(IReadOnlyList<JqObjectEntry> entries, int index, KeyValuePair<string, JqValue>[] members, JqValue input, JqScope scope)
    {
        if (index == entries.Count)
        {
            return new JqSingleOutput<JqValue>(new JqObjectValue([.. members]));
        }

        return new JqFlatMap<JqValue, JqValue>(Generate(entries[index].Key, input, scope), key =>
        {
            string name = ObjectKey(key);
            return new JqFlatMap<JqValue, JqValue>(EntryValues(entries[index], key, input, scope), member =>
            {
                members[index] = new(name, member);
                return CompleteObject(entries, index + 1, members, input, scope);
            });
        });
    }
}
