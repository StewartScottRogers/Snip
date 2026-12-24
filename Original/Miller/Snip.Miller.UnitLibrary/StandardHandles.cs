using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Miller;

/// <summary>What a started program has as its standard streams, each <see langword="null"/> for this process's own.</summary>
/// <param name="Input">Its standard input.</param>
/// <param name="Output">Its standard output.</param>
/// <param name="Error">Its standard error.</param>
[ExcludeFromCodeCoverage(Justification = "Only a real child process is given these; Snip.Conformance.Miller.IntegrationTests run it.")]
internal sealed record StandardHandles(SafeHandle? Input, SafeHandle? Output, SafeHandle? Error = null);
