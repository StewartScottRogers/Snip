using System.Globalization;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Flatten;

/// <summary>A map or an array that <see cref="RecordFlattener"/> is part-way through, and the item it is at.</summary>
/// <param name="value">The map or the array.</param>
/// <param name="nameLength">The length of the flattened name that leads to it.</param>
internal sealed class FlatteningCollection(MillerValue value, int nameLength)
{
    private int taken;

    /// <summary>Gets the length of the flattened name that leads to the collection.</summary>
    public int NameLength => nameLength;

    /// <summary>Takes the next item.</summary>
    /// <returns>The item's key, which for an array's element is its position from 1, and its value; or <see langword="null"/> after the last.</returns>
    public (string Key, MillerValue Value)? TakeNext()
    {
        int index = this.taken++;
        if (value.Kind == MillerValueKind.Map)
        {
            MillerMap map = value.MapValue;
            return index < map.Count ? (map.Names[index], map.Get(map.Names[index])) : null;
        }

        return index < value.ArrayValue.Count
            ? (this.taken.ToString(CultureInfo.InvariantCulture), value.ArrayValue[index])
            : null;
    }
}
