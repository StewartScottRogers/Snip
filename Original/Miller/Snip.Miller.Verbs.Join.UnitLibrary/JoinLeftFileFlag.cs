namespace Snip.Miller.Verbs.Join;

/// <summary>The answer of <see cref="IJoinLeftFileFormat.TakeFlag"/>.</summary>
/// <param name="End">The index just after the flag's last argument; the flag's own index when no main flag has that name.</param>
/// <param name="ErrorMessage">mlr's whole message when the flag is a main flag used wrongly, such as a missing argument; otherwise <see langword="null"/>.</param>
public sealed record JoinLeftFileFlag(int End, string? ErrorMessage)
{
    /// <summary>Makes the answer for a main flag that took its arguments.</summary>
    /// <param name="end">The index just after the flag's last argument.</param>
    /// <returns>The answer.</returns>
    public static JoinLeftFileFlag Taken(int end) => new(end, null);

    /// <summary>Makes the answer for a flag no main flag has the name of.</summary>
    /// <param name="index">The flag's own index.</param>
    /// <returns>The answer.</returns>
    public static JoinLeftFileFlag NotAMainFlag(int index) => new(index, null);

    /// <summary>Makes the answer for a main flag used wrongly.</summary>
    /// <param name="errorMessage">mlr's whole message, such as <c>mlr: option "--ifs" missing argument(s).</c> and its second line.</param>
    /// <returns>The answer.</returns>
    public static JoinLeftFileFlag Failed(string errorMessage) => new(0, errorMessage);
}
