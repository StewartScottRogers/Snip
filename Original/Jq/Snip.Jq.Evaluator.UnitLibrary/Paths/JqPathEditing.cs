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
        return SetFrom(root, Keys(path), 0, value, cancellation);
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

        IReadOnlyList<JqValue>[] sorted = [.. JqSorting.Sort(list, list, cancellation).Elements.Select(PathKeys)];
        if (sorted.Length == 0)
        {
            return root;
        }

        return sorted[0].Count == 0 ? JqValue.Null : DeleteSorted(root, sorted, 0, cancellation);
    }

    private static IReadOnlyList<JqValue> Keys(JqValue path)
    {
        return path is JqArray keys ? keys.Elements : throw new JqError("Path must be specified as an array");
    }

    private static IReadOnlyList<JqValue> PathKeys(JqValue path)
    {
        return path is JqArray keys ? keys.Elements : throw new JqError($"Path must be specified as array, not {JqValueText.KindName(path)}");
    }

    private static JqValue SetFrom(JqValue root, IReadOnlyList<JqValue> path, int index, JqValue value, CancellationToken cancellation)
    {
        if (index == path.Count)
        {
            return value;
        }

        JqValue key = path[index];
        JqValue child = JqIndexing.Index(root, key, cancellation);
        if (key is JqObject)
        {
            JqValue slice = SetFrom(child, path, index + 1, value, cancellation);
            return JqValueSetting.Set(root, key, () => slice);
        }

        return JqValueSetting.Set(root, key, () => SetFrom(child, path, index + 1, value, cancellation));
    }

    private static JqValue DeleteSorted(JqValue root, IReadOnlyList<JqValue>[] paths, int depth, CancellationToken cancellation)
    {
        List<JqValue> wholeKeys = [];
        for (int first = 0; first < paths.Length;)
        {
            JqValue key = paths[first][depth];
            int next = first + 1;
            while (next < paths.Length && JqValueOrder.AreEqual(key, paths[next][depth], cancellation))
            {
                next++;
            }

            if (paths[first].Count == depth + 1)
            {
                wholeKeys.Add(key);
            }
            else
            {
                root = DeleteWithin(root, key, paths[first..next], depth + 1, cancellation);
            }

            first = next;
        }

        return JqKeyDeletion.DeleteKeys(root, wholeKeys);
    }

    private static JqValue DeleteWithin(JqValue root, JqValue key, IReadOnlyList<JqValue>[] paths, int depth, CancellationToken cancellation)
    {
        JqValue child = JqIndexing.Index(root, key, cancellation);
        return child.Kind == JqValueKind.Null ? root : JqValueSetting.Set(root, key, () => DeleteSorted(child, paths, depth, cancellation));
    }
}
