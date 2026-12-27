using Snip.Eza.Git.UnitTests.Objects;

namespace Snip.Eza.Git.Configuration;

/// <summary>What each file means was measured on eza 0.23.5 with <c>core.ignorecase</c>, whose effect a listing shows.</summary>
[TestClass]
public sealed class GitConfigurationTests
{
    [TestMethod]
    [DataRow("[core]\nignorecase = true", true)]
    [DataRow("[core] ignorecase = true", true)]
    [DataRow("[CORE]\r\n\tIgnoreCase\r\n", true)]
    [DataRow("[core]\nignorecase # yes\n", true)]
    [DataRow("[core]\nignorecase", true)]
    [DataRow("[core]\nignorecase = \"tr\"ue ; yes\n", true)]
    [DataRow("[core]\nignorecase = tr\\\nue\n", true)]
    [DataRow("[core]\nignorecase = on\n", true)]
    [DataRow("[core]\nignorecase = YES\n", true)]
    [DataRow("[core]\nignorecase = 2\n", true)]
    [DataRow("[core]\nignorecase = 0\n", false)]
    [DataRow("[core]\nignorecase = no\n", false)]
    [DataRow("[core]\nignorecase = off\n", false)]
    [DataRow("[core]\nignorecase = false   \n", false)]
    [DataRow("[core]\nignorecase =\n", false)]
    [DataRow("[core]\nignorecase = true\nignorecase = false\n", false)]
    [DataRow("[core \"x\"]\nignorecase = true\n", false)]
    [DataRow("[core.x]\nignorecase = true\n", false)]
    [DataRow("# [core]\n; more\n[other]\nignorecase = true\n", false)]
    [DataRow("", false)]
    public void IsOn_EachSpelling_IsReadAsEzaReadsIt(string text, bool expected)
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("config", text);

        Assert.AreEqual(expected, Read(repository, "config").IsOn("core", "ignorecase", defaultValue: false));
    }

    [TestMethod]
    [DataRow("[junk")]
    [DataRow("[]\n")]
    [DataRow("[a \"b]\n")]
    [DataRow("[a \"b\\")]
    [DataRow("junk\n")]
    [DataRow("ignorecase = true\n")]
    [DataRow("[core]\n1a = b\n")]
    [DataRow("[core]\n= b\n")]
    [DataRow("[core]\nname other\n")]
    [DataRow("[core]\nname = \"open\n")]
    [DataRow("[core]\nname = \\q\n")]
    [DataRow("[core]\nname = \\")]
    public void Read_MalformedFile_Throws(string text)
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("config", text);

        Assert.ThrowsExactly<InvalidDataException>(() => Read(repository, "config"));
    }

    [TestMethod]
    public void Find_QuotedNamesAndEscapes_AreTakenApart()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("config", "\uFEFF[Submodule \"A \\\"b\\\"/C\"]\n\tignore = \"a # b\\t\\n\\b\\\\\\\"\" \n");

        GitConfigurationEntry? entry = Read(repository, "config").Find("submodule", "A \"b\"/C", "ignore");

        Assert.AreEqual("a # b\t\n\b\\\"", entry?.Value);
    }

    [TestMethod]
    public void IsOn_NeitherTrueNorFalse_Throws()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("config", "[core]\nignorecase = junk\n");

        Assert.ThrowsExactly<InvalidDataException>(() => Read(repository, "config").IsOn("core", "ignorecase", defaultValue: true));
    }

    [TestMethod]
    public void Read_IncludedFiles_AreReadWhereTheyAreNamed()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("config", "[core]\nignorecase = false\n[include]\npath = more\npath = missing\npath =\npath\n");
        repository.WriteGitFile("more", "[core]\nignorecase = true\n[extensions]\nnoop = 1\n");

        GitConfiguration configuration = Read(repository, "config");

        Assert.IsTrue(configuration.IsOn("core", "ignorecase", defaultValue: false));
        CollectionAssert.AreEqual(new[] { "noop" }, configuration.NamesIn("extensions").ToArray());
    }

    [TestMethod]
    public void Read_IncludesInALoop_Throws()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("config", "[include]\npath = config\n");

        Assert.ThrowsExactly<InvalidDataException>(() => Read(repository, "config"));
    }

    [TestMethod]
    public void Read_ManyIncludesOfEachOther_ThrowsBeforeTheyMultiply()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("config", "[include]\n" + string.Concat(Enumerable.Repeat("path = leaf\n", 200)));
        repository.WriteGitFile("leaf", "[a]\nb = 1\n");

        Assert.ThrowsExactly<InvalidDataException>(() => Read(repository, "config"));
    }

    [TestMethod]
    public void Read_DirectoryMissingOrHeldFile_CountsAsEmpty()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("held", "[core]\nignorecase = true\n");
        using FileStream held = new(Path.Combine(repository.GitDirectory, "held"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        foreach (string name in new[] { "held", "missing", "." })
        {
            Assert.IsNull(Read(repository, name).Find("core", string.Empty, "ignorecase"), name);
        }
    }

    [TestMethod]
    public void ReadFromHome_IncludeStartingWithATilde_StartsInTheHomeDirectory()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("config", "[include]\npath = ~/more\n");
        repository.WriteGitFile("more", "[core]\nignorecase = true\n");

        GitConfiguration configuration = GitConfiguration.ReadFor(null, repository.GitDirectory, [Path.Combine(repository.GitDirectory, "config")]);

        Assert.IsTrue(configuration.IsOn("core", "ignorecase", defaultValue: false));
    }

    [TestMethod]
    [DataRow("[include \"x\"]\npath = more\n", false)]
    [DataRow("[other]\npath = more\n", false)]
    [DataRow("[includeIf \"onbranch:main\"]\npath = more\n", true)]
    [DataRow("[includeIf \"onbranch:other\"]\npath = more\n", false)]
    [DataRow("[includeIf]\npath = more\n", false)]
    [DataRow("[includeif.onbranch]\npath = more\n", false)]
    [DataRow("[includeIf \"onbranch:main\"]\npath\npath =\npath = missing\npath = more\n", true)]
    [DataRow("[includeIf \"onbranch:main\"]\npath = outer\n", true)]
    public void ReadFor_IncludeSections_FollowsThoseEzaFollows(string text, bool included)
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", "ref: refs/heads/main\n");
        repository.WriteGitFile("config", text);
        repository.WriteGitFile("outer", "[includeIf \"onbranch:main\"]\npath = more\n");
        repository.WriteGitFile("more", "[core]\nignorecase = true\n");

        GitConfiguration configuration = GitConfiguration.ReadFor(repository.Location, null, [Path.Combine(repository.GitDirectory, "config")]);

        Assert.AreEqual(included, configuration.IsOn("core", "ignorecase", defaultValue: false));
    }

    [TestMethod]
    public void ReadFor_MalformedFile_ThrowsOnlyWhenItsConditionHolds()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", "ref: refs/heads/main\n");
        repository.WriteGitFile("more", "[junk\n");
        repository.WriteGitFile("config", "[includeIf \"onbranch:other\"]\npath = more\n");
        string[] files = [Path.Combine(repository.GitDirectory, "config")];

        Assert.IsNull(GitConfiguration.ReadFor(repository.Location, null, files).Find("core", string.Empty, "ignorecase"));
        repository.WriteGitFile("config", "[includeIf \"onbranch:main\"]\npath = more\n");
        Assert.ThrowsExactly<InvalidDataException>(() => GitConfiguration.ReadFor(repository.Location, null, files));
    }

    [TestMethod]
    public void ReadFor_IncludeIfInALoop_Throws()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", "ref: refs/heads/main\n");
        repository.WriteGitFile("config", "[includeIf \"onbranch:main\"]\npath = config\n");

        Assert.ThrowsExactly<InvalidDataException>(
            () => GitConfiguration.ReadFor(repository.Location, null, [Path.Combine(repository.GitDirectory, "config")]));
    }

    [TestMethod]
    [DataRow("~", "/h", "/h")]
    [DataRow("~/a", "/h", "/h/a")]
    [DataRow("~a", "/h", "~a")]
    [DataRow("a/~", "/h", "a/~")]
    [DataRow("~/a", null, "~/a")]
    public void ExpandHome_OnlyALeadingTildeAloneOrBeforeASlash_IsTheHomeDirectory(string path, string? home, string expected) =>
        Assert.AreEqual(expected, GitConfiguration.ExpandHome(path, home));

    private static GitConfiguration Read(TemporaryGitRepository repository, string name) =>
        GitConfiguration.Read(Path.Combine(repository.GitDirectory, name));
}
