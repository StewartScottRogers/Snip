using System.Reflection;
using System.Runtime.CompilerServices;

namespace Snip.Composition.SideEffectAudit;

/// <summary>
/// Finds the side effects that a run can reach without <c>SideEffectGate</c> having allowed it, through every method of the
/// assemblies. A method that asks the gate covers what it calls after the answer, in other methods too; a method that does not ask is
/// covered only when each place that names it is. An object covers its instance methods when it is only ever made after an answer.
/// </summary>
internal sealed class UngatedSideEffectFinder
{
    private const string Gate = "Snip.SideEffects.SideEffectGate";
    private const string Command = "Snip.Command.Abstractions.ISnipCommand"; // the hosts, which are not searched, run what implements it
    private const BindingFlags AnyInstanceMethod = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    private static readonly string[] ReferenceAssemblies = ["System.Runtime", "System.Collections", "System.Linq", "System.Text.RegularExpressions"];

    private readonly List<ProgramMethod> methods;
    private readonly ILookup<string, ProgramMethod> methodsByKey;
    private readonly ILookup<string, ProgramMethod> methodsByType;
    private readonly Dictionary<string, ProgramType> types = [];
    private readonly HashSet<string> constructedTypes;
    private readonly Dictionary<string, List<ProgramMethod>> implementationsByKey = [];
    private readonly Dictionary<string, HashSet<string>?> outsideNames = [];
    private readonly HashSet<ProgramMethod> implementingOutside = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<string, GateAnswer> answers = [];
    private readonly Dictionary<string, HashSet<int>> decidingParameters = [];
    private readonly Dictionary<ProgramMethod, GateFlowResult> flows = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<string> openTypes = [];
    private readonly Dictionary<Entry, Entry?> entered = [];
    private readonly HashSet<ProgramMethod> enteredMethods = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<ProgramMethod, List<(Entry Entry, Entry? From)>> waiting = new(ReferenceEqualityComparer.Instance);
    private readonly Queue<Entry> pending = [];

    private UngatedSideEffectFinder(IReadOnlyList<ProgramAssembly> assemblies)
    {
        methods = WithNativeNames([.. assemblies.SelectMany(assembly => assembly.Methods)]);
        methodsByKey = methods.ToLookup(method => method.Called.Key);
        methodsByType = methods.ToLookup(method => method.Called.Type);
        foreach (ProgramType type in assemblies.SelectMany(assembly => assembly.Types))
        {
            types[type.Name] = type;
        }

        constructedTypes = [.. methods.SelectMany(method => method.Sites).Where(site => site.IsConstruction).SelectMany(site => WithParents(site.Method.Type))];
        LinkImplementations(assemblies);
    }

    /// <summary>Searches assemblies.</summary>
    /// <param name="assemblies">All the assemblies whose methods call each other.</param>
    /// <returns>Each side effect once per place, in the order of the sources.</returns>
    public static List<UngatedSideEffect> Find(IReadOnlyList<ProgramAssembly> assemblies) => new UngatedSideEffectFinder(assemblies).Find();

    private List<UngatedSideEffect> Find()
    {
        FollowMethodsThatAsk();
        HashSet<string> named = [.. methods.SelectMany(method => method.Sites).SelectMany(TargetsOf).Select(method => method.Called.Key)];
        foreach (ProgramMethod method in methods.Where(method => !named.Contains(method.Called.Key) || IsCalledFromOutside(method)))
        {
            Enter(new Entry(method, []), null);
        }

        Spread();

        // What nothing reaches, such as two methods that only call each other, is taken for reached.
        HashSet<ProgramMethod> covered = FindCovered();
        foreach (ProgramMethod method in methods.Where(method => !enteredMethods.Contains(method) && !covered.Contains(method)))
        {
            Open(method.Called.Type);
            Enter(new Entry(method, []), null);
        }

        Spread();
        return [.. entered.Keys.SelectMany(SideEffectsOf).DistinctBy(found => (found.Source, found.Method, found.Call)).OrderBy(found => found.Source, StringComparer.Ordinal).ThenBy(found => found.Call, StringComparer.Ordinal)];
    }

    // A P/Invoke that another assembly declares looks like any other call until its declaration is found.
    private static List<ProgramMethod> WithNativeNames(List<ProgramMethod> methods)
    {
        Dictionary<string, string> functions = [];
        foreach (CalledMethod native in methods.Select(method => method.Called).Where(called => called.EntryPoint is not null))
        {
            functions[native.Key] = native.EntryPoint!;
        }

        return [.. methods.Select(method => method with
        {
            Sites = [.. method.Sites.Select(site => functions.TryGetValue(site.Method.Key, out string? function) ? site with { Method = site.Method with { EntryPoint = function } } : site)],
        })];
    }

    // A method that asks tells its caller something, and one whose parameter decides whether a call only reads needs to know what each
    // caller gives it, so the callers are followed too, until nothing new is found.
    private void FollowMethodsThatAsk()
    {
        ILookup<ProgramMethod, ProgramMethod> callers = methods.SelectMany(method => method.Sites.SelectMany(TargetsOf).Distinct().Select(target => (target, method)))
            .ToLookup(pair => pair.target, pair => pair.method, ReferenceEqualityComparer.Instance as IEqualityComparer<ProgramMethod>);
        Queue<ProgramMethod> toFollow = new(methods.Where(method => method.Sites.Any(site => site.Method.Type == Gate || SideEffectCatalogue.IsSideEffect(site.Method, []))));
        while (toFollow.TryDequeue(out ProgramMethod? method))
        {
            IlValue[] parameters = [.. method.Called.Parameters.Select((_, place) => new IlValue(IlValueKind.Parameter, place))];
            GateFlowResult flow = GateFlow.Follow(method, AnswerOf, parameters);
            flows[method] = flow;
            if (LearnAnswer(method, flow) | LearnDecidingParameters(method, flow))
            {
                foreach (ProgramMethod caller in callers[method].Distinct())
                {
                    toFollow.Enqueue(caller);
                }
            }
        }
    }

    private bool LearnAnswer(ProgramMethod method, GateFlowResult flow)
    {
        string key = method.Called.Key;
        bool isTold = method.Sites.Any(site => AnswerOf(site.Method) != GateAnswer.None) && !method.IsVirtual && method.Called.Type != Gate && methodsByKey[key].Count() == 1
            && flow.Answer != answers.GetValueOrDefault(key);
        if (isTold)
        {
            answers[key] = flow.Answer;
        }

        return isTold;
    }

    private bool LearnDecidingParameters(ProgramMethod method, GateFlowResult flow)
    {
        HashSet<int> deciding = decidingParameters.TryGetValue(method.Called.Key, out HashSet<int>? known) ? known : [];
        int before = deciding.Count;
        foreach (CallSite site in method.Sites.Where(site => flow.Arguments.ContainsKey(site.Offset)))
        {
            int[] places = [.. TargetsOf(site).SelectMany(target => decidingParameters.GetValueOrDefault(target.Called.Key, [])).Distinct()];
            foreach (IlValue[] arguments in flow.Arguments[site.Offset].Where(arguments => arguments.Length > 0))
            {
                IEnumerable<IlValue> used = SideEffectCatalogue.IsSideEffect(site.Method, arguments) ? arguments : places.Select(place => arguments[place]);
                deciding.UnionWith(used.Where(value => value.Kind == IlValueKind.Parameter).Select(value => (int)value.Number));
            }
        }

        decidingParameters[method.Called.Key] = deciding;
        return deciding.Count > before;
    }

    private GateAnswer AnswerOf(CalledMethod method) => method.Type != Gate ? answers.GetValueOrDefault(method.Key) : method.Name switch
    {
        "ThrowIfFileWriteRefused" or "ThrowIfProgramRefused" or "ThrowIfTerminalRefused" => GateAnswer.Throws,
        "FindFileWriteRefusal" or "FindProgramRefusal" => GateAnswer.NotNullWhenRefused,
        "get_IsRefusing" => GateAnswer.TrueWhenRefused,
        _ => GateAnswer.None,
    };

    // What a method that decides nothing by its parameters is given makes no difference, so it is entered once.
    private Entry EntryFor(ProgramMethod method, IReadOnlyList<IlValue> arguments)
    {
        HashSet<int> deciding = decidingParameters.GetValueOrDefault(method.Called.Key, []);
        return new Entry(method, [.. deciding.Order().Where(place => place < arguments.Count && arguments[place].Kind == IlValueKind.Constant).Select(place => (place, arguments[place].Number))]);
    }

    private void Enter(Entry entry, Entry? from)
    {
        ProgramMethod method = entry.Method;
        bool needsObject = !method.IsStatic && method.Called.Name != ".ctor" && types[method.Called.Type].IsClass;
        if (needsObject && constructedTypes.Contains(method.Called.Type) && !openTypes.Contains(method.Called.Type))
        {
            if (!waiting.TryGetValue(method, out List<(Entry Entry, Entry? From)>? entries))
            {
                waiting.Add(method, entries = []);
            }

            entries.Add((entry, from));
        }
        else if (entered.TryAdd(entry, from))
        {
            _ = enteredMethods.Add(method);
            pending.Enqueue(entry);
        }
    }

    private void Spread()
    {
        while (pending.TryDequeue(out Entry? entry))
        {
            GateFlowResult? flow = FlowOf(entry);
            foreach (CallSite site in entry.Method.Sites.Where(site => flow is null || flow.Unasked.Contains(site.Offset)))
            {
                if (site.IsConstruction)
                {
                    Open(site.Method.Type);
                }

                List<IlValue[]> given = flow?.Arguments.GetValueOrDefault(site.Offset) ?? [[]];
                foreach (Entry target in TargetsOf(site).SelectMany(target => given.Select(arguments => EntryFor(target, arguments))))
                {
                    Enter(target, entry);
                }
            }
        }
    }

    // Followed again with the constants its caller gives, when it was given any.
    private GateFlowResult? FlowOf(Entry entry)
    {
        if (entry.Given.Length == 0)
        {
            return flows.GetValueOrDefault(entry.Method);
        }

        IlValue[] arguments = new IlValue[entry.Method.Called.Parameters.Length];
        foreach ((int place, long number) in entry.Given)
        {
            arguments[place] = new IlValue(IlValueKind.Constant, number);
        }

        return GateFlow.Follow(entry.Method, AnswerOf, arguments);
    }

    // An object of the type can exist before the gate was asked, so what waited for one can run.
    private void Open(string type)
    {
        foreach (string opened in WithParents(type).Where(openTypes.Add))
        {
            foreach (ProgramMethod method in methodsByType[opened])
            {
                if (waiting.Remove(method, out List<(Entry Entry, Entry? From)>? entries))
                {
                    entries.ForEach(held => Enter(held.Entry, held.From));
                }
            }
        }
    }

    // The methods that something entered reaches by any way, asked or not.
    private HashSet<ProgramMethod> FindCovered()
    {
        HashSet<ProgramMethod> covered = new(enteredMethods, ReferenceEqualityComparer.Instance);
        Queue<ProgramMethod> toRead = new(covered);
        while (toRead.TryDequeue(out ProgramMethod? method))
        {
            foreach (ProgramMethod target in method.Sites.SelectMany(site => TargetsOf(site).Concat(site.IsConstruction ? WaitingFor(site.Method.Type) : [])))
            {
                if (covered.Add(target))
                {
                    toRead.Enqueue(target);
                }
            }
        }

        return covered;
    }

    private IEnumerable<ProgramMethod> WaitingFor(string type) => WithParents(type).SelectMany(made => methodsByType[made]).Where(waiting.ContainsKey);

    private IEnumerable<ProgramMethod> TargetsOf(CallSite site)
    {
        IEnumerable<ProgramMethod> targets = methodsByKey[site.Method.Key].Concat(implementationsByKey.GetValueOrDefault(site.Method.Key, []));
        return site.Method.StateMachine is string machine ? targets.Concat(methodsByType[machine].Where(method => method.Called.Name == "MoveNext")) : targets;
    }

    // The runtime runs a static constructor and a finalizer; .NET's own code calls what implements one of its types, except a state
    // machine's MoveNext, which is followed from where the machine is started.
    private bool IsCalledFromOutside(ProgramMethod method) =>
        method.Called.Name is ".cctor" or "Finalize" || (method.IsVirtual && WithParents(method.Called.Type).Contains(Command))
        || (implementingOutside.Contains(method) && !(method.Called.Name == "MoveNext" && method.Called.Type.Contains(">d", StringComparison.Ordinal)));

    private void LinkImplementations(IReadOnlyList<ProgramAssembly> assemblies)
    {
        foreach ((CalledMethod declared, string implementation) in assemblies.SelectMany(assembly => assembly.ExplicitImplementations))
        {
            foreach (ProgramMethod method in methodsByKey[implementation])
            {
                Link(declared.Key, types.ContainsKey(declared.Type), method);
            }
        }

        foreach (ProgramType type in types.Values)
        {
            string[] ancestors = [.. WithParents(type.Name).Skip(1)];
            string[] outside = [.. ancestors.Where(ancestor => ancestor.Length > 0 && !types.ContainsKey(ancestor))];

            // An interface can be implemented by a method the type inherits, which need not be virtual in the source.
            string[] inherited = [.. ancestors.Where(ancestor => types.TryGetValue(ancestor, out ProgramType? parent) && parent.IsClass)];
            ProgramMethod[] candidates = [.. inherited.Prepend(type.Name).SelectMany(name => methodsByType[name]).Where(method => method.IsVirtual)];
            foreach (ProgramMethod declared in ancestors.SelectMany(ancestor => methodsByType[ancestor]).Where(method => method.IsVirtual))
            {
                foreach (ProgramMethod method in candidates.Where(method => method != declared && CanImplement(method.Called, declared.Called)))
                {
                    Link(declared.Called.Key, true, method);
                }
            }

            implementingOutside.UnionWith(candidates.Where(method => outside.Any(ancestor => DeclaresOutside(ancestor, method.Called.Name))));
        }
    }

    // Whether .NET can call a method of this name through one of its own types; for a type that is not found it can.
    private bool DeclaresOutside(string type, string name)
    {
        if (!outsideNames.TryGetValue(type, out HashSet<string>? names))
        {
            Type? found = ReferenceAssemblies.Select(assembly => Type.GetType($"{type.Replace('/', '+')}, {assembly}")).FirstOrDefault(candidate => candidate is not null);
            names = found is null ? null : [.. found.GetInterfaces().Prepend(found).SelectMany(declaring => declaring.GetMethods(AnyInstanceMethod)).Select(method => method.Name)];
            outsideNames.Add(type, names);
        }

        return names is null || names.Contains(name);
    }

    private void Link(string declared, bool isInside, ProgramMethod implementation)
    {
        if (!isInside)
        {
            _ = implementingOutside.Add(implementation);
            return;
        }

        if (!implementationsByKey.TryGetValue(declared, out List<ProgramMethod>? implementations))
        {
            implementationsByKey.Add(declared, implementations = []);
        }

        if (!implementations.Contains(implementation))
        {
            implementations.Add(implementation);
        }
    }

    // A type argument stands where the declaration has its parameter, so only the number of parameters is compared: too many links
    // can only find too much, as each one is a way in.
    private static bool CanImplement(CalledMethod method, CalledMethod declared) => method.Name == declared.Name && method.Parameters.Length == declared.Parameters.Length;

    private List<string> WithParents(string type)
    {
        List<string> found = [type];
        for (int index = 0; index < found.Count; index++)
        {
            if (types.TryGetValue(found[index], out ProgramType? known))
            {
                found.AddRange(known.Parents.Except(found));
            }
        }

        return found;
    }

    private IEnumerable<UngatedSideEffect> SideEffectsOf(Entry entry)
    {
        ProgramMethod method = entry.Method;
        GateFlowResult? flow = FlowOf(entry);
        return method.Sites
            .Where(site => flow is null ? SideEffectCatalogue.IsSideEffect(site.Method, []) : flow.UnaskedSideEffects.Contains(site.Offset))
            .Select(site => new UngatedSideEffect(method.SourceName, site.Method.Display, method.Assembly.FindSource(method.Handle, site.Offset), RouteTo(entry)));
    }

    private string RouteTo(Entry entry)
    {
        List<string> route = [];
        for (Entry? from = entered[entry]; from is not null && route.Count < 5; from = entered[from])
        {
            string name = from.Method.SourceName;
            if (name != entry.Method.SourceName && !route.Contains(name))
            {
                route.Add(name);
            }
        }

        return string.Join(" <- ", route);
    }

    /// <summary>A method that a run reaches without an answer of the gate, with the constants that decide what it does.</summary>
    private sealed class Entry(ProgramMethod method, (int Place, long Number)[] given) : IEquatable<Entry>
    {
        public ProgramMethod Method => method;

        public (int Place, long Number)[] Given => given;

        public bool Equals(Entry? other) => other is not null && ReferenceEquals(Method, other.Method) && Given.AsSpan().SequenceEqual(other.Given);

        public override bool Equals(object? obj) => Equals(obj as Entry);

        public override int GetHashCode() => given.Aggregate(RuntimeHelpers.GetHashCode(method), HashCode.Combine);
    }
}
