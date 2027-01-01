namespace Snip.UserSettings;

[TestClass]
public sealed class UserSettingsGateTests
{
    public required TestContext TestContext { get; set; }

    [TestMethod]
    [DataRow("BAT_THEME")]
    [DataRow("BLOCK_SIZE")]
    [DataRow("EXA_COLORS")]
    [DataRow("EZA_STRICT")]
    [DataRow("FZF_DEFAULT_COMMAND")]
    [DataRow("GDU_COMPLETION_DESCRIPTIONS")]
    [DataRow("JQ_COLORS")]
    [DataRow("LANG")]
    [DataRow("LC_ALL")]
    [DataRow("LC_TIME")]
    [DataRow("MLRRC")]
    [DataRow("MLR_KEY_COLOR")]
    [DataRow("PAGER")]
    [DataRow("PYTHONIOENCODING")]
    [DataRow("RIPGREP_CONFIG_PATH")]
    public void WithoutIgnoredSettings_VariableOfAnOption_IsUnsetOnlyWhileIgnoring(string name)
    {
        Func<string, string?> read = UserSettingsGate.WithoutIgnoredSettings(asked => $"value of {asked}");

        string? before = read(name);
        string? during;
        using (UserSettingsGate.StartIgnoring())
        {
            during = read(name);
        }

        Assert.AreEqual($"value of {name}", before);
        Assert.IsNull(during);
        Assert.AreEqual($"value of {name}", read(name));
    }

    [TestMethod]
    [DataRow("HOME")]
    [DataRow("TZ")]
    [DataRow("XDG_CONFIG_HOME")]
    [DataRow("GIT_CONFIG_GLOBAL")]
    [DataRow("MY_BAT_THEME")]
    public void WithoutIgnoredSettings_AnyOtherVariable_IsReadWhileIgnoring(string name)
    {
        using IDisposable ignoring = UserSettingsGate.StartIgnoring();

        Assert.AreEqual("value", UserSettingsGate.WithoutIgnoredSettings(_ => "value")(name));
    }

    [TestMethod]
    public void ReadVariable_VariableOfTheProcess_IsReadWhetherIgnoringOrNot()
    {
        string? path = Environment.GetEnvironmentVariable("PATH");

        Assert.IsNotNull(path);
        Assert.AreEqual(path, UserSettingsGate.ReadVariable("PATH"));
        using IDisposable ignoring = UserSettingsGate.StartIgnoring();
        Assert.AreEqual(path, UserSettingsGate.ReadVariable("PATH"));
        Assert.IsNull(UserSettingsGate.ReadVariable("COLUMNS"));
    }

    [TestMethod]
    public void StartIgnoring_InsideAnother_EndsOnlyWithTheOuterOne()
    {
        using (UserSettingsGate.StartIgnoring())
        {
            UserSettingsGate.StartIgnoring().Dispose();
            Assert.IsTrue(UserSettingsGate.IsIgnoring);
        }

        Assert.IsFalse(UserSettingsGate.IsIgnoring);
    }

    [TestMethod]
    public async Task StartIgnoring_TaskStartedInsideAndOneStartedBefore_OnlyTheFirstIgnores()
    {
        TaskCompletionSource isIgnoring = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<bool> before = Task.Run(async () =>
        {
            await isIgnoring.Task;
            return UserSettingsGate.IsIgnoring;
        }, TestContext.CancellationToken);

        using IDisposable ignoring = UserSettingsGate.StartIgnoring();
        bool inside = await Task.Run(() => UserSettingsGate.IsIgnoring, TestContext.CancellationToken);
        isIgnoring.SetResult();

        Assert.IsTrue(inside);
        Assert.IsFalse(await before);
    }
}
