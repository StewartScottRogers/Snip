namespace Snip.Fzf.Options;

/// <summary>The interactive options' values, each message measured on the pinned fzf 0.76.0 (exit code 2).</summary>
[TestClass]
public sealed class FzfInteractiveValueTests
{
    private const string BorderMessage = "invalid border style (expected: rounded|sharp|bold|block|thinblock|double|dashed|horizontal|vertical|top|bottom|left|right|line|inline|none)";
    private const string PopupMessage = " (expected: [center|top|bottom|left|right][,SIZE[%]][,SIZE[%]][,border-native])";

    private static FzfOptionsParseResult Parse(params string[] arguments) =>
        FzfOptionsParser.Parse(arguments, _ => null, path => throw new AssertFailedException(path), path => path is "src" or "docs");

    [TestMethod]
    [DataRow("invalid color specification: zz", "--color=zz")]
    [DataRow("invalid color specification: yy", "--color=ZZ,yy")]
    [DataRow("invalid color specification: fg:999", "--color=fg:999")]
    [DataRow("invalid color specification: fg", "--color=fg")]
    [DataRow("invalid color specification: hl", "--color=fg:1,hl")]
    [DataRow("invalid color specification: bold:fg", "--color=bold:fg")]
    [DataRow("invalid color specification: 16:", "--color=bw,16:")]
    [DataRow("invalid color specification: fg:-2", "--color=fg:-2")]
    [DataRow("invalid color specification: fg:256", "--color=fg:256")]
    [DataRow("not a valid number: -nan", "--margin=-nan%")]
    [DataRow("invalid color specification: fg:x:y", "--color=fg:bold,fg:x:y")]
    [DataRow("unsupported style preset: zz", "--style=zz")]
    [DataRow("unsupported style preset: FULL", "--style=FULL")]
    [DataRow(BorderMessage, "--style=full:zz")]
    [DataRow("invalid popup option: zz" + PopupMessage, "--popup=zz")]
    [DataRow("invalid popup option: zz" + PopupMessage, "--tmux=zz")]
    [DataRow("invalid popup option: " + PopupMessage, "--popup=")]
    [DataRow("invalid popup option: a,b,c,d,e" + PopupMessage, "--popup=a,b,c,d,e")]
    [DataRow("invalid popup option: top,200%" + PopupMessage, "--popup=top,200%")]
    [DataRow("invalid popup option: left,10,x" + PopupMessage, "--popup=left,10,x")]
    [DataRow("not a valid integer: zz", "--margin=zz")]
    [DataRow("not a valid integer: zz", "--padding=zz")]
    [DataRow("not a valid integer: x", "--padding=1,x")]
    [DataRow("invalid margin: 1,2,3,4,5", "--margin=1,2,3,4,5")]
    [DataRow("margin too large (max: 49%)", "--margin=50%")]
    [DataRow("margin must be non-negative", "--margin=-1")]
    [DataRow("padding must be non-negative", "--padding=-1%")]
    [DataRow("margin (without %) must be a non-negative integer", "--margin=1.5")]
    [DataRow("not a valid number: x", "--margin=x%")]
    [DataRow("margin too large (max: 49%)", "--margin=inf%")]
    [DataRow("margin must be non-negative", "--margin=-Infinity%")]
    [DataRow(BorderMessage, "--border=zz")]
    [DataRow(BorderMessage, "--border=")]
    [DataRow(BorderMessage, "--list-border=zz")]
    [DataRow(BorderMessage, "--input-border=zz")]
    [DataRow(BorderMessage, "--preview-border=zz")]
    [DataRow(BorderMessage, "--header-border=zz")]
    [DataRow(BorderMessage, "--header-lines-border=zz")]
    [DataRow(BorderMessage, "--footer-border=zz")]
    [DataRow("list border cannot be 'line'", "--list-border=line")]
    [DataRow("invalid info style (expected: default|right|hidden|inline[-right][:PREFIX])", "--info=zz")]
    [DataRow("invalid info style (expected: default|right|hidden|inline[-right][:PREFIX])", "--info=Right")]
    [DataRow("invalid preview window option: zz", "--preview-window=zz")]
    [DataRow("invalid preview window option: <0(up)", "--preview-window=<0(up)")]
    [DataRow("invalid preview window option: zz", "--preview-window=<5(zz)")]
    [DataRow("invalid preview window option: ~x", "--preview-window=~x")]
    [DataRow("window size too large (max: 99%)", "--preview-window=200%")]
    [DataRow("not a valid integer: 99999999999999999999", "--preview-window=~99999999999999999999")]
    [DataRow("not a valid integer: 99999999999999999999", "--preview-window=<99999999999999999999(up)")]
    [DataRow("not a valid integer: 99999999999999999999", "--preview-window=99999999999999999999")]
    [DataRow("invalid walker option: zz", "--walker=zz")]
    [DataRow("invalid walker option: zz", "--walker=File,zz")]
    [DataRow("at least one of 'file' or 'dir' should be specified", "--walker=hidden")]
    [DataRow("at least one of 'file' or 'dir' should be specified", "--walker=")]
    [DataRow("invalid listen port: zz", "--listen=zz")]
    [DataRow("invalid listen port: 99999", "--listen=:99999")]
    [DataRow("invalid listen port: ", "--listen-unsafe=host:")]
    [DataRow("invalid listen address: a:b:c", "--listen=a:b:c")]
    [DataRow("gutter display width should be 1", "--gutter=zz")]
    [DataRow("gutter display width should be 1", "--gutter=")]
    [DataRow("gutter display width should be 1", "--gutter=中")]
    [DataRow("gutter display width should be 1", "--gutter-raw=xx")]
    [DataRow("pointer display width should be up to 2", "--pointer=abc")]
    [DataRow("marker display width should be up to 2", "--marker=中中")]
    [DataRow("invalid total marker width: 2 (expected: 0, 3 or 6)", "--marker-multi-line=zz")]
    [DataRow("invalid total marker width: 0 (expected: 0, 3 or 6)", "--marker-multi-line=\u0301")]
    [DataRow("no directory specified", "--walker-root", "a", "b")]
    [DataRow("unknown option: b", "--walker-root", "src", "b")]
    public void Parse_InvalidInteractiveValue_GivesFzfMessage(string message, params string[] arguments)
    {
        FzfOptionsParseResult result = Parse(arguments);

        Assert.IsNull(result.Options);
        Assert.AreEqual(message, result.ErrorMessage);
    }

    [TestMethod]
    [DataRow("--color=fg:-1,hl:#ff00ff:bold:underline-curly", "--color", "dark light", "--color=bw,16", "--color", "BG+:Bright-Red,nth:regular")]
    [DataRow("--style=MINIMAL", "--style=full:", "--style", "full:bold", "--style=default")]
    [DataRow("--popup", "--tmux", "--popup=10,20,30", "--popup=border-native", "--tmux", "bottom,40%", "--popup=up,10,20,border-native", "--popup=center,10")]
    [DataRow("--margin=1,2%,3,4", "--padding=0", "--margin=NaN%", "--padding=1e1%,.5%", "--padding=1,2,3", "--margin=+1,2")]
    [DataRow("--border", "--border=rounded", "--list-border", "--input-border=bold", "--preview-border=bottom", "--header-border=none", "--header-lines-border=line", "--footer-border=thinblock")]
    [DataRow("--info=inline:x", "--info=inline-right:> ", "--info=hidden", "--info", "inline-right")]
    [DataRow("--preview-window=up,50%,border-bold,+{2}+3/2,~3,<40(down,hidden)", "--preview-window=:right:wrap-word:nofollow:noinfo", "--preview-window", "+{n}-/2,default,40")]
    [DataRow("--walker=File,dir,,FOLLOW,hidden", "--walker=dir")]
    [DataRow("--listen", "--listen=x.sock", "--listen=6266", "--listen-unsafe=0.0.0.0:80", "--listen=:65535")]
    [DataRow("--gutter=x\nyy", "--gutter-raw", "|", "--pointer=▶▶", "--marker=中", "--gutter=xx", "--style=minimal")]
    [DataRow("--marker-multi-line=abc", "--marker-multi-line=中中中", "--marker-multi-line=", "--marker-multi-line=a中\nxx", "--marker-multi-line=abcdef")]
    [DataRow("--walker-root", "src", "docs", "--walker-root=missing")]
    public void Parse_ValidInteractiveValues_AreAccepted(params string[] arguments)
    {
        FzfOptionsParseResult result = Parse(arguments);

        Assert.IsNull(result.ErrorMessage);
    }

    [TestMethod]
    public void Parse_MinimalStyle_SetsTheGutterToASpace()
    {
        FzfOptions options = Parse("--gutter=xx", "--style=Minimal").Options!;

        Assert.AreEqual(" ", options.InteractiveSettings["gutter"]);
        Assert.AreEqual("Minimal", options.InteractiveSettings["style"]);
    }

    [TestMethod]
    public void Parse_WalkerRoot_TakesOnlyTheDirectoriesThatExist()
    {
        FzfOptions options = Parse("--walker-root", "src", "docs", "--tac").Options!;

        Assert.AreEqual("src\ndocs", options.InteractiveSettings["walker-root"]);
        Assert.IsTrue(options.Tac);
    }
}
