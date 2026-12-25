using Snip.Bat.Syntax.Selection.Mapping;

namespace Snip.Bat;

/// <summary>The languages of files bat maps on Linux or macOS alone. The outputs are the pinned bat 0.27.0's on Linux x64, measured
/// 2026-12-24.</summary>
public sealed partial class BatCommandTests
{
    [TestMethod]
    [DataRow("Apache Conf", ".htpasswd,.HTPASSWD,httpd.conf,/etc/apache2/**/*.conf,/etc/apache2/sites-*/**/*,/etc/httpd/conf/**/*.conf")]
    [DataRow("Bourne Again Shell (bash)", "eclass,**/bat/config,*.ksh,*.kshrc,/etc/os-release,/usr/lib/os-release,/etc/initrd-release,"
        + "/usr/lib/extension-release.d/extension-release.*,/etc/profile,bashrc,*.bashrc,bash_profile,*.bash_profile,bash_login,*.bash_login,"
        + "bash_logout,*.bash_logout,zshrc,*.zshrc,zprofile,*.zprofile,zlogin,*.zlogin,zlogout,*.zlogout,zshenv,*.zshenv")]
    [DataRow("Email", "eml,msg,mbx,mboxz,/var/spool/mail/*,/var/mail/*")]
    [DataRow("nginx", "nginx.conf,mime.types,/etc/nginx/**/*.conf,/etc/nginx/sites-*/**/*")]
    [DataRow("TOML", "uv.lock,/usr/share/containers/**/*.conf,/etc/containers/**/*.conf,/h/.config/containers/**/*.conf,/x/containers/**/*.conf")]
    [DataRow("YAML", ".clang-tidy,.eslintrc,fish_history,**/.kube/config,/etc/kubernetes/*.conf,.prettierrc,.yamllint,**/yamllint/config")]
    public void Run_ListLanguagesOnLinux_EndsTheLineWithBatsLinuxGlobs(string language, string ending)
    {
        BatTestSystem system = new() { MappingPlatform = MappingPlatform.Linux };
        system.Variables["HOME"] = "/h";
        system.Variables["XDG_CONFIG_HOME"] = "/x";

        string line = system.Run("--list-languages").Output.Split('\n').Single(line => line.StartsWith(language + ":", StringComparison.Ordinal));

        Assert.EndsWith(ending, line);
    }

    [TestMethod]
    public void Run_KornShellFileOnLinux_IsColouredAsBash()
    {
        const string text = "\u001b[38;2;255;255;255m";
        const string keyword = "\u001b[38;2;249;38;114m";
        const string space = $"{text} {Reset}";
        BatTestSystem system = KornShell(MappingPlatform.Linux);

        BatRunResult result = system.Run("-f", "--style=plain", "a.ksh");

        string expected = $"{keyword}if{Reset}{space}{text}true{Reset}{keyword};{Reset}{space}{keyword}then{Reset}{space}\u001b[38;2;102;217;239mecho{Reset}{space}"
            + $"{text}\"{Reset}{text}${Reset}{text}x{Reset}{text}\"{Reset}{keyword};{Reset}{space}{keyword}fi{Reset}\n";
        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), result);
    }

    [TestMethod]
    public void Run_KornShellFileOnWindows_IsPlainText()
    {
        BatRunResult result = KornShell(MappingPlatform.Windows).Run("-f", "--style=plain", "a.ksh");

        Assert.AreEqual(new BatRunResult(0, $"{TrueColourText}if true; then echo \"$x\"; fi{Reset}\n", string.Empty), result);
    }

    private static BatTestSystem KornShell(MappingPlatform platform)
    {
        BatTestSystem system = new() { MappingPlatform = platform };
        system.Variables["COLORTERM"] = "truecolor";
        system.Files["a.ksh"] = "if true; then echo \"$x\"; fi\n"u8.ToArray();
        return system;
    }
}
