using static Snip.Jq.Options.JqOptionsTestSupport;

namespace Snip.Jq.Options;

[TestClass]
public sealed class JqUsageTextTests
{
    [TestMethod]
    public void Help_WindowsBuild_IsTheMeasuredTextWithTheBinaryOption()
    {
        string help = JqUsageText.Help(includeBinaryOption: true);

        Assert.AreEqual(Measured("help-windows.txt"), help);
    }

    [TestMethod]
    public void Help_LinuxAndMacOSBuilds_LeaveOutTheBinaryOption()
    {
        string help = JqUsageText.Help(includeBinaryOption: false);

        Assert.AreEqual(Measured("help-linux-macos.txt"), help);
        Assert.DoesNotContain("--binary", help);
    }

    [TestMethod]
    public void ShortUsage_IsTheHelpHeaderAndAPointerToHelp()
    {
        string header = JqUsageText.Help(includeBinaryOption: false).Split("Command options:")[0];

        string expected = header + "For listing the command options, use jq --help.\n";

        string shortUsage = JqUsageText.ShortUsage;

        Assert.AreEqual(expected, shortUsage);
    }

    [TestMethod]
    public void Version_IsJq182()
    {
        Assert.AreEqual("jq-1.8.2\n", JqUsageText.Version);
    }

    [TestMethod]
    public void UsageErrorFooter_IsDiesTwoLines()
    {
        Assert.AreEqual(
            "Use jq --help for help with command-line options,\nor see the jq manpage, or online docs at https://jqlang.org\n",
            JqUsageText.UsageErrorFooter);
    }

    [TestMethod]
    [DataRow("win-x64", "--disable-docs --with-oniguruma=builtin --disable-shared --enable-static --enable-all-static 'CFLAGS=-O2 -pthread -fstack-protector-all -Wl,--stack,8388608' LDFLAGS=-s")]
    [DataRow("win-arm64", "--disable-docs --with-oniguruma=builtin --disable-shared --enable-static --enable-all-static 'CFLAGS=-O2 -pthread -fstack-protector-all -Wl,--stack,8388608' LDFLAGS=-s")]
    [DataRow("linux-x64", "--host=x86_64-linux-gnu --disable-docs --with-oniguruma=builtin --enable-static --enable-all-static 'CFLAGS=-O2 -pthread -fstack-protector-all' host_alias=x86_64-linux-gnu CC=x86_64-linux-gnu-gcc LDFLAGS=-s CPP=x86_64-linux-gnu-cpp")]
    [DataRow("linux-musl-arm64", "--host=aarch64-linux-gnu --disable-docs --with-oniguruma=builtin --enable-static --enable-all-static 'CFLAGS=-O2 -pthread -fstack-protector-all' host_alias=aarch64-linux-gnu CC=aarch64-linux-gnu-gcc LDFLAGS=-s CPP=aarch64-linux-gnu-cpp")]
    [DataRow("osx-x64", "--host=x86_64-apple-darwin23.6.0 --disable-docs --with-oniguruma=builtin --disable-shared --enable-static --enable-all-static 'CFLAGS=-O2 -pthread -fstack-protector-all' host_alias=x86_64-apple-darwin23.6.0 'CC=clang -target x86_64-apple-darwin23.6.0' LDFLAGS=-dead_strip")]
    [DataRow("osx-arm64", "--host=arm64-apple-darwin23.6.0 --disable-docs --with-oniguruma=builtin --disable-shared --enable-static --enable-all-static 'CFLAGS=-O2 -pthread -fstack-protector-all' host_alias=arm64-apple-darwin23.6.0 'CC=clang -target arm64-apple-darwin23.6.0' LDFLAGS=-dead_strip")]
    [DataRow("freebsd-x64", "--host=x86_64-linux-gnu --disable-docs --with-oniguruma=builtin --enable-static --enable-all-static 'CFLAGS=-O2 -pthread -fstack-protector-all' host_alias=x86_64-linux-gnu CC=x86_64-linux-gnu-gcc LDFLAGS=-s CPP=x86_64-linux-gnu-cpp")]
    public void BuildConfiguration_RuntimeIdentifier_IsThatReleaseBinarysLine(string runtimeIdentifier, string expected)
    {
        string configuration = JqUsageText.BuildConfiguration(runtimeIdentifier);

        Assert.AreEqual(expected + "\n", configuration);
    }

    [TestMethod]
    public void BuildConfiguration_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqUsageText.BuildConfiguration(null!));
    }
}
