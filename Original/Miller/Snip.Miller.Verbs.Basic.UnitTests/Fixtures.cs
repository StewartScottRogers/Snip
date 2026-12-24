namespace Snip.Miller.Verbs.Basic;

/// <summary>The DKVP inputs the verbs were measured on with mlr 6.24.0, and helpers to write expected outputs.</summary>
internal static class Fixtures
{
    /// <summary>Miller's own example file <c>abixy</c>, first five records.</summary>
    public const string Abixy =
        "a=pan,b=pan,i=1,x=0.3467901443380824,y=0.7268028627434533\n" +
        "a=eks,b=pan,i=2,x=0.7586799647899636,y=0.5221511083334797\n" +
        "a=wye,b=wye,i=3,x=0.20460330576630303,y=0.33831852551664776\n" +
        "a=eks,b=wye,i=4,x=0.38139939387114097,y=0.13418874328430463\n" +
        "a=wye,b=pan,i=5,x=0.5732889198020006,y=0.8636244699032729\n";

    /// <summary>Records with different field names.</summary>
    public const string Mixed = "a=1,b=2,c=3\nb=5,d=6\nabc=7,Abd=8,c=9\n";

    /// <summary>Records for <c>reorder</c>.</summary>
    public const string Reorder = "d=4,b=2,a=1,c=3\nx=1,c=5,a=6\nXXX1=1,y=2,YYY1=3,XXX2=4,YYY2=5\n";

    /// <summary>Records for <c>sort</c>: strings, numbers, an empty value and a record without the key.</summary>
    public const string Sort = "k=a10,v=1\nk=B,v=2\nk=a2,v=3\nv=4\nk=b,v=5\nk=,v=6\nk=10,v=7\nk=9,v=8\nk=0x10,v=9\nk=a2,v=10\nk=1.5,v=11\nk=-3,v=12\n";

    /// <summary>Records for the <c>NR</c> the verb after this one sees; the last lacks the usual fields.</summary>
    public const string Numbered = "k=a,x=3,y=1\nk=b,x=1,y=4\nk=a,x=2,y=2\nk=b,x=2,y=9\nz=5\n";

    /// <summary>Records for <c>uniq</c>.</summary>
    public const string Uniq = "a=1,b=2\na=1,b=3\na=1,b=2\nb=2\na=0x1,b=2\nb=2,a=1\n";

    /// <summary>Joins output lines, each ending in a newline.</summary>
    public static string Lines(params string[] lines) => string.Concat(lines.Select(line => line + "\n"));

    /// <summary>Gives the <paramref name="numbers"/>th lines (from 1) of <see cref="Abixy"/>.</summary>
    public static string AbixyLines(params int[] numbers)
    {
        string[] lines = Abixy.Split('\n');
        return Lines([.. numbers.Select(number => lines[number - 1])]);
    }
}
