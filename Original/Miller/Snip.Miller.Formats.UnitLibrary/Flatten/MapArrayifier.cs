using System.Globalization;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Flatten;

/// <summary>
/// Turns every map whose keys run 1, 2, 3 ... into an array, inside a value and at its top, however deeply it nests:
/// the maps and arrays to visit are on the heap, not the call stack.
/// </summary>
internal static class MapArrayifier
{
    /// <summary>Converts a value. Maps inside it that stay maps are changed in place, so the caller must own the value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The converted value.</returns>
    public static MillerValue Arrayify(MillerValue value)
    {
        MillerValue[] top = [value];
        List<Place> places = [];
        AddCollection(places, value, converted => top[0] = converted);
        for (int index = 0; index < places.Count; index++)
        {
            AddChildren(places, places[index]);
        }

        // A collection is listed before those inside it, so going back each is converted after its children.
        for (int index = places.Count - 1; index >= 0; index--)
        {
            places[index].Replace(Converted(places[index]));
        }

        return top[0];
    }

    private static void AddChildren(List<Place> places, Place place)
    {
        if (place.Elements is not null)
        {
            for (int index = 0; index < place.Elements.Length; index++)
            {
                int position = index;
                AddCollection(places, place.Elements[index], converted => place.Elements[position] = converted);
            }

            return;
        }

        MillerMap map = place.Value.MapValue;
        foreach (string name in map.Names)
        {
            AddCollection(places, map.Get(name), converted => map.Put(name, converted));
        }
    }

    private static void AddCollection(List<Place> places, MillerValue value, Action<MillerValue> replace)
    {
        if (value.Kind is MillerValueKind.Map or MillerValueKind.Array)
        {
            places.Add(new Place(value, value.Kind == MillerValueKind.Array ? [.. value.ArrayValue] : null, replace));
        }
    }

    private static MillerValue Converted(Place place)
    {
        if (place.Elements is not null)
        {
            return MillerValue.FromArray(place.Elements);
        }

        MillerMap map = place.Value.MapValue;
        return map.Count > 0 && IsNumberedFromOne(map.Names) ? MillerValue.FromArray([.. map.Select(field => field.Value)]) : place.Value;
    }

    private static bool IsNumberedFromOne(IReadOnlyList<string> names)
    {
        for (int index = 0; index < names.Count; index++)
        {
            if (names[index] != (index + 1).ToString(CultureInfo.InvariantCulture))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Where a map or an array was found.</summary>
    /// <param name="Value">The map or the array.</param>
    /// <param name="Elements">A copy of an array's elements, to be converted; <see langword="null"/> for a map.</param>
    /// <param name="Replace">Puts the converted value in its place.</param>
    private sealed record Place(MillerValue Value, MillerValue[]? Elements, Action<MillerValue> Replace);
}
