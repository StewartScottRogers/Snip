using System.Diagnostics;
using Snip.SideEffects;

namespace Snip.Composition.SideEffectAudit;

/// <summary>Side effects that ask the gate in each way the ports do, and calls that only read: none may be reported. They are compiled and searched, never run.</summary>
internal static class GatedSamples
{
    public static void AsksFirst(string path)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        File.Delete(path);
    }

    public static string? LooksAtTheAnswer(string program)
    {
        if (SideEffectGate.FindProgramRefusal(program) is string refusal)
        {
            return refusal;
        }

        Process.Start(program);
        return null;
    }

    public static string? DeletesUnlessRefused(string path) => SideEffectGate.FindFileWriteRefusal(path) ?? DeleteAndReport(path);

    public static void DoesNothingWhenRefused(string? path)
    {
        if (!string.IsNullOrEmpty(path) && !SideEffectGate.IsRefusing)
        {
            File.Delete(path);
        }
    }

    public static void AsksThroughAHelper(string path)
    {
        Ask(path);
        File.Delete(path);
    }

    public static void LooksAtTheAnswerOfAHelper(string path)
    {
        if (RefusalOf(path, out string full) is null)
        {
            File.Delete(full);
        }
    }

    public static void LooksAtTheBooleanOfAHelper(string path)
    {
        if (MayWrite(path))
        {
            File.Delete(path);
        }
    }

    public static async Task AsksBeforeWaitingAsync(string path)
    {
        if (SideEffectGate.FindFileWriteRefusal(path) is not null)
        {
            return;
        }

        foreach (string part in path.Split('/'))
        {
            await Task.Delay(part.Length);
        }

        await File.WriteAllTextAsync(path, "text");
    }

    public static IEnumerable<int> AsksBeforeIterating(string path)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        yield return 1;
        File.Delete(path);
        yield return 2;
    }

    public static void AsksInTheLambda(List<string> paths) => paths.ForEach(path =>
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        File.Delete(path);
    });

    public static void AsksBeforeTheLambda(List<string> paths)
    {
        SideEffectGate.ThrowIfFileWriteRefused("each");
        paths.ForEach(File.Delete);
    }

    public static IDisposable AsksBeforeMakingTheObject(string path)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        return new DeletedLater(path);
    }

    public static void OnlyReads(string path)
    {
        File.OpenRead(path).Dispose();
        File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite).Dispose();
        File.OpenHandle(path, options: FileOptions.SequentialScan).Dispose();
        new FileStream(path, new FileStreamOptions { Mode = FileMode.Open, Access = FileAccess.Read }).Dispose();
        new StreamWriter(Stream.Null).Dispose();
        _ = new FileInfo(path).Length;
        OpenWith(path, FileAccess.Read).Dispose();
    }

    private static FileStream OpenWith(string path, FileAccess access) => new(path, FileMode.Open, access);

    private static string? DeleteAndReport(string path)
    {
        File.Delete(path);
        return null;
    }

    private static void Ask(string path) => SideEffectGate.ThrowIfFileWriteRefused(path);

    private static bool MayWrite(string path) => path.Length > 0 && SideEffectGate.FindFileWriteRefusal(path) is null;

    private static string? RefusalOf(string path, out string full)
    {
        full = string.Empty;
        if (SideEffectGate.FindFileWriteRefusal(path) is string refusal)
        {
            return refusal;
        }

        full = Path.GetFullPath(path);
        return null;
    }

    private sealed class DeletedLater(string path) : IDisposable
    {
        public void Dispose() => File.Delete(path);
    }
}
