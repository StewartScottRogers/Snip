using Snip.Jq.Parser;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Compile-time name resolution: finds every call to a function, every variable and every <c>break</c> label not in
/// sight where it is written, and reports each as jq-1.8.2 does, in program order.
/// </summary>
internal sealed class JqResolver
{
    private static readonly Dictionary<Type, Action<JqResolver, JqNode, JqNames>> Resolvers = new()
    {
        [typeof(JqString)] = (resolver, node, names) => resolver.ResolveAll(((JqString)node).Parts, names),
        [typeof(JqArray)] = (resolver, node, names) => resolver.ResolveOptional(((JqArray)node).Content, names),
        [typeof(JqObject)] = (resolver, node, names) => resolver.ResolveObject((JqObject)node, names),
        [typeof(JqVariable)] = (resolver, node, names) => resolver.CheckVariable((JqVariable)node, names),
        [typeof(JqIndex)] = (resolver, node, names) => resolver.ResolveAll([((JqIndex)node).Target, ((JqIndex)node).Key], names),
        [typeof(JqSlice)] = (resolver, node, names) => resolver.ResolveSlice((JqSlice)node, names),
        [typeof(JqIterate)] = (resolver, node, names) => resolver.Resolve(((JqIterate)node).Target, names),
        [typeof(JqPipe)] = (resolver, node, names) => resolver.ResolveAll([((JqPipe)node).Left, ((JqPipe)node).Right], names),
        [typeof(JqComma)] = (resolver, node, names) => resolver.ResolveAll([((JqComma)node).Left, ((JqComma)node).Right], names),
        [typeof(JqBinary)] = (resolver, node, names) => resolver.ResolveAll([((JqBinary)node).Left, ((JqBinary)node).Right], names),
        [typeof(JqAssignment)] = (resolver, node, names) => resolver.ResolveAll([((JqAssignment)node).Target, ((JqAssignment)node).Value], names),
        [typeof(JqNegate)] = (resolver, node, names) => resolver.Resolve(((JqNegate)node).Operand, names),
        [typeof(JqIf)] = (resolver, node, names) => resolver.ResolveIf((JqIf)node, names),
        [typeof(JqTry)] = (resolver, node, names) => resolver.ResolveTry((JqTry)node, names),
        [typeof(JqLabel)] = (resolver, node, names) => resolver.Resolve(((JqLabel)node).Body, names.With("*label-" + ((JqLabel)node).Name)),
        [typeof(JqBreak)] = (resolver, node, names) => resolver.CheckBreak((JqBreak)node, names),
        [typeof(JqBind)] = (resolver, node, names) => resolver.ResolveBind((JqBind)node, names),
        [typeof(JqReduce)] = (resolver, node, names) => resolver.ResolveReduce((JqReduce)node, names),
        [typeof(JqForeach)] = (resolver, node, names) => resolver.ResolveForeach((JqForeach)node, names),
        [typeof(JqFunctionScope)] = (resolver, node, names) => resolver.Resolve(((JqFunctionScope)node).Body, resolver.ResolveDefinition(((JqFunctionScope)node).Definition, names)),
        [typeof(JqCall)] = (resolver, node, names) => resolver.ResolveCall((JqCall)node, names),
    };

    private readonly List<JqSyntaxError> errors = [];
    private readonly HashSet<string> calls = new(StringComparer.Ordinal);
    private readonly Func<string, int, bool> isBuiltin;
    private readonly IReadOnlyCollection<string> globalVariables;

    /// <summary>
    /// Initializes a new instance of the <see cref="JqResolver"/> class.
    /// </summary>
    /// <param name="isBuiltin">Whether a name and arity is a function the engine or the catalogue provides.</param>
    /// <param name="globalVariables">The global variables the host binds, by name without the <c>$</c>.</param>
    public JqResolver(Func<string, int, bool> isBuiltin, IReadOnlyCollection<string> globalVariables)
    {
        this.isBuiltin = isBuiltin;
        this.globalVariables = globalVariables;
    }

    /// <summary>Gets the errors found so far, in program order.</summary>
    public IReadOnlyList<JqSyntaxError> Errors => errors;

    /// <summary>
    /// Gets the <c>name/arity</c> of every function called so far, in sight or not: how module linking finds which
    /// imported definitions a program reaches (jq reports a library definition's errors only when it is reached).
    /// </summary>
    public IReadOnlyCollection<string> Calls => calls;

    /// <summary>Resolves a function definition and gets the names in sight after it.</summary>
    public JqNames ResolveDefinition(JqFunctionDefinition definition, JqNames names)
    {
        JqNames defined = names.With($"{definition.Name}/{definition.Parameters.Count}");
        JqNames inside = definition.Parameters.Aggregate(defined, (inner, parameter) =>
            parameter.IsValue ? inner.With(parameter.Name + "/0").With("$" + parameter.Name) : inner.With(parameter.Name + "/0"));
        Resolve(definition.Body, inside);
        return defined;
    }

    /// <summary>Resolves a node and everything in it.</summary>
    public void Resolve(JqNode node, JqNames names)
    {
        if (Resolvers.TryGetValue(node.GetType(), out Action<JqResolver, JqNode, JqNames>? resolve))
        {
            resolve(this, node, names);
        }
    }

    private static JqNames WithPatternVariables(IReadOnlyList<JqPattern> patterns, JqNames names)
    {
        return patterns.SelectMany(JqPatterns.Variables).Aggregate(names, (inner, variable) => inner.With("$" + variable));
    }

    private void ResolveOptional(JqNode? node, JqNames names)
    {
        if (node is not null)
        {
            Resolve(node, names);
        }
    }

    private void ResolveAll(IEnumerable<JqNode?> nodes, JqNames names)
    {
        foreach (JqNode? node in nodes)
        {
            ResolveOptional(node, names);
        }
    }

    private void ResolveObject(JqObject node, JqNames names)
    {
        ResolveAll(node.Entries.SelectMany(entry => new[] { entry.Key, entry.Value }), names);
    }

    private void ResolveSlice(JqSlice node, JqNames names) => ResolveAll([node.Target, node.From, node.To], names);

    private void ResolveIf(JqIf node, JqNames names) => ResolveAll([node.Condition, node.Then, node.Else], names);

    private void ResolveTry(JqTry node, JqNames names) => ResolveAll([node.Body, node.Handler], names);

    private void ResolvePatterns(IReadOnlyList<JqPattern> patterns, JqNames names)
    {
        IEnumerable<JqObjectPatternEntry> entries = patterns.SelectMany(ObjectEntries);
        ResolveAll(entries.Select(entry => entry.Key), names);
    }

    private static IEnumerable<JqObjectPatternEntry> ObjectEntries(JqPattern pattern)
    {
        IEnumerable<JqPattern> elements = (pattern as JqArrayPattern)?.Elements ?? [];
        return elements.SelectMany(ObjectEntries).Concat(MemberEntries(pattern));
    }

    private static IEnumerable<JqObjectPatternEntry> MemberEntries(JqPattern pattern)
    {
        foreach (JqObjectPatternEntry entry in (pattern as JqObjectPattern)?.Entries ?? [])
        {
            yield return entry;
            foreach (JqObjectPatternEntry nested in entry.Value is null ? [] : ObjectEntries(entry.Value))
            {
                yield return nested;
            }
        }
    }

    private void ResolveBind(JqBind node, JqNames names)
    {
        Resolve(node.Source, names);
        JqNames bound = WithPatternVariables(node.Patterns, names);
        ResolvePatterns(node.Patterns, bound);
        Resolve(node.Body, bound);
    }

    private void ResolveReduce(JqReduce node, JqNames names)
    {
        ResolveAll([node.Source, node.Initial], names);
        JqNames bound = WithPatternVariables(node.Patterns, names);
        ResolvePatterns(node.Patterns, bound);
        Resolve(node.Update, bound);
    }

    private void ResolveForeach(JqForeach node, JqNames names)
    {
        ResolveAll([node.Source, node.Initial], names);
        JqNames bound = WithPatternVariables(node.Patterns, names);
        ResolvePatterns(node.Patterns, bound);
        ResolveAll([node.Update, node.Extract], bound);
    }

    private void CheckVariable(JqVariable node, JqNames names)
    {
        if (!names.Contains("$" + node.Name) && node.Name != "ENV" && !globalVariables.Contains(node.Name))
        {
            errors.Add(new JqSyntaxError($"${node.Name} is not defined", node.Start, node.End));
        }
    }

    private void CheckBreak(JqBreak node, JqNames names)
    {
        if (!names.Contains("*label-" + node.Label))
        {
            errors.Add(new JqSyntaxError($"$*label-{node.Label} is not defined", node.Start, node.End));
        }
    }

    private void ResolveCall(JqCall node, JqNames names)
    {
        string signature = $"{node.Name}/{node.Arguments.Count}";
        calls.Add(signature);
        if (!names.Contains(signature) && !isBuiltin(node.Name, node.Arguments.Count))
        {
            errors.Add(new JqSyntaxError($"{signature} is not defined", node.Start, node.Start + node.Name.Length));
        }

        ResolveAll(node.Arguments, names);
    }
}
