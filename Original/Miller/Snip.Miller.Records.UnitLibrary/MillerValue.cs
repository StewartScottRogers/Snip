namespace Snip.Miller.Records;

/// <summary>
/// One Miller value: absent, empty, error, string, int, float, boolean, map, array, JSON null, bytes or funct. A
/// value inferred from text keeps that text and prints it back exactly as read; a computed number
/// prints as Miller formats it (<see cref="MillerNumberFormatter"/>).
/// </summary>
public sealed class MillerValue
{
    private static readonly string[] TypeNames = ["absent", "empty", "error", "string", "int", "float", "bool", "map", "array", "null", "bytes", "funct"];

    private readonly long intValue;
    private readonly double floatValue;
    private readonly MillerMap? mapValue;
    private readonly IReadOnlyList<MillerValue>? arrayValue;
    private readonly byte[]? bytesValue;
    private readonly object? payload; // The function of a funct, or the reason of an error that has one.
    private string? outputText;

    private MillerValue(MillerValueKind kind, string? outputText, long intValue = 0, double floatValue = 0, MillerMap? mapValue = null, IReadOnlyList<MillerValue>? arrayValue = null, byte[]? bytesValue = null, object? payload = null)
    {
        this.Kind = kind;
        this.outputText = outputText;
        this.intValue = intValue;
        this.floatValue = floatValue;
        this.mapValue = mapValue;
        this.arrayValue = arrayValue;
        this.bytesValue = bytesValue;
        this.payload = payload;
    }

    /// <summary>Gets the absent value: what reading a field the record lacks gives. It prints as nothing.</summary>
    public static MillerValue Absent { get; } = new(MillerValueKind.Absent, string.Empty);

    /// <summary>Gets the empty value: the empty string.</summary>
    public static MillerValue Empty { get; } = new(MillerValueKind.Empty, string.Empty);

    /// <summary>Gets the error value without a reason, which prints as <c>(error)</c>; <see cref="MillerError"/> makes errors with one.</summary>
    public static MillerValue Error { get; } = new(MillerValueKind.Error, "(error)");

    /// <summary>Gets JSON's null, which only reading JSON makes; it prints as <c>null</c> (mlr 6.24.0, <c>typeof</c> gives <c>null</c>).</summary>
    public static MillerValue Null { get; } = new(MillerValueKind.Null, "null");

    /// <summary>Gets the boolean true, which prints as <c>true</c>.</summary>
    public static MillerValue True { get; } = new(MillerValueKind.Boolean, "true", intValue: 1);

    /// <summary>Gets the boolean false, which prints as <c>false</c>.</summary>
    public static MillerValue False { get; } = new(MillerValueKind.Boolean, "false");

    /// <summary>Gets the value's type.</summary>
    public MillerValueKind Kind { get; }

    /// <summary>Gets the type's name as Miller's <c>typeof</c> gives it: <c>int</c>, <c>float</c>, <c>string</c> and so on.</summary>
    public string TypeName => TypeNames[(int)this.Kind];

    /// <summary>Gets a value indicating whether the value is an int or a float.</summary>
    public bool IsNumeric => this.Kind is MillerValueKind.Int or MillerValueKind.Float;

    /// <summary>Gets the int.</summary>
    /// <exception cref="InvalidOperationException">The value is not an int.</exception>
    public long IntValue => this.Kind == MillerValueKind.Int ? this.intValue : throw this.NotA(MillerValueKind.Int);

    /// <summary>Gets the float.</summary>
    /// <exception cref="InvalidOperationException">The value is not a float.</exception>
    public double FloatValue => this.Kind == MillerValueKind.Float ? this.floatValue : throw this.NotA(MillerValueKind.Float);

    /// <summary>Gets the boolean.</summary>
    /// <exception cref="InvalidOperationException">The value is not a boolean.</exception>
    public bool BooleanValue => this.Kind == MillerValueKind.Boolean ? this.intValue != 0 : throw this.NotA(MillerValueKind.Boolean);

    /// <summary>Gets the map.</summary>
    /// <exception cref="InvalidOperationException">The value is not a map.</exception>
    public MillerMap MapValue => this.mapValue ?? throw this.NotA(MillerValueKind.Map);

    /// <summary>Gets the array's elements.</summary>
    /// <exception cref="InvalidOperationException">The value is not an array.</exception>
    public IReadOnlyList<MillerValue> ArrayValue => this.arrayValue ?? throw this.NotA(MillerValueKind.Array);

    /// <summary>Gets the bytes, which the value never lets change.</summary>
    /// <exception cref="InvalidOperationException">The value is not bytes.</exception>
    public ReadOnlyMemory<byte> BytesValue => this.bytesValue ?? throw this.NotA(MillerValueKind.Bytes);

    /// <summary>Gets the function a funct value holds, which only the DSL evaluator that made it knows how to call.</summary>
    /// <exception cref="InvalidOperationException">The value is not a funct.</exception>
    public object FunctionValue => this.Kind == MillerValueKind.Function ? this.payload! : throw this.NotA(MillerValueKind.Function);

    /// <summary>
    /// Gets why the value is an error, as mlr 6.24.0's <c>-x</c> prints it, or <see langword="null"/> for an error without a reason and for
    /// any other value. Only a run that keeps the reasons (<see cref="MillerErrorReasons"/>) has them.
    /// </summary>
    public string? ErrorReason => this.Kind == MillerValueKind.Error ? (string?)this.payload : null;

    /// <summary>
    /// Gets the text Miller prints for the value: the text it was read from, a computed number as
    /// Miller formats it, <c>true</c> or <c>false</c>, nothing for absent, <c>(error)</c> for error
    /// and lowercase hex for bytes (nothing for no bytes).
    /// A float has the text the run's <see cref="MillerFloatOutputFormat"/> gives it, if that gives one: Go's <c>String()</c>.
    /// </summary>
    /// <exception cref="InvalidOperationException">The value is a map or an array, which the output format writes.</exception>
    public string OutputText =>
        this.Kind == MillerValueKind.Float && MillerFloatOutputFormat.CurrentFormatFloat is Func<double, string> formatFloat
            ? formatFloat(this.floatValue)
            : this.UnformattedText;

    /// <summary>
    /// Gets the text the value was read from whatever the run's <see cref="MillerFloatOutputFormat"/>, and <see cref="OutputText"/> for a
    /// value that was not read from text: Go's <c>OriginalString()</c>, which mlr counts lengths and distinct values with.
    /// </summary>
    /// <exception cref="InvalidOperationException">The value is a map or an array, which the output format writes.</exception>
    public string OriginalText => this.outputText ?? this.OutputText;

    private string UnformattedText => this.outputText ??= this.Kind switch
    {
        MillerValueKind.Int => MillerNumberFormatter.FormatInt(this.intValue),
        MillerValueKind.Float => MillerNumberFormatter.FormatFloat(this.floatValue),
        _ => throw new InvalidOperationException($"A {this.TypeName} has no single output text; the output format writes it."),
    };

    /// <summary>Infers a value from a field's text as mlr 6.24.0 does, with a leading-zero int read as a string.</summary>
    /// <param name="text">The field's text.</param>
    /// <returns>An empty, int, float or string value that prints back as <paramref name="text"/>.</returns>
    public static MillerValue InferFromText(string text) => InferFromText(text, leadingZeroIsOctal: false);

    /// <summary>Infers a value from a field's text as mlr 6.24.0 does.</summary>
    /// <param name="text">The field's text.</param>
    /// <param name="leadingZeroIsOctal">
    /// Whether a decimal int with a leading zero (<c>017</c>) is octal, as with mlr's <c>-O</c>,
    /// falling back to decimal when it has an 8 or 9; otherwise it is a string.
    /// </param>
    /// <returns>An empty, int, float or string value that prints back as <paramref name="text"/>.</returns>
    public static MillerValue InferFromText(string text, bool leadingZeroIsOctal)
    {
        ArgumentNullException.ThrowIfNull(text);
        return MillerTextInference.Infer(text, leadingZeroIsOctal);
    }

    /// <summary>Infers a value from a field's text as mlr 6.24.0 does with <c>-A</c>: what would be an int is the nearest float.</summary>
    /// <param name="text">The field's text.</param>
    /// <returns>An empty, float or string value that prints back as <paramref name="text"/>.</returns>
    public static MillerValue InferFromTextWithIntsAsFloats(string text)
    {
        MillerValue value = InferFromText(text);
        return value.Kind == MillerValueKind.Int ? FromInferredFloat(text, value.intValue) : value;
    }

    /// <summary>
    /// Gives a boolean for <c>true</c> and <c>false</c>, and what <paramref name="inferOther"/> gives for any other text: mlr 6.24.0's inference for text in
    /// a program or a verb's argument. A field's text is never a boolean.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="inferOther">Infers a value from any other text.</param>
    /// <returns>The value.</returns>
    public static MillerValue InferBooleanOr(string text, Func<string, MillerValue> inferOther)
    {
        ArgumentNullException.ThrowIfNull(inferOther);
        return text switch
        {
            "true" => True,
            "false" => False,
            _ => inferOther(text),
        };
    }

    /// <summary>Makes a string value without inference; the empty string gives <see cref="Empty"/>.</summary>
    /// <param name="text">The string.</param>
    /// <returns>The string value.</returns>
    public static MillerValue FromString(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Length == 0 ? Empty : new MillerValue(MillerValueKind.String, text);
    }

    /// <summary>Makes a computed int, which prints in decimal.</summary>
    /// <param name="value">The int.</param>
    /// <returns>The int value.</returns>
    public static MillerValue FromInt(long value) => new(MillerValueKind.Int, null, intValue: value);

    /// <summary>Makes a computed float, which prints as <see cref="MillerNumberFormatter.FormatFloat"/> formats it.</summary>
    /// <param name="value">The float.</param>
    /// <returns>The float value.</returns>
    public static MillerValue FromFloat(double value) => new(MillerValueKind.Float, null, floatValue: value);

    /// <summary>Gives <see cref="True"/> or <see cref="False"/>.</summary>
    /// <param name="value">The boolean.</param>
    /// <returns>The boolean value.</returns>
    public static MillerValue FromBoolean(bool value) => value ? True : False;

    /// <summary>Makes a map value holding <paramref name="map"/> itself, not a copy.</summary>
    /// <param name="map">The map.</param>
    /// <returns>The map value.</returns>
    public static MillerValue FromMap(MillerMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return new MillerValue(MillerValueKind.Map, null, mapValue: map);
    }

    /// <summary>Makes an array value holding <paramref name="elements"/> itself, not a copy.</summary>
    /// <param name="elements">The elements, in order.</param>
    /// <returns>The array value.</returns>
    public static MillerValue FromArray(IReadOnlyList<MillerValue> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);
        return new MillerValue(MillerValueKind.Array, null, arrayValue: elements);
    }

    /// <summary>
    /// Makes a bytes value holding a copy of <paramref name="bytes"/>; it prints as lowercase hex, as
    /// mlr 6.24.0 prints <c>bytes("abc")</c> as <c>616263</c>, and <c>typeof</c> gives <c>bytes</c>.
    /// </summary>
    /// <param name="bytes">The bytes, which may be none.</param>
    /// <returns>The bytes value.</returns>
    public static MillerValue FromBytes(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        return new MillerValue(MillerValueKind.Bytes, Convert.ToHexStringLower(bytes), bytesValue: [.. bytes]);
    }

    /// <summary>
    /// Makes a funct value, as mlr 6.24.0's DSL makes for a function literal or a named function read as a
    /// local: <c>typeof</c> gives <c>funct</c> and it prints as <paramref name="name"/>
    /// (<c>function-literal-000001</c> for a literal).
    /// </summary>
    /// <param name="function">The function, opaque to everything but the evaluator that made it.</param>
    /// <param name="name">The function's name.</param>
    /// <returns>The funct value.</returns>
    public static MillerValue FromFunction(object function, string name)
    {
        ArgumentNullException.ThrowIfNull(function);
        ArgumentNullException.ThrowIfNull(name);
        return new MillerValue(MillerValueKind.Function, name, payload: function);
    }

    /// <summary>Copies the value: a map or an array is copied all the way down, any other value is shared.</summary>
    /// <returns>A value that shares no map with this one.</returns>
    public MillerValue DeepCopy() => this.Kind is MillerValueKind.Map or MillerValueKind.Array ? NestedValueCopier.Copy(this) : this;

    /// <summary>Copies the value as <see cref="DeepCopy()"/> does, with every value in it that is neither a map nor an array converted.</summary>
    /// <param name="convertScalar">Gives what stands in the copy for such a value; it is called in no set order.</param>
    /// <returns>The copy, or the converted value itself when this one is neither a map nor an array.</returns>
    public MillerValue DeepCopy(Func<MillerValue, MillerValue> convertScalar)
    {
        ArgumentNullException.ThrowIfNull(convertScalar);
        return NestedValueCopier.Copy(this, convertScalar);
    }

    internal static MillerValue FromErrorReason(string reason) => new(MillerValueKind.Error, Error.OutputText, payload: reason);

    internal static MillerValue FromInferredInt(string text, long value) => new(MillerValueKind.Int, text, intValue: value);

    internal static MillerValue FromInferredFloat(string text, double value) => new(MillerValueKind.Float, text, floatValue: value);

    private InvalidOperationException NotA(MillerValueKind wanted) =>
        new($"The value is a {this.TypeName}, not a {TypeNames[(int)wanted]}.");
}
