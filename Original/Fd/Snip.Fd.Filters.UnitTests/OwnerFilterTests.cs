namespace Snip.Fd.Filters.UnitTests;

// Expected values and messages measured from fd 10.5.2 (x86_64-unknown-linux-musl) on Linux.
[TestClass]
public sealed class OwnerFilterTests
{
    private static readonly FakeAccounts Accounts = new();

    [TestMethod]
    [DataRow("root", 0u)]
    [DataRow("alice", 1000u)]
    [DataRow("0", 0u)]
    [DataRow("1000", 1000u)]
    [DataRow("+0", 0u)]
    [DataRow("00", 0u)]
    [DataRow("4294967295", 4294967295u)]
    public void TryParse_User_ChecksUserIdOnly(string text, uint expectedId)
    {
        bool parsed = OwnerFilter.TryParse(text, Accounts, out OwnerFilter? filter, out string? error);

        Assert.IsTrue(parsed);
        Assert.IsNull(error);
        Assert.AreEqual(new OwnerFilter(new OwnerCheck(expectedId, false), null), filter);
    }

    [TestMethod]
    [DataRow(":staff", 20u)]
    [DataRow(":0", 0u)]
    public void TryParse_Group_ChecksGroupIdOnly(string text, uint expectedId)
    {
        bool parsed = OwnerFilter.TryParse(text, Accounts, out OwnerFilter? filter, out _);

        Assert.IsTrue(parsed);
        Assert.AreEqual(new OwnerFilter(null, new OwnerCheck(expectedId, false)), filter);
    }

    [TestMethod]
    public void TryParse_UserAndGroup_ChecksBoth()
    {
        bool parsed = OwnerFilter.TryParse("alice:staff", Accounts, out OwnerFilter? filter, out _);

        Assert.IsTrue(parsed);
        Assert.AreEqual(new OwnerFilter(new OwnerCheck(1000, false), new OwnerCheck(20, false)), filter);
    }

    [TestMethod]
    public void TryParse_Negated_ChecksIdsDiffer()
    {
        bool parsed = OwnerFilter.TryParse("!root:!0", Accounts, out OwnerFilter? filter, out _);

        Assert.IsTrue(parsed);
        Assert.AreEqual(new OwnerFilter(new OwnerCheck(0, true), new OwnerCheck(0, true)), filter);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(":")]
    public void TryParse_NothingToCheck_IsValidWithNoFilter(string text)
    {
        bool parsed = OwnerFilter.TryParse(text, Accounts, out OwnerFilter? filter, out string? error);

        Assert.IsTrue(parsed);
        Assert.IsNull(filter);
        Assert.IsNull(error);
    }

    [TestMethod]
    [DataRow("a:b:c", "more than one ':' present in owner string 'a:b:c'. See 'fd --help'.")]
    [DataRow("::", "more than one ':' present in owner string '::'. See 'fd --help'.")]
    [DataRow("nosuchuser", "'nosuchuser' is not a recognized user name")]
    [DataRow(":nosuchgrp", "'nosuchgrp' is not a recognized group name")]
    [DataRow("!", "'' is not a recognized user name")]
    [DataRow("!:", "'' is not a recognized user name")]
    [DataRow(":!", "'' is not a recognized group name")]
    [DataRow("!!0", "'!0' is not a recognized user name")]
    [DataRow(" 0", "' 0' is not a recognized user name")]
    [DataRow("0x0", "'0x0' is not a recognized user name")]
    [DataRow("-1", "'-1' is not a recognized user name")]
    [DataRow("+", "'+' is not a recognized user name")]
    [DataRow("4294967296", "'4294967296' is not a recognized user name")]
    [DataRow("alice:nosuchgrp", "'nosuchgrp' is not a recognized group name")]
    public void TryParse_Invalid_ReportsFdsReason(string text, string expectedError)
    {
        bool parsed = OwnerFilter.TryParse(text, Accounts, out OwnerFilter? filter, out string? error);

        Assert.IsFalse(parsed);
        Assert.IsNull(filter);
        Assert.AreEqual(expectedError, error);
    }

    [TestMethod]
    public void TryParse_NullArgument_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => OwnerFilter.TryParse(null!, Accounts, out _, out _));
        Assert.ThrowsExactly<ArgumentNullException>(() => OwnerFilter.TryParse("root", null!, out _, out _));
    }

    [TestMethod]
    [DataRow(1000u, 20u, true)]
    [DataRow(0u, 20u, false)]
    [DataRow(1000u, 0u, false)]
    public void IsMatch_UserAndGroup_NeedsBoth(uint userId, uint groupId, bool expected)
    {
        OwnerFilter filter = new(new OwnerCheck(1000, false), new OwnerCheck(20, false));

        Assert.AreEqual(expected, filter.IsMatch(FilterEntries.OwnedBy(userId, groupId)));
    }

    [TestMethod]
    public void IsMatch_GroupOnly_IgnoresUser()
    {
        OwnerFilter filter = new(null, new OwnerCheck(20, false));

        Assert.IsTrue(filter.IsMatch(FilterEntries.OwnedBy(12345, 20)));
    }

    [TestMethod]
    public void IsMatch_NullEntry_Throws()
    {
        OwnerFilter filter = new(null, null);

        Assert.ThrowsExactly<ArgumentNullException>(() => filter.IsMatch(null!));
    }

    [TestMethod]
    [DataRow(0u, false, true)]
    [DataRow(1u, false, false)]
    [DataRow(0u, true, false)]
    [DataRow(1u, true, true)]
    public void OwnerCheck_IsSatisfiedBy_ComparesId(uint ownerId, bool isNegated, bool expected)
    {
        Assert.AreEqual(expected, new OwnerCheck(0, isNegated).IsSatisfiedBy(ownerId));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void OwnerCheck_IsSatisfiedBy_UnknownOwner_Fails(bool isNegated)
    {
        Assert.IsFalse(new OwnerCheck(0, isNegated).IsSatisfiedBy(null));
    }

    /// <summary>An account database with users root (0) and alice (1000), groups root (0) and staff (20).</summary>
    private sealed class FakeAccounts : IAccountLookup
    {
        private static readonly Dictionary<string, uint> Users = new(StringComparer.Ordinal) { ["root"] = 0, ["alice"] = 1000 };

        private static readonly Dictionary<string, uint> Groups = new(StringComparer.Ordinal) { ["root"] = 0, ["staff"] = 20 };

        public bool TryGetUserId(string name, out uint userId) => Users.TryGetValue(name, out userId);

        public bool TryGetGroupId(string name, out uint groupId) => Groups.TryGetValue(name, out groupId);
    }
}
