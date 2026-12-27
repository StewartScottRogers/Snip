using Snip.Jq.Evaluator.Core;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Paths;

/// <summary>
/// jq-1.8.2's <c>jv_getpath</c>, <c>jv_setpath</c> and <c>jv_delpaths</c>: reading, replacing and deleting the values
/// at paths, with jq's results and error messages. Assignment uses them; the user-facing <c>setpath</c> and
/// <c>delpaths</c> builtins may too.
/// </summary>
public static class JqPathEditing
{
    /// <summary>Gets the value at a path, null where the path runs through null.</summary>
    /// <param name="root">The value the path starts at.</param>
    /// <param name="path">The path, an array of keys.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The value found.</returns>
    public static JqValue GetPath(JqValue root, JqValue path, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(root);
        return Keys(path).Aggregate(root, (value, key) => JqIndexing.Index(value, key, cancellation));
    }

    /// <summary>Gets a copy of a value with the value at a path replaced, making objects and arrays where it runs through null.</summary>
    /// <param name="root">The value the path starts at.</param>
    /// <param name="path">The path, an array of keys.</param>
    /// <param name="value">The value to put at the path.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The changed copy; the root is not changed.</returns>
    public static JqValue SetPath(JqValue root, JqValue path, JqValue value, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(value);
        return SetFrom(root, Keys(path), value, cancellation);
    }

    /// <summary>Gets a copy of a value without the values at some paths; deleting the empty path gives null.</summary>
    /// <param name="root">The value the paths start at.</param>
    /// <param name="paths">An array of paths, each an array of keys.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The changed copy; the root is not changed.</returns>
    public static JqValue DeletePaths(JqValue root, JqValue paths, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (paths is not JqArray list)
        {
            throw new JqError("Paths must be specified as an array");
        }

        IReadOnlyList<JqValue>[] sorted = [.. JqSorting.Sort(list, list, cancellation).Elements.Select(PathKeys).Select(Limited)];
        if (sorted.Length == 0)
        {
            return root;
        }

        return sorted[0].Count == 0 ? JqValue.Null : DeleteSorted(root, sorted, cancellation);
    }

    private static IReadOnlyList<JqValue> Keys(JqValue path)
    {
        return path is JqArray keys ? Limited(keys.Elements) : throw new JqError("Path must be specified as an array");
    }

    private static IReadOnlyList<JqValue> PathKeys(JqValue path)
    {
        return path is JqArray keys ? keys.Elements : throw new JqError($"Path must be specified as array, not {JqValueText.KindName(path)}");
    }

    /// <summary>Gets a path's keys, unless there are more of them than jq follows.</summary>
    private static IReadOnlyList<JqValue> Limited(IReadOnlyList<JqValue> keys)
    {
        JqDepthLimit.Check(keys.Count, "Path too deep");
        return keys;
    }

    // Down the path, checking each key and reading what is under it, then back up, setting each.
    private static JqValue SetFrom(JqValue root, IReadOnlyList<JqValue> path, JqValue value, CancellationToken cancellation)
    {
        Stack<Func<JqValue, JqValue>> setters = new();
        foreach (JqValue key in path)
        {
            cancellation.ThrowIfCancellationRequested();
            JqValue child = JqIndexing.Index(root, key, cancellation);
            setters.Push(JqValueSetting.Prepare(root, key));
            root = child;
        }

        return setters.Aggregate(value, (member, set) =>
        {
            cancellation.ThrowIfCancellationRequested();
            return set(member);
        });
    }

    // The paths are sorted, so those that start with one key lie together. The values being edited, from the root
    // down to the one whose keys are being deleted, are kept on a heap stack.
    private static JqValue DeleteSorted(JqValue root, IReadOnlyList<JqValue>[] paths, CancellationToken cancellation)
    {
        Stack<Deletion> open = new([new Deletion(root, 0, paths.Length, value => value)]);
        while (true)
        {
            cancellation.ThrowIfCancellationRequested();
            Deletion deletion = open.Peek();
            if (deletion.Next < deletion.End)
            {
                DeleteNextKey(deletion, paths, open, cancellation);
                continue;
            }

            open.Pop();
            JqValue edited = deletion.PutBack(JqKeyDeletion.DeleteKeys(deletion.Value, deletion.WholeKeys));
            if (open.Count == 0)
            {
                return edited;
            }

            open.Peek().Value = edited;
        }
    }

    private static void DeleteNextKey(Deletion deletion, IReadOnlyList<JqValue>[] paths, Stack<Deletion> open, CancellationToken cancellation)
    {
        int depth = open.Count - 1;
        int first = deletion.Next;
        JqValue key = paths[first][depth];
        int next = first + 1;
        while (next < deletion.End && JqValueEquality.AreEqual(key, paths[next][depth], cancellation))
        {
            next++;
        }

        deletion.Next = next;
        if (paths[first].Count == depth + 1)
        {
            deletion.WholeKeys.Add(key);
            return;
        }

        JqValue child = JqIndexing.Index(deletion.Value, key, cancellation);
        if (child.Kind != JqValueKind.Null)
        {
            open.Push(new Deletion(child, first, next, JqValueSetting.Prepare(deletion.Value, key)));
        }
    }

    // One value being edited: the paths that run through it, the keys to delete from it, and how to put it back.
    private sealed class Deletion(JqValue value, int first, int end, Func<JqValue, JqValue> putBack)
    {
        public JqValue Value { get; set; } = value;

        public int Next { get; set; } = first;

        public int End { get; } = end;

        public Func<JqValue, JqValue> PutBack { get; } = putBack;

        public List<JqValue> WholeKeys { get; } = [];
    }
}
