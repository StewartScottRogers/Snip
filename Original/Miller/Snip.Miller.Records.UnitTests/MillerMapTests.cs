namespace Snip.Miller.Records;

[TestClass]
public sealed class MillerMapTests
{
    private static MillerMap MapOf(params string[] namesAndValues)
    {
        MillerMap map = new();
        for (int i = 0; i < namesAndValues.Length; i += 2)
        {
            map.Put(namesAndValues[i], MillerValue.InferFromText(namesAndValues[i + 1]));
        }

        return map;
    }

    private static string Show(MillerMap map) => string.Join(",", map.Select(field => field.Key + "=" + field.Value.OutputText));

    /// <summary>Measured: <c>echo a=1,b=2,c=3 | mlr put '$b=9;$d=4'</c> gives <c>a=1,b=9,c=3,d=4</c>.</summary>
    [TestMethod]
    public void Put_PresentAndNewNames_ReplacesInPlaceAndAppends()
    {
        MillerMap map = MapOf("a", "1", "b", "2", "c", "3");

        map.Put("b", MillerValue.InferFromText("9"));
        map.Put("d", MillerValue.InferFromText("4"));

        Assert.AreEqual("a=1,b=9,c=3,d=4", Show(map));
        Assert.HasCount(4, map);
        Assert.AreEqual(4, map.Count);
    }

    /// <summary>Measured: <c>echo a=1,b=2,c=3 | mlr put '$*=mapexcept($*,"b"); $b=5'</c> gives <c>a=1,c=3,b=5</c>.</summary>
    [TestMethod]
    public void Remove_ThenPut_PutsAtEnd()
    {
        MillerMap map = MapOf("a", "1", "b", "2", "c", "3");

        bool removed = map.Remove("b");
        map.Put("b", MillerValue.InferFromText("5"));

        Assert.IsTrue(removed);
        Assert.AreEqual("a=1,c=3,b=5", Show(map));
    }

    [TestMethod]
    public void Remove_MissingName_ReturnsFalse()
    {
        MillerMap map = MapOf("a", "1");

        bool removed = map.Remove("z");

        Assert.IsFalse(removed);
        Assert.AreEqual("a=1", Show(map));
    }

    /// <summary>Measured: <c>echo a=1,b=2,c=3 | mlr rename a,c</c> gives <c>b=2,c=1</c>.</summary>
    [TestMethod]
    public void Rename_ToPresentName_ThatFieldTakesTheValueInItsPlace()
    {
        MillerMap map = MapOf("a", "1", "b", "2", "c", "3");

        map.Rename("a", "c");

        Assert.AreEqual("b=2,c=1", Show(map));
    }

    /// <summary>Measured: <c>echo a=1,b=2,c=3 | mlr rename c,a</c> gives <c>a=3,b=2</c>.</summary>
    [TestMethod]
    public void Rename_LaterToEarlierPresentName_KeepsEarlierPlace()
    {
        MillerMap map = MapOf("a", "1", "b", "2", "c", "3");

        map.Rename("c", "a");

        Assert.AreEqual("a=3,b=2", Show(map));
    }

    [TestMethod]
    public void Rename_ToNewName_RenamesInPlace()
    {
        MillerMap map = MapOf("a", "1", "b", "2", "c", "3");

        map.Rename("b", "x");

        Assert.AreEqual("a=1,x=2,c=3", Show(map));
        Assert.IsFalse(map.Contains("b"));
        Assert.IsTrue(map.Contains("x"));
    }

    /// <summary>Measured: <c>echo a=1,b=2 | mlr rename a,a</c> gives <c>b=2</c>.</summary>
    [TestMethod]
    public void Rename_ToOwnName_RemovesField()
    {
        MillerMap map = MapOf("a", "1", "b", "2");

        map.Rename("a", "a");

        Assert.AreEqual("b=2", Show(map));
    }

    [TestMethod]
    public void Rename_MissingName_ChangesNothing()
    {
        MillerMap map = MapOf("a", "1");

        map.Rename("z", "a");

        Assert.AreEqual("a=1", Show(map));
    }

    [TestMethod]
    public void PutAtStart_NewName_GoesFirst()
    {
        MillerMap map = MapOf("a", "1");

        map.PutAtStart("n", MillerValue.FromInt(1));

        Assert.AreEqual("n=1,a=1", Show(map));
    }

    /// <summary>Measured: <c>echo a=1,n=5 | mlr cat -n</c> gives <c>a=1,n=1</c>.</summary>
    [TestMethod]
    public void PutAtStart_PresentName_ReplacesInPlace()
    {
        MillerMap map = MapOf("a", "1", "n", "5");

        map.PutAtStart("n", MillerValue.FromInt(1));

        Assert.AreEqual("a=1,n=1", Show(map));
    }

    [TestMethod]
    public void PutAndPutAtStart_NullValue_Throw()
    {
        MillerMap map = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => map.Put("a", null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => map.PutAtStart("a", null!));
    }

    [TestMethod]
    public void Get_MissingName_IsAbsent()
    {
        MillerMap map = MapOf("a", "1");

        Assert.AreSame(MillerValue.Absent, map.Get("z"));
        Assert.AreEqual("1", map.Get("a").OutputText);
    }

    [TestMethod]
    public void Names_AfterPuts_InInsertionOrder()
    {
        MillerMap map = MapOf("z", "1", "a", "2", "m", "3");

        CollectionAssert.AreEqual(new[] { "z", "a", "m" }, map.Names.ToArray());
    }

    [TestMethod]
    public void Copy_NestedMap_SharesNoMap()
    {
        MillerMap inner = MapOf("x", "1");
        MillerMap outer = MapOf("a", "1");
        outer.Put("m", MillerValue.FromMap(inner));

        MillerMap copy = outer.Copy();
        inner.Put("x", MillerValue.FromInt(2));
        outer.Put("a", MillerValue.FromInt(9));

        Assert.AreEqual("1", copy.Get("a").OutputText);
        Assert.AreEqual("1", copy.Get("m").MapValue.Get("x").OutputText);
        CollectionAssert.AreEqual(new[] { "a", "m" }, copy.Names.ToArray());
    }

    [TestMethod]
    public void GetEnumerator_NonGeneric_EnumeratesInOrder()
    {
        System.Collections.IEnumerable map = MapOf("a", "1", "b", "2");
        List<string> names = [];

        foreach (KeyValuePair<string, MillerValue> field in map)
        {
            names.Add(field.Key);
        }

        CollectionAssert.AreEqual(new[] { "a", "b" }, names);
    }
}
