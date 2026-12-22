using System.Collections.Frozen;
using System.Reflection;
using System.Text;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Coverage;

/// <summary>
/// Every action name <c>--bind</c> accepts (the two name tables of Snip.Fzf.Options' <c>FzfBindingChecks</c>, read by
/// reflection) is run by a handler in <see cref="FzfActionRegistry.BuiltIn"/> or by <see cref="FzfActionDispatcher"/>
/// itself, or is listed in <see cref="Unsupported"/>. The internal names of fzf's default keymap, which
/// <c>--bind</c> cannot name, are not among them.
/// </summary>
[TestClass]
public sealed class ActionCoverageTests
{
    /// <summary>
    /// The accepted names snip does not run, each with its reason. ADR-0161 permits only <c>--listen</c>-only actions
    /// here, and fzf 0.76.0 has none, so the list is empty.
    /// </summary>
    private static readonly Dictionary<string, string> Unsupported = new(StringComparer.Ordinal);

    // A key name for the actions whose argument fzf reads as keys, a layout for change-preview-window, which reads layouts.
    private static readonly string[] SampleArguments = ["ctrl-a", "hidden"];

    [TestMethod]
    public async Task EveryAcceptedActionNameIsHandledOrListedAsUnsupported()
    {
        List<string> unhandled = await UnhandledAsync(AcceptedNames());

        string missing = string.Join(", ", unhandled.Where(name => !Unsupported.ContainsKey(name)));
        Assert.AreEqual(string.Empty, missing, "These fzf actions have no handler and are not listed as unsupported.");
    }

    [TestMethod]
    public async Task EveryUnsupportedEntryIsAnAcceptedNameWithoutAHandlerAndHasAReason()
    {
        List<string> unhandled = await UnhandledAsync(AcceptedNames());

        foreach ((string name, string reason) in Unsupported)
        {
            Assert.Contains(name, unhandled, $"'{name}' is not an accepted action without a handler.");
            Assert.IsFalse(string.IsNullOrWhiteSpace(reason), $"'{name}' has no reason.");
        }
    }

    [TestMethod]
    public async Task ANameNeitherRegisteredNorRunByTheDispatcherIsReportedAsUnhandled()
    {
        List<string> unhandled = await UnhandledAsync(["accept", "wait", "no-such-action"]);

        Assert.AreEqual("no-such-action", string.Join(", ", unhandled));
    }

    [TestMethod]
    public void TheNamesReadFromTheOptionsAreOnesBindAccepts()
    {
        List<string> names = AcceptedNames();

        Assert.Contains("abort", names);
        Assert.Contains("bg-transform-query", names);
        foreach (string name in names)
        {
            bool isPlain = FzfActionList.TryParse(name, new Rune('a'), out _);
            bool takesArgument = SampleArguments.Any(argument => FzfActionList.TryParse($"{name}({argument})", new Rune('a'), out _));
            Assert.IsTrue(isPlain || takesArgument, $"--bind does not accept '{name}'.");
        }
    }

    /// <summary>The union of <c>FzfBindingChecks</c>' plain and argument-taking action names, sorted.</summary>
    private static List<string> AcceptedNames()
    {
        Type checks = typeof(FzfActionList).Assembly.GetType("Snip.Fzf.Options.FzfBindingChecks", throwOnError: true)!;
        return [.. NamesIn(checks, "PlainActions").Union(NamesIn(checks, "ArgumentActions")).Order(StringComparer.Ordinal)];
    }

    private static FrozenSet<string> NamesIn(Type checks, string field) =>
        (FrozenSet<string>)checks.GetField(field, BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;

    private static async Task<List<string>> UnhandledAsync(IEnumerable<string> names)
    {
        FzfActionRegistry registry = FzfActionRegistry.BuiltIn();
        List<string> unhandled = [];
        foreach (string name in names)
        {
            if (!registry.TryGet(name, out _) && !await IsRunByTheDispatcherAsync(name))
            {
                unhandled.Add(name);
            }
        }

        return unhandled;
    }

    /// <summary>Asks a dispatcher with no handlers to run <paramref name="name"/>: it throws unless it runs the action itself.</summary>
    private static async Task<bool> IsRunByTheDispatcherAsync(string name)
    {
        FzfActionContext context = new();
        context.Provide<IFzfDispatchState>(new FakeDispatchState());
        FzfActionDispatcher dispatcher = new(KeymapFixture.Build(), new FzfActionRegistry(), context);
        try
        {
            await dispatcher.RunAsync([new FzfBoundAction(name, null, FzfActionArgumentForm.None)], CancellationToken.None);
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
