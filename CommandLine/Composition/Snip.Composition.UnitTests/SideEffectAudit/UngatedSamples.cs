using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO.Compression;
using System.IO.MemoryMappedFiles;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Xml;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using Snip.SideEffects;
using static System.IO.File;
using Disk = System.IO.File;

namespace Snip.Composition.SideEffectAudit;

/// <summary>One method per kind of side effect that does not ask the gate, or asks it in vain. They are compiled and searched, never run.</summary>
[SuppressMessage("Performance", "CA1822", Justification = "Samples of instance methods.")]
internal static partial class UngatedSamples
{
    private static readonly Action<string> DeleteLater = Disk.Delete;

    private static FileAccess accessOfTheDay = FileAccess.Read;

    // Programs.
    [SampleSideEffect("System.Diagnostics.Process.Start")]
    public static void StartsByName() => Process.Start("tool");

    [SampleSideEffect("System.Diagnostics.Process.Start")]
    public static void StartsWithArguments() => Process.Start("tool", "argument");

    [SampleSideEffect("System.Diagnostics.Process.Start")]
    public static void StartsWithArgumentList() => Process.Start("tool", ["argument"]);

    [SampleSideEffect("System.Diagnostics.Process.Start")]
    public static void StartsByInformation() => Process.Start(new ProcessStartInfo("tool"));

    [SampleSideEffect("System.Diagnostics.Process.Start")]
    public static void StartsAnInstance()
    {
        using Process process = new() { StartInfo = new ProcessStartInfo("tool") };
        process.Start();
    }

    [SampleSideEffect("System.Diagnostics.Process.Kill")]
    public static void Kills(Process process) => process.Kill();

    // Files and directories.
    [SampleSideEffect("System.IO.File.WriteAllText")]
    [SampleSideEffect("System.IO.File.AppendAllText")]
    [SampleSideEffect("System.IO.File.Create")]
    [SampleSideEffect("System.IO.File.CreateText")]
    [SampleSideEffect("System.IO.File.OpenWrite")]
    [SampleSideEffect("System.IO.File.Copy")]
    [SampleSideEffect("System.IO.File.Move")]
    [SampleSideEffect("System.IO.File.Replace")]
    [SampleSideEffect("System.IO.File.Delete")]
    [SampleSideEffect("System.IO.File.CreateSymbolicLink")]
    [SampleSideEffect("System.IO.File.SetAttributes")]
    [SampleSideEffect("System.IO.File.SetLastWriteTimeUtc")]
    public static void ChangesFiles(string path)
    {
        File.WriteAllText(path, "text");
        File.AppendAllText(path, "text");
        File.Create(path).Dispose();
        File.CreateText(path).Dispose();
        File.OpenWrite(path).Dispose();
        File.Copy(path, "copy");
        File.Move(path, "moved");
        File.Replace(path, "target", null);
        File.Delete(path);
        File.CreateSymbolicLink(path, "target");
        File.SetAttributes(path, FileAttributes.Hidden);
        File.SetLastWriteTimeUtc(path, DateTime.UnixEpoch);
    }

    [SampleSideEffect("System.IO.File.SetUnixFileMode")]
    [UnsupportedOSPlatform("windows")]
    public static void SetsTheMode(string path) => File.SetUnixFileMode(path, UnixFileMode.UserRead);

    [SampleSideEffect("System.IO.Directory.CreateDirectory")]
    [SampleSideEffect("System.IO.Directory.CreateTempSubdirectory")]
    [SampleSideEffect("System.IO.Directory.Move")]
    [SampleSideEffect("System.IO.Directory.Delete")]
    [SampleSideEffect("System.IO.Directory.SetLastWriteTime")]
    [SampleSideEffect("System.IO.Directory.SetCurrentDirectory")]
    public static void ChangesDirectories(string path)
    {
        Directory.CreateDirectory(path);
        Directory.CreateTempSubdirectory();
        Directory.Move(path, "moved");
        Directory.Delete(path, recursive: true);
        Directory.SetLastWriteTime(path, DateTime.UnixEpoch);
        Directory.SetCurrentDirectory(path);
    }

    [SampleSideEffect("System.IO.FileInfo.Create")]
    [SampleSideEffect("System.IO.FileInfo.AppendText")]
    [SampleSideEffect("System.IO.FileInfo.CopyTo")]
    [SampleSideEffect("System.IO.FileInfo.MoveTo")]
    [SampleSideEffect("System.IO.FileInfo.set_IsReadOnly")]
    [SampleSideEffect("System.IO.FileInfo.Open")]
    [SampleSideEffect("System.IO.FileSystemInfo.set_LastWriteTime")]
    [SampleSideEffect("System.IO.FileSystemInfo.set_Attributes")]
    [SampleSideEffect("System.IO.FileSystemInfo.CreateAsSymbolicLink")]
    [SampleSideEffect("System.IO.FileSystemInfo.Delete")]
    public static void ChangesThroughFileInfo(FileInfo file)
    {
        file.Create().Dispose();
        file.AppendText().Dispose();
        file.CopyTo("copy");
        file.MoveTo("moved");
        file.IsReadOnly = false;
        file.Open(FileMode.Open).Dispose();
        file.LastWriteTime = DateTime.UnixEpoch;
        file.Attributes = FileAttributes.Hidden;
        file.CreateAsSymbolicLink("target");
        file.Delete();
    }

    [SampleSideEffect("System.IO.DirectoryInfo.Create")]
    [SampleSideEffect("System.IO.DirectoryInfo.CreateSubdirectory")]
    [SampleSideEffect("System.IO.DirectoryInfo.MoveTo")]
    [SampleSideEffect("System.IO.DirectoryInfo.Delete")]
    public static void ChangesThroughDirectoryInfo(DirectoryInfo directory)
    {
        directory.Create();
        directory.CreateSubdirectory("child");
        directory.MoveTo("moved");
        directory.Delete(recursive: true);
    }

    // Opening a file to write, or in a way that is no constant.
    [SampleSideEffect("System.IO.File.Open")]
    public static void OpensToWrite(string path) => File.Open(path, FileMode.Open, FileAccess.Write).Dispose();

    [SampleSideEffect("System.IO.File.Open")]
    public static void OpensWithoutAnAccess(string path) => File.Open(path, FileMode.Open).Dispose();

    [SampleSideEffect("System.IO.File.Open")]
    public static void OpensToReadButCreates(string path) => File.Open(path, FileMode.OpenOrCreate, FileAccess.Read).Dispose();

    [SampleSideEffect("System.IO.File.Open")]
    public static void OpensWithAnUnknownAccess(string path) => File.Open(path, FileMode.Open, accessOfTheDay).Dispose();

    [SampleSideEffect("System.IO.File.Open")]
    public static void OpensToWriteOnOneWay(string path, bool isWritten) => File.Open(path, FileMode.Open, isWritten ? FileAccess.ReadWrite : FileAccess.Read).Dispose();

    [SampleSideEffect("System.IO.File.OpenHandle")]
    [SampleSideEffect("System.IO.RandomAccess.Write")]
    [SampleSideEffect("System.IO.RandomAccess.SetLength")]
    public static void WritesThroughAHandle(string path)
    {
        using SafeFileHandle handle = File.OpenHandle(path, FileMode.Open, FileAccess.ReadWrite);
        RandomAccess.Write(handle, [1], 0);
        RandomAccess.SetLength(handle, 0);
    }

    [SampleSideEffect("System.IO.File.OpenHandle")]
    public static void DeletesOnClose(string path) => File.OpenHandle(path, options: FileOptions.DeleteOnClose).Dispose();

    [SampleSideEffect("new System.IO.FileStream")]
    public static void OpensAStream(string path) => new FileStream(path, FileMode.Create, FileAccess.Write).Dispose();

    [SampleSideEffect("new System.IO.FileStream")]
    public static void OpensAStreamWithoutAnAccess(string path) => new FileStream(path, FileMode.Open).Dispose();

    [SampleSideEffect("System.IO.FileStreamOptions.set_Mode")]
    [SampleSideEffect("System.IO.FileStreamOptions.set_Access")]
    public static void OpensAStreamWithOptions(string path) => new FileStream(path, new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write }).Dispose();

    [SampleSideEffect("System.IO.FileStreamOptions.set_Options")]
    public static void DeletesThroughOptions(string path) => new FileStream(path, new FileStreamOptions { Options = FileOptions.DeleteOnClose }).Dispose();

    [SampleSideEffect("new System.IO.StreamWriter")]
    public static void OpensAWriter(string path) => new StreamWriter(path).Dispose();

    [SampleSideEffect("System.Xml.XmlWriter.Create")]
    public static void OpensAnXmlWriter(string path) => XmlWriter.Create(path).Dispose();

    [SampleSideEffect("System.IO.Path.GetTempFileName")]
    [SuppressMessage("Security", "CA5351", Justification = "Never run.")]
    public static void MakesATemporaryFile() => _ = Path.GetTempFileName();

    [SampleSideEffect("System.IO.Compression.ZipFile.ExtractToDirectory")]
    public static void Extracts(string path) => ZipFile.ExtractToDirectory(path, "folder");

    [SampleSideEffect("System.IO.MemoryMappedFiles.MemoryMappedFile.CreateFromFile")]
    public static void MapsAFile(string path) => MemoryMappedFile.CreateFromFile(path).Dispose();

    // Other things that outlive the call.
    [SampleSideEffect("System.Environment.SetEnvironmentVariable")]
    [SampleSideEffect("System.Environment.set_CurrentDirectory")]
    public static void ChangesTheEnvironment()
    {
        Environment.SetEnvironmentVariable("NAME", "value");
        Environment.CurrentDirectory = "folder";
    }

    [SampleSideEffect("Microsoft.Win32.Registry.SetValue")]
    [SampleSideEffect("Microsoft.Win32.RegistryKey.OpenSubKey")]
    [SampleSideEffect("Microsoft.Win32.RegistryKey.CreateSubKey")]
    [SampleSideEffect("Microsoft.Win32.RegistryKey.DeleteValue")]
    [SupportedOSPlatform("windows")]
    public static void ChangesTheRegistry()
    {
        Registry.SetValue("key", "name", 1);
        using RegistryKey? opened = Registry.CurrentUser.OpenSubKey("key", writable: true);
        using RegistryKey created = Registry.CurrentUser.CreateSubKey("key");
        created.DeleteValue("name");
    }

    [SampleSideEffect("new System.IO.Pipes.NamedPipeServerStream")]
    [SampleSideEffect("new System.IO.Pipes.NamedPipeClientStream")]
    public static void OpensNamedPipes()
    {
        using NamedPipeServerStream server = new("pipe");
        using NamedPipeClientStream client = new("pipe");
    }

    // Native functions.
    [SampleSideEffect("unlink (P/Invoke)")]
    [SampleSideEffect("rename (P/Invoke)")]
    [SampleSideEffect("posix_spawn (P/Invoke)")]
    [SampleSideEffect("CreateProcessW (P/Invoke)")]
    [SampleSideEffect("open (P/Invoke)")]
    [SampleSideEffect("CreateFileW (P/Invoke)")]
    [SampleSideEffect("DeviceIoControl (P/Invoke)")]
    public static void CallsNativeFunctions()
    {
        const uint GenericWrite = 0x40000000;
        const uint SetReparsePoint = 0x000900A4;
        _ = Unlink(0);
        _ = Rename(0, 0);
        _ = Spawn(0, 0, 0, 0, 0, 0);
        _ = CreateProcess(0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        _ = Open(0, 0x41);
        _ = CreateFile(0, GenericWrite, 0, 0, 3, 0, 0);
        _ = DeviceIoControl(0, SetReparsePoint, 0, 0, 0, 0, 0, 0);
        _ = DeleteFile("file");
    }

    [SampleSideEffect("(function pointer).calli")]
    [SampleSideEffect("System.Runtime.InteropServices.NativeLibrary.GetExport")]
    public static unsafe void CallsAnAddress(nint library) => ((delegate* unmanaged<int, void>)NativeLibrary.GetExport(library, "_exit"))(1);

    [SampleSideEffect("System.Reflection.MethodBase.Invoke")]
    public static void CallsByReflection() => typeof(File).GetMethod("Delete")!.Invoke(null, ["file"]);

    [SampleSideEffect("System.Threading.ThreadPool.UnsafeQueueUserWorkItem")]
    public static void LeavesTheContext() => ThreadPool.UnsafeQueueUserWorkItem(_ => SideEffectGate.ThrowIfFileWriteRefused("file"), null);

    // The same calls under other names.
    [SampleSideEffect("System.IO.File.Delete")]
    public static void DeletesByAlias(string path) => Disk.Delete(path);

    [SampleSideEffect("System.IO.File.WriteAllBytes")]
    public static void WritesByUsingStatic(string path) => WriteAllBytes(path, []);

    [SampleSideEffect("System.IO.File.Delete")]
    public static void DeletesByMethodGroup(List<string> paths) => paths.ForEach(File.Delete);

    [SampleSideEffect("System.IO.File.Delete")]
    public static void DeletesInALambda(List<string> paths) => paths.ForEach(path => File.Delete(path));

    [SampleSideEffect("System.IO.File.Delete")]
    public static void DeletesInALocalFunction(string path)
    {
        Remove();
        void Remove() => File.Delete(path);
    }

    [SampleSideEffect("System.IO.File.Delete")]
    public static async Task DeletesAfterWaitingAsync(string path)
    {
        await Task.Yield();
        File.Delete(path);
    }

    [SampleSideEffect("System.IO.File.Delete")]
    public static IEnumerable<int> DeletesWhileIterating(string path)
    {
        yield return 1;
        File.Delete(path);
    }

    // The delegate itself is made in the static constructor, which is where the finder reports it.
    public static void DeletesByStoredDelegate(string path) => DeleteLater(path);

    // Questions that do not cover the call.
    public static void AsksInAnotherMethod(string path) => SideEffectGate.ThrowIfFileWriteRefused(path);

    [SampleSideEffect("System.IO.File.Delete")]
    public static void AsksTooLate(string path)
    {
        File.Delete(path);
        SideEffectGate.ThrowIfFileWriteRefused(path);
    }

    [SampleSideEffect("System.IO.File.Delete")]
    public static void AsksAndDoesNotLook(string path)
    {
        _ = SideEffectGate.FindFileWriteRefusal(path);
        File.Delete(path);
    }

    [SampleSideEffect("System.IO.File.Delete")]
    public static void AsksAndTurnsTheAnswerAround(string path)
    {
        if (SideEffectGate.IsRefusing)
        {
            File.Delete(path);
        }
    }

    [SampleSideEffect("System.IO.File.Delete")]
    public static void AsksOnOneWay(string path, bool isCareful)
    {
        if (isCareful)
        {
            SideEffectGate.ThrowIfFileWriteRefused(path);
        }

        File.Delete(path);
    }

    [SampleSideEffect("System.IO.File.Delete")]
    public static void AsksAndSwallowsTheRefusal(string path)
    {
        try
        {
            SideEffectGate.ThrowIfFileWriteRefused(path);
        }
        catch (IOException)
        {
            // Goes on as if it were allowed.
        }

        File.Delete(path);
    }

    public static void AsksBeforeTheSharedHelper(string path)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        Remove(path);
    }

    public static void CallsTheSharedHelperWithoutAsking(string path) => Remove(path);

    public static void OpensThroughAHelperToWrite(string path) => OpenWith(path, FileAccess.Write).Dispose();

    public static void OpensThroughAHelperToRead(string path) => OpenWith(path, FileAccess.Read).Dispose();

    public static void DeletesThroughAnInterface(string path)
    {
        IRemover remover = new Remover();
        remover.Remove(path);
    }

    public static void ChooseAccess(FileAccess access) => accessOfTheDay = access;

    [SampleSideEffect("System.IO.File.Delete")]
    private static void Remove(string path) => File.Delete(path);

    [SampleSideEffect("System.IO.File.Open")]
    private static FileStream OpenWith(string path, FileAccess access) => File.Open(path, FileMode.Open, access);

    [LibraryImport("libc", EntryPoint = "unlink")]
    private static partial int Unlink(nint path);

    // The call that the source generator writes is in the method itself, as the text must be converted for it.
    [SampleSideEffect("DeleteFileW (P/Invoke)")]
    [LibraryImport("kernel32", EntryPoint = "DeleteFileW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    private static partial int DeleteFile(string path);

    [DllImport("libc", EntryPoint = "rename")]
    private static extern int Rename(nint from, nint to);

    [DllImport("libc", EntryPoint = "posix_spawn")]
    private static extern int Spawn(nint process, nint path, nint actions, nint attributes, nint arguments, nint environment);

    [DllImport("libc", EntryPoint = "open")]
    private static extern int Open(nint path, int flags);

    [DllImport("kernel32", EntryPoint = "CreateProcessW", ExactSpelling = true)]
    private static extern int CreateProcess(nint name, nint line, nint process, nint thread, int inherit, uint flags, nint environment, nint directory, nint startup, nint information);

    [DllImport("kernel32", EntryPoint = "CreateFileW", ExactSpelling = true)]
    private static extern nint CreateFile(nint name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("kernel32", ExactSpelling = true)]
    private static extern int DeviceIoControl(nint file, uint code, nint input, int inputLength, nint output, int outputLength, nint returned, nint overlapped);

    private interface IRemover
    {
        void Remove(string path);
    }

    private sealed class Remover : IRemover
    {
        [SampleSideEffect("System.IO.File.Delete")]
        public void Remove(string path) => File.Delete(path);
    }
}
