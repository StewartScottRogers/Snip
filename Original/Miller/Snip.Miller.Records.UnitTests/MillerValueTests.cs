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
    [DataRow("0x1F", MillerValueKind.Float, DisplayName = "hex int")]
    [DataRow("-0", MillerValueKind.Float, DisplayName = "minus zero")]
    [DataRow("1.50", MillerValueKind.Float, DisplayName = "float")]
    [DataRow("017", MillerValueKind.String, DisplayName = "leading zero")]
    [DataRow("abc", MillerValueKind.String, DisplayName = "text")]
    [DataRow("", MillerValueKind.Empty, DisplayName = "empty")]
    public void InferFromTextWithIntsAsFloats_Text_PrintsBackAsRead(string text, MillerValueKind expected)
    {
        MillerValue value = MillerValue.InferFromTextWithIntsAsFloats(text);

        Assert.AreEqual((expected, text), (value.Kind, value.OutputText));
    }

    [TestMethod]
    [DataRow("0xffffffffffffffff", -1.0, DisplayName = "64 bits of hex")]
    [DataRow("9007199254740993", 9007199254740992.0, DisplayName = "more digits than a float holds")]
    public void InferFromTextWithIntsAsFloats_Int_IsTheNearestFloat(string text, double expected) =>
        Assert.AreEqual(expected, MillerValue.InferFromTextWithIntsAsFloats(text).FloatValue);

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
    [DataRow("true", "bool")]
    [DataRow("false", "bool")]
    [DataRow("True", "string")]
    [DataRow("1", "int")]
    [DataRow("", "empty")]
    public void InferBooleanOr_Text_IsABooleanOnlyForTheTwoWords(string text, string expectedType)
    {
        MillerValue value = MillerValue.InferBooleanOr(text, MillerValue.InferFromText);

        Assert.AreEqual((expectedType, text), (value.TypeName, value.OutputText));
    }

    [TestMethod]
    public void InferBooleanOr_NullFunction_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => MillerValue.InferBooleanOr("true", null!));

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
        Assert.AreEqual("bool", trueValue.TypeName);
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

    [TestMethod]
    public void DeepCopy_WithConversion_ConvertsEveryScalarAndNothingElse()
    {
        MillerMap inner = new();
        inner.Put("a", MillerValue.FromInt(1));
        MillerValue original = MillerValue.FromArray([MillerValue.FromMap(inner), MillerValue.FromInt(2)]);

        MillerValue copy = original.DeepCopy(scalar => MillerValue.FromInt(scalar.IntValue * 10));

        Assert.AreEqual(10, copy.ArrayValue[0].MapValue.Get("a").IntValue);
        Assert.AreEqual(20, copy.ArrayValue[1].IntValue);
        Assert.AreEqual(1, inner.Get("a").IntValue);
        Assert.AreSame(MillerValue.True, MillerValue.Empty.DeepCopy(_ => MillerValue.True));
    }

    [TestMethod]
    public void FromBytes_Abc_TypesAsBytesAndPrintsLowercaseHex()
    {
        // mlr 6.24.0: print typeof(bytes("abc")) gives bytes; print bytes("abc") gives 616263.
        MillerValue value = MillerValue.FromBytes([0x61, 0x62, 0x63]);

        Assert.AreEqual(MillerValueKind.Bytes, value.Kind);
        Assert.AreEqual("bytes", value.TypeName);
        Assert.IsFalse(value.IsNumeric);
        Assert.AreEqual("616263", value.OutputText);
    }

    [TestMethod]
    public void FromBytes_HighByte_PrintsLowercaseHex()
    {
        // mlr 6.24.0: print bytes("A\xff") gives 41ff.
        MillerValue value = MillerValue.FromBytes([0x41, 0xFF]);

        Assert.AreEqual("41ff", value.OutputText);
    }

    [TestMethod]
    public void FromBytes_Empty_PrintsNothingButIsStillBytes()
    {
        // mlr 6.24.0: print bytes("") prints an empty line; typeof(bytes("")) gives bytes.
        MillerValue value = MillerValue.FromBytes([]);

        Assert.AreEqual(MillerValueKind.Bytes, value.Kind);
        Assert.AreEqual("bytes", value.TypeName);
        Assert.AreEqual(string.Empty, value.OutputText);
        Assert.AreEqual(0, value.BytesValue.Length);
    }

    [TestMethod]
    public void FromBytes_LaterChangeToSource_DoesNotChangeValue()
    {
        byte[] source = [0x68, 0x69];
        MillerValue value = MillerValue.FromBytes(source);

        source[0] = 0x00;

        CollectionAssert.AreEqual(new byte[] { 0x68, 0x69 }, value.BytesValue.ToArray());
        Assert.AreEqual("6869", value.OutputText);
    }

    [TestMethod]
    public void FromBytes_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => MillerValue.FromBytes(null!));
    }

    [TestMethod]
    public void BytesValue_NotBytes_Throws()
    {
        InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(() => MillerValue.FromString("hi").BytesValue);

        Assert.AreEqual("The value is a string, not a bytes.", exception.Message);
    }

    [TestMethod]
    public void DeepCopy_Bytes_IsSameValue()
    {
        MillerValue value = MillerValue.FromBytes([0x68, 0x69]);

        Assert.AreSame(value, value.DeepCopy());
    }

    [TestMethod]
    public void FromFunction_Literal_TypesAsFunctAndPrintsItsName()
    {
        // mlr 6.24.0: f = func(a) { return a }; print typeof(f); print f gives funct and function-literal-000001.
        object function = new();
        MillerValue value = MillerValue.FromFunction(function, "function-literal-000001");

        Assert.AreEqual(MillerValueKind.Function, value.Kind);
        Assert.AreEqual("funct", value.TypeName);
        Assert.IsFalse(value.IsNumeric);
        Assert.AreEqual("function-literal-000001", value.OutputText);
        Assert.AreSame(function, value.FunctionValue);
        Assert.AreSame(value, value.DeepCopy());
    }

    [TestMethod]
    public void FromFunction_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => MillerValue.FromFunction(null!, "f"));
        Assert.ThrowsExactly<ArgumentNullException>(() => MillerValue.FromFunction(new object(), null!));
    }

    [TestMethod]
    public void FunctionValue_NotFunct_Throws()
    {
        InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(() => MillerValue.FromString("hi").FunctionValue);

        Assert.AreEqual("The value is a string, not a funct.", exception.Message);
    }

    /// <summary>A copy that called itself for each level would end the process in a stack overflow.</summary>
    [TestMethod]
    public void DeepCopy_HundredThousandLevels_CopiesEveryLevel()
    {
        const int levels = 100_000;
        MillerValue value = MillerValue.FromInt(7);
        for (int level = 0; level < levels; level++)
        {
            MillerMap map = new();
            map.Put("b", value);
            value = MillerValue.FromArray([MillerValue.FromMap(map)]);
        }

        MillerValue copy = value.DeepCopy();

        for (int level = 0; level < levels; level++)
        {
            MillerMap copied = copy.ArrayValue.Single().MapValue;
            Assert.IsFalse(ReferenceEquals(value.ArrayValue[0].MapValue, copied));
            value = value.ArrayValue[0].MapValue.Get("b");
            copy = copied.Get("b");
        }

        Assert.AreEqual(7, copy.IntValue);
    }
}
