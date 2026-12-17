using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary>What reading a gdu JSON export gave: the rebuilt tree, or gdu's error message without its <c>Error: </c> prefix.</summary>
/// <param name="Root">The rebuilt root directory, when the export was read.</param>
/// <param name="ErrorMessage">gdu's message, such as <c>reading analysis: directory array is empty</c>, when it was not.</param>
public sealed record JsonImportOutcome(DiskDirectory? Root, string? ErrorMessage);
