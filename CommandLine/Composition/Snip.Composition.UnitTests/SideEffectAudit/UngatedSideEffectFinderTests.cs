using System.Diagnostics;
using System.Reflection;

namespace Snip.Composition.SideEffectAudit;

[TestClass]
public sealed class UngatedSideEffectFinderTests
{
    private const BindingFlags AnyMethod = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    [TestMethod]
    public void Find_EachUngatedSample_ReportsExactlyItsCalls()
    {
        string[] expected = [.. TypesOf(typeof(UngatedSamples)).SelectMany(type => type.GetMethods(AnyMethod))
            .SelectMany(method => method.GetCustomAttributes<SampleSideEffectAttribute>().Select(sample => $"{method.DeclaringType!.FullName!.Replace('+', '.')}.{method.Name} calls {sample.Call}"))
            .Append($"{typeof(UngatedSamples).FullName}..cctor calls System.IO.File.Delete")];

        string[] found = [.. FindIn(typeof(UngatedSamples)).Select(sideEffect => $"{sideEffect.Method} calls {sideEffect.Call}").Distinct()];

        Assert.IsEmpty(expected.Except(found), "Missed: " + string.Join(Environment.NewLine, expected.Except(found)));
        Assert.IsEmpty(found.Except(expected), "Reported without cause: " + string.Join(Environment.NewLine, found.Except(expected)));
    }

    [TestMethod]
    public void Find_EachGatedSample_ReportsNothing()
    {
        List<UngatedSideEffect> found = FindIn(typeof(GatedSamples));

        Assert.IsEmpty(found, string.Join(Environment.NewLine, found));
    }

    [TestMethod]
    public void ToString_UngatedSample_NamesTheFileLineMethodCallAndRoute()
    {
        string message = FindIn(typeof(UngatedSamples)).Single(sideEffect => sideEffect.Method.EndsWith(".OpenWith", StringComparison.Ordinal)).ToString();

        Assert.MatchesRegex(@"^CommandLine/Composition/Snip\.Composition\.UnitTests/SideEffectAudit/UngatedSamples\.cs:\d+: \S+\.OpenWith calls System\.IO\.File\.Open \(reached from \S+\.OpensThroughAHelperToWrite\)$", message);
    }

    [TestMethod]
    [DataRow(typeof(File))]
    [DataRow(typeof(Directory))]
    [DataRow(typeof(FileInfo))]
    [DataRow(typeof(DirectoryInfo))]
    [DataRow(typeof(FileSystemInfo))]
    [DataRow(typeof(RandomAccess))]
    [DataRow(typeof(Process))]
    public void IsSideEffect_EveryOverloadThatChangesOrStarts_IsOne(Type type)
    {
        string[] verbs = ["Append", "Copy", "Create", "Decrypt", "Delete", "Encrypt", "Kill", "Move", "Replace", "Set", "Start", "Write"];
        MethodInfo[] acting = [.. type.GetMethods(AnyMethod).Where(method => method.IsPublic && verbs.Any(verb => method.Name.StartsWith(verb, StringComparison.Ordinal)))];

        string[] missed = [.. acting.Where(method => !SideEffectCatalogue.IsSideEffect(Describe(type, method), [])).Select(method => method.ToString()!)];

        Assert.IsNotEmpty(acting);
        Assert.IsEmpty(missed, string.Join(Environment.NewLine, missed));
    }

    private static CalledMethod Describe(Type type, MethodInfo method) =>
        new(type.FullName!, method.Name, [.. method.GetParameters().Select(parameter => parameter.ParameterType.FullName ?? parameter.ParameterType.Name)], !method.IsStatic, "System.Void", null);

    private static IEnumerable<Type> TypesOf(Type type) => type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Append(type);

    private static List<UngatedSideEffect> FindIn(Type samples) => UngatedSideEffectFinder.Find(
        [ProgramAssembly.Read(samples.Assembly.Location, name => name == samples.FullName || name.StartsWith(samples.FullName + "/", StringComparison.Ordinal))]);
}
