namespace Snip.Conformance;

/// <summary>An empty directory of the test's own, deleted with everything in it.</summary>
internal sealed class TemporaryDirectory : IDisposable
{
    public string RootPath { get; } = Directory.CreateTempSubdirectory("snip-conformance-").FullName;

    public string FixturePath => Path.Combine(RootPath, "fixture");

    public void Dispose() => Directory.Delete(RootPath, recursive: true);
}
