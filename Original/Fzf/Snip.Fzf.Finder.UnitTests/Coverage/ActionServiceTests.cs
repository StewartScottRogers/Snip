using System.Collections.Frozen;
using System.Reflection;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Finder.Signals;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Coverage;

/// <summary>
/// Every service an action asks for is provided by the finder as <c>snip fuzzy</c> runs it, on Windows and off it: one that is
/// missing ends the finder with an exception. That every action has a handler is <c>ActionCoverageTests</c>' in Snip.Fzf.Actions.
/// </summary>
[TestClass]
public sealed class ActionServiceTests
{
    private const BindingFlags AnyMember = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
    private const byte Call = 0x28;
    private const byte CallVirtual = 0x6F;

    private static readonly MethodInfo Get = typeof(FzfActionContext).GetMethod(nameof(FzfActionContext.Get))!;

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void EveryServiceTheCodeAsksFor_IsProvided(bool isWindows)
    {
        using FzfFinderSession session = new(RequestOf(isWindows, [], [.. OwnParts()]));

        string[] missing = [.. AskedServices().Where(service => !IsProvided(session.Services, service)).Select(service => service.Name)];

        Assert.AreEqual(string.Empty, string.Join(", ", missing));
    }

    [TestMethod]
    public void TheServicesReadFromTheCode_AreThoseItAsksFor()
    {
        FrozenSet<string> names = AskedServices().Select(service => service.Name).ToFrozenSet();

        // One each from an ordinary method, an asynchronous one, the finder's own code and a generic base class.
        Assert.Contains("IFzfExitRequests", names);
        Assert.Contains("IFzfSuspension", names);
        Assert.Contains("FzfPlaceholderExpander", names);
        Assert.Contains("IFzfDisplaySettings", names);
        Assert.IsFalse(IsProvided(new FzfActionContext(), typeof(IFzfProcessRunner)));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task EveryActionBindAccepts_RunsInTheFinder(bool isWindows)
    {
        List<string> failures = [];
        foreach (string action in AcceptedActions())
        {
            Exception? failure = await RunAsync(action, isWindows);
            if (failure is not null)
            {
                failures.Add($"{action}: {failure.Message}");
            }
        }

        Assert.AreEqual(string.Empty, string.Join(Environment.NewLine, failures));
    }

    /// <summary>Presses a key bound to the action, then one a part sees, and interrupts the finder if the action has not ended it.</summary>
    private static async Task<Exception?> RunAsync(string action, bool isWindows)
    {
        TaskCompletionSource ran = new(TaskCreationOptions.RunContinuationsAsynchronously);
        RecordingPart after = new()
        {
            OnF5 = _ =>
            {
                ran.SetResult();
                return ValueTask.CompletedTask;
            },
        };
        using CancellationTokenSource interrupt = new();
        FzfFinderRequest request = RequestOf(isWindows, ["--multi", "--preview=show", "--bind=ctrl-t:" + action], [.. OwnParts(), after]);
        ((ObservedTerminal)request.Terminal).Script.Enqueue(Keys.Ctrl('t'), Keys.F5);

        Task<int> running = FzfFinder.RunAsync(request, interrupt.Token);
        await Task.WhenAny(running, ran.Task).WaitAsync(FinderRun.Patience);
        await interrupt.CancelAsync();
        await ((Task)running).WaitAsync(FinderRun.Patience).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        return running.Exception?.InnerException;
    }

    // Everything but the signals, which are the test process's own.
    private static IEnumerable<FzfFinderPart> OwnParts() =>
        FzfFinderPartAttribute.CreateParts(typeof(FzfFinder).Assembly).Where(part => part is not FzfSignalPart);

    private static FzfFinderRequest RequestOf(bool isWindows, string[] arguments, FzfFinderPart[] parts) =>
        new(FinderRun.OptionsOf(arguments), FinderRun.ScreenOf(60, 12), new ScriptedCandidates().Send("a", "b").End(), new MemoryStream())
        {
            IsWindows = isWindows,
            TimeProvider = new ManualClock(),
            ReadEnvironmentVariable = _ => null,
            ProcessRunner = new ScriptedProcessRunner(),
            TemporaryFiles = new MemoryTemporaryFiles(),
            ErrorOutput = new MemoryStream(),
            Parts = parts,
        };

    private static IEnumerable<string> AcceptedActions()
    {
        Type checks = typeof(FzfActionList).Assembly.GetType("Snip.Fzf.Options.FzfBindingChecks", throwOnError: true)!;
        return NamesIn(checks, "PlainActions").Concat(NamesIn(checks, "ArgumentActions").Select(WithArgument)).Order(StringComparer.Ordinal);
    }

    private static FrozenSet<string> NamesIn(Type checks, string field) =>
        (FrozenSet<string>)checks.GetField(field, BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;

    private static string WithArgument(string name) => name switch
    {
        "unbind" or "rebind" or "toggle-bind" or "trigger" => $"{name}(ctrl-a)",
        "change-preview-window" => $"{name}(hidden)",
        _ => $"{name}(1)",
    };

    private static bool IsProvided(FzfActionContext services, Type service)
    {
        try
        {
            return Get.MakeGenericMethod(service).Invoke(services, null) is not null;
        }
        catch (TargetInvocationException failure) when (failure.InnerException is InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>Every <c>T</c> of a call of <see cref="FzfActionContext.Get"/> in the Actions and Finder libraries, read from their compiled code; a generic class is read as each class that derives from it uses it.</summary>
    private static HashSet<Type> AskedServices() =>
    [
        .. new[] { typeof(FzfActionContext).Assembly, typeof(FzfFinder).Assembly }
            .SelectMany(assembly => assembly.GetTypes())
            .SelectMany(type => new[] { type, type.BaseType })
            .OfType<Type>()
            .Where(type => !type.ContainsGenericParameters)
            .SelectMany(type => type.GetMethods(AnyMember).Cast<MethodBase>().Concat(type.GetConstructors(AnyMember)))
            .SelectMany(ServicesAskedIn),
    ];

    // Any byte that could be a call is tried: one that is not names no method, or not this one.
    private static IEnumerable<Type> ServicesAskedIn(MethodBase method)
    {
        byte[] code = method.GetMethodBody()?.GetILAsByteArray() ?? [];
        for (int offset = 0; offset + sizeof(int) < code.Length; offset++)
        {
            if (code[offset] is Call or CallVirtual && MethodAt(method, BitConverter.ToInt32(code, offset + 1)) is MethodInfo { IsGenericMethod: true } called
                && called.GetGenericMethodDefinition() == Get)
            {
                yield return called.GetGenericArguments()[0];
            }
        }
    }

    private static MethodBase? MethodAt(MethodBase caller, int token)
    {
        try
        {
            return caller.Module.ResolveMethod(
                token,
                caller.DeclaringType!.GetGenericArguments(),
                caller.IsGenericMethod ? caller.GetGenericArguments() : null);
        }
        catch (Exception failure) when (failure is ArgumentException or BadImageFormatException)
        {
            return null;
        }
    }
}
