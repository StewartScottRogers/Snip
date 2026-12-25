namespace Snip.Bat.Wildcards;

/// <summary>Finds the paths that match a pattern, in the order and the spelling of bat (<c>glob_with</c> and <c>Paths</c> of the crate glob 0.3.3,
/// src/lib.rs, MIT). What is still to be looked at waits on a stack, so neither a deep tree nor a long pattern uses up the program's own.</summary>
internal sealed class WildcardSearch
{
    private static readonly string[] SpecialNames = [".", ".."];

    private readonly IWildcardFiles files;
    private readonly List<WildcardPattern> parts;
    private readonly bool wantsDirectory;
    private readonly Stack<Step> steps = new();

    private WildcardSearch(IWildcardFiles files, List<WildcardPattern> parts, bool wantsDirectory)
    {
        this.files = files;
        this.parts = parts;
        this.wantsDirectory = wantsDirectory;
    }

    private enum StepKind
    {
        /// <summary>The path is a match.</summary>
        Found,

        /// <summary>The entry is to be compared with a part of the pattern.</summary>
        Compare,

        /// <summary>A part of the pattern is to be looked for below the path.</summary>
        Descend,
    }

    /// <summary>Finds what matches a pattern.</summary>
    /// <param name="pattern">The pattern, a path of Windows.</param>
    /// <param name="files">The disk.</param>
    /// <returns>The paths. None when the pattern is not a valid one, or names a device.</returns>
    public static IEnumerable<string> Find(string pattern, IWildcardFiles files)
    {
        if (WildcardPattern.Parse(pattern) is null || WildcardRoot.LengthOf(pattern) is not int root || PartsOf(pattern[root..]) is not List<WildcardPattern> parts)
        {
            return [];
        }

        return new WildcardSearch(files, parts, WildcardPattern.IsSeparator(pattern[^1])).Run(root == 0 ? "." : pattern[..root]);
    }

    // The parts between the separators, or null when one of them is no valid pattern. One separator at the end adds none.
    private static List<WildcardPattern>? PartsOf(string path)
    {
        string[] names = path.Split('/', '\\');
        int count = names.Length > 1 && names[^1].Length == 0 ? names.Length - 1 : names.Length;
        List<WildcardPattern> parts = [.. names.Take(count).Select(WildcardPattern.Parse).OfType<WildcardPattern>()];
        return parts.Count == count ? parts : null;
    }

    private IEnumerable<string> Run(string start)
    {
        steps.Push(new Step(StepKind.Descend, start, string.Empty, files.IsDirectory(start), 0));
        while (steps.TryPop(out Step? step))
        {
            bool isMatch = step.Kind switch
            {
                StepKind.Found => IsWanted(step),
                StepKind.Compare => Compare(step),
                _ => Descend(step),
            };
            if (isMatch)
            {
                yield return step.Path;
            }
        }
    }

    // Tells whether the entry itself is a match, and puts what is to be looked for below it on the stack.
    private bool Compare(Step step)
    {
        int part = parts[step.Part].IsRecursive ? PassRecursivePart(step) : step.Part;
        if (part == parts.Count)
        {
            return step.IsDirectory; // ** at the end matches directories only.
        }

        if (!parts[part].Matches(step.Name))
        {
            return false;
        }

        if (part == parts.Count - 1)
        {
            return IsWanted(step);
        }

        return Descend(step with { Part = part + 1 });
    }

    private bool IsWanted(Step step) => step.IsDirectory || !wantsDirectory;

    // Looks for the same below a directory, and gives the part after **, which the entry itself may match too.
    private int PassRecursivePart(Step step)
    {
        int last = step.Part;
        while (last + 1 < parts.Count && parts[last + 1].IsRecursive)
        {
            last++;
        }

        if (step.IsDirectory)
        {
            _ = Descend(step with { Part = last });
        }

        return last + 1;
    }

    // Never a match itself: it only puts steps on the stack.
    private bool Descend(Step step)
    {
        WildcardPattern part = parts[step.Part];
        if (!part.HasWildcards)
        {
            PushNamed(part.Text, step);
        }
        else if (step.IsDirectory && files.List(step.Path) is IReadOnlyList<WildcardEntry> entries)
        {
            PushEntries(entries, step);
        }

        return false;
    }

    private void PushNamed(string name, Step step)
    {
        string next = IsCurrentDirectory(step.Path) ? name : Join(step.Path, name);
        if (SpecialNames.Contains(name) ? step.IsDirectory : files.Exists(next))
        {
            PushNext(next, step.Part);
        }
    }

    private void PushEntries(IReadOnlyList<WildcardEntry> entries, Step step)
    {
        bool isCurrent = IsCurrentDirectory(step.Path);
        foreach (WildcardEntry entry in entries.OrderDescending(ByCodePoint))
        {
            steps.Push(new Step(StepKind.Compare, isCurrent ? entry.Name : Join(step.Path, entry.Name), entry.Name, entry.IsDirectory, step.Part));
        }

        WildcardPattern part = parts[step.Part];
        foreach (string special in SpecialNames.Where(name => part.StartsWithDot && part.Matches(name)))
        {
            PushNext(Join(step.Path, special), step.Part);
        }
    }

    private void PushNext(string path, int part) => steps.Push(part + 1 == parts.Count
        ? new Step(StepKind.Found, path, string.Empty, files.IsDirectory(path), part)
        : new Step(StepKind.Descend, path, string.Empty, files.IsDirectory(path), part + 1));

    // Rust compares names as UTF-8, which is the order of the code points.
    private static readonly IComparer<WildcardEntry> ByCodePoint = Comparer<WildcardEntry>.Create((one, other) =>
        System.Text.Encoding.UTF8.GetBytes(one.Name).AsSpan().SequenceCompareTo(System.Text.Encoding.UTF8.GetBytes(other.Name)));

    // glob leaves the . away before the names it finds there.
    private static bool IsCurrentDirectory(string path) => path.StartsWith('.') && path.Split('/', '\\').All(name => name is "" or ".");

    private static string Join(string path, string name)
    {
        if (WildcardRoot.IsDrive(name, 0))
        {
            return name;
        }

        bool needsNoSeparator = WildcardPattern.IsSeparator(path[^1]) || (path.Length == 2 && WildcardRoot.IsDrive(path, 0));
        return needsNoSeparator ? path + name : path + '\\' + name;
    }

    private sealed record Step(StepKind Kind, string Path, string Name, bool IsDirectory, int Part);
}
