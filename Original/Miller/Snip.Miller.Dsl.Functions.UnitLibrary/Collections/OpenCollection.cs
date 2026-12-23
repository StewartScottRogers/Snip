using System.Globalization;

namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

/// <summary>
/// A map or an array that a walk is part-way through, and the item it is at. A walk keeps these on a stack of its own,
/// since one that called itself for each level would end the process in a stack overflow, which nothing can catch.
/// </summary>
internal sealed class OpenCollection
{
    private readonly MillerMap? map;
    private readonly IReadOnlyList<MillerValue> elements;

    /// <summary>Initializes a new instance of the <see cref="OpenCollection"/> class, before its first item.</summary>
    /// <param name="collection">The map or the array.</param>
    /// <param name="nameLength">The length of the name that leads to it, for a walk that joins keys into names.</param>
    public OpenCollection(MillerValue collection, int nameLength = 0)
    {
        this.map = collection.Kind == MillerValueKind.Map ? collection.MapValue : null;
        this.elements = this.map is null ? collection.ArrayValue : [];
        this.NameLength = nameLength;
    }

    /// <summary>Gets a value indicating whether it is a map, not an array.</summary>
    public bool IsMap => this.map is not null;

    /// <summary>Gets the length of the name that leads to the collection.</summary>
    public int NameLength { get; }

    /// <summary>Gets how many items were taken.</summary>
    public int Taken { get; private set; }

    /// <summary>Gets the key of the item taken last: a map's field name, or an array's position from 1.</summary>
    public string Key => this.map is null ? this.Taken.ToString(CultureInfo.InvariantCulture) : this.map.Names[this.Taken - 1];

    /// <summary>Takes the next item.</summary>
    /// <returns>The item's value, or <see langword="null"/> after the last.</returns>
    public MillerValue? TakeNext()
    {
        if (this.Taken == (this.map?.Count ?? this.elements.Count))
        {
            return null;
        }

        this.Taken++;
        return this.map is null ? this.elements[this.Taken - 1] : this.map.Get(this.Key);
    }
}
