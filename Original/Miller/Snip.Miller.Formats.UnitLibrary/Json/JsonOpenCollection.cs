using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>An object or an array that <see cref="JsonValueParser"/> has read the start of but not the end.</summary>
/// <param name="isObject">Whether it is an object, not an array.</param>
internal sealed class JsonOpenCollection(bool isObject)
{
    private readonly MillerMap map = new();
    private readonly List<MillerValue> elements = [];

    /// <summary>Gets a value indicating whether it is an object, not an array.</summary>
    public bool IsObject => isObject;

    /// <summary>Gets the character that ends it.</summary>
    public char Closing => isObject ? '}' : ']';

    /// <summary>Gets or sets the key, in an object, of the value read next.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Adds the value read: under <see cref="Key"/>, replacing an earlier value there, or as the array's next element.</summary>
    /// <param name="value">The value.</param>
    public void Add(MillerValue value)
    {
        if (isObject)
        {
            this.map.Put(this.Key, value);
            return;
        }

        this.elements.Add(value);
    }

    /// <summary>Gives the whole collection, once its end is read.</summary>
    /// <returns>A map or an array.</returns>
    public MillerValue ToValue() => isObject ? MillerValue.FromMap(this.map) : MillerValue.FromArray(this.elements);
}
