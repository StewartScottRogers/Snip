namespace Snip.Miller.Records;

[TestClass]
public sealed class MillerValueTests
{
    [TestMethod]
    public void InferFromText_Number_PrintsBackAsRead()
    {
        MillerValue value = MillerValue.InferFromText("0x1F");

        Assert.AreEqual(MillerValueKind.Int, value.Kind);
        Assert.AreEqual("0x1F", value.OutputText);
    }

    [TestMethod]
    public void InferFromText_LeadingZeroIsOctal_ReadsOctal()
    {
        MillerValue value = MillerValue.InferFromText("017", leadingZeroIsOctal: true);

        Assert.AreEqual(15L, value.IntValue);
    }

    [TestMethod]
    public void InferFromText_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => MillerValue.InferFromText(null!, leadingZeroIsOctal: false));
    }

    [TestMethod]
    public void FromInt_Computed_PrintsInDecimal()
    {
        MillerValue value = MillerValue.FromInt(-16);

        Assert.AreEqual("-16", value.OutputText);
        Assert.AreEqual("int", value.TypeName);
        Assert.IsTrue(value.IsNumeric);
    }

    [TestMethod]
    public void FromFloat_Computed_PrintsAsMiller()
    {
        MillerValue value = MillerValue.FromFloat(7.0 / 2);

        Assert.AreEqual("3.5", value.OutputText);
        Assert.AreEqual(3.5, value.FloatValue);
        Assert.AreEqual("float", value.TypeName);
        Assert.IsTrue(value.IsNumeric);
    }

    [TestMethod]
    public void FromFloat_WholeNumber_PrintsWithoutPoint()
    {
        MillerValue value = MillerValue.FromFloat(6.0 / 2);

        Assert.AreEqual("3", value.OutputText);
    }

    [TestMethod]
    public void FromString_Text_IsStringWithoutInference()
    {
        MillerValue value = MillerValue.FromString("1");

        Assert.AreEqual(MillerValueKind.String, value.Kind);
        Assert.AreEqual("string", value.TypeName);
        Assert.IsFalse(value.IsNumeric);
        Assert.AreEqual("1", value.OutputText);
    }

    [TestMethod]
    public void Null_JsonNull_PrintsAndTypesAsNull()
    {
        MillerValue value = MillerValue.Null;

        Assert.AreEqual(MillerValueKind.Null, value.Kind);
        Assert.AreEqual("null", value.OutputText);
        Assert.AreEqual("null", value.TypeName);
        Assert.AreSame(value, value.DeepCopy());
    }

    [TestMethod]
    public void FromString_EmptyText_IsEmpty()
    {
        MillerValue value = MillerValue.FromString(string.Empty);

        Assert.AreSame(MillerValue.Empty, value);
        Assert.AreEqual("empty", value.TypeName);
    }

    [TestMethod]
    public void FromString_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => MillerValue.FromString(null!));
    }

    [TestMethod]
    public void FromBoolean_TrueAndFalse_AreBooleans()
    {
        MillerValue trueValue = MillerValue.FromBoolean(true);
        MillerValue falseValue = MillerValue.FromBoolean(false);

        Assert.IsTrue(trueValue.BooleanValue);
        Assert.IsFalse(falseValue.BooleanValue);
        Assert.AreEqual("true", trueValue.OutputText);
        Assert.AreEqual("false", falseValue.OutputText);
        Assert.AreEqual("boolean", trueValue.TypeName);
    }

    [TestMethod]
    public void Absent_PrintsNothing()
    {
        MillerValue value = MillerValue.Absent;

        Assert.AreEqual("absent", value.TypeName);
        Assert.AreEqual(string.Empty, value.OutputText);
    }

    [TestMethod]
    public void Error_PrintsError()
    {
        MillerValue value = MillerValue.Error;

        Assert.AreEqual("error", value.TypeName);
        Assert.AreEqual("(error)", value.OutputText);
    }

    [TestMethod]
    public void FromMap_Map_IsMapWithoutOutputText()
    {
        MillerMap map = new();

        MillerValue value = MillerValue.FromMap(map);

        Assert.AreSame(map, value.MapValue);
        Assert.AreEqual("map", value.TypeName);
        Assert.ThrowsExactly<InvalidOperationException>(() => value.OutputText);
    }

    [TestMethod]
    public void FromArray_Elements_IsArray()
    {
        MillerValue[] elements = [MillerValue.FromInt(1)];

        MillerValue value = MillerValue.FromArray(elements);

        Assert.AreSame(elements, value.ArrayValue);
        Assert.AreEqual("array", value.TypeName);
    }

    [TestMethod]
    public void FromMapAndFromArray_Null_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => MillerValue.FromMap(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => MillerValue.FromArray(null!));
    }

    [TestMethod]
    public void Accessors_WrongKind_Throw()
    {
        MillerValue value = MillerValue.FromString("x");

        Assert.ThrowsExactly<InvalidOperationException>(() => value.IntValue);
        Assert.ThrowsExactly<InvalidOperationException>(() => value.FloatValue);
        Assert.ThrowsExactly<InvalidOperationException>(() => value.BooleanValue);
        Assert.ThrowsExactly<InvalidOperationException>(() => value.MapValue);
        Assert.ThrowsExactly<InvalidOperationException>(() => value.ArrayValue);
    }

    [TestMethod]
    public void DeepCopy_MapInsideArray_SharesNoMap()
    {
        MillerMap inner = new();
        inner.Put("a", MillerValue.FromInt(1));
        MillerValue original = MillerValue.FromArray([MillerValue.FromMap(inner)]);

        MillerValue copy = original.DeepCopy();
        inner.Put("a", MillerValue.FromInt(2));

        Assert.AreEqual(1L, copy.ArrayValue[0].MapValue.Get("a").IntValue);
    }

    [TestMethod]
    public void DeepCopy_Scalar_IsSameValue()
    {
        MillerValue value = MillerValue.FromInt(1);

        Assert.AreSame(value, value.DeepCopy());
    }
}
