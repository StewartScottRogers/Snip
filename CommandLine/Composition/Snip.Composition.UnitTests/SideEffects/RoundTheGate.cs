using System.Diagnostics;

namespace Snip.Composition.SideEffects;

/// <summary>Code that goes round the gate in each way <see cref="CompiledCalls"/> must see. It is only read, never run.</summary>
internal static class RoundTheGate
{
    public static Func<string, FileStream> MethodGroup() => File.Create;

    public static Action<string> Lambda() => path => File.Delete(path + "x");

    public static void Start() => Process.Start("program");

    public static Stream OpenForWriting(string path) => new FileStream(path, FileMode.Create);

    public static TextWriter WriterForAPath(string path) => new StreamWriter(path);

    public static TextWriter WriterForAStream(Stream stream) => new StreamWriter(stream);

    public static string Read(string path) => File.ReadAllText(path);
}
