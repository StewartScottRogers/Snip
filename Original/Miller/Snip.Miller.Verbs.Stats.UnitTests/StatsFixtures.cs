namespace Snip.Miller.Verbs.Stats;

/// <summary>The DKVP fixtures the stats verbs' tests run through mlr 6.24.0 and through Snip.</summary>
internal static class StatsFixtures
{
    private const string Abixy = "a=pan,b=pan,i=1,x=0.3467901443380824,y=0.7268028627434533\na=eks,b=pan,i=2,x=0.7586799647899636,y=0.5221511083334797\na=wye,b=wye,i=3,x=0.20460330576630303,y=0.33831852551664776\na=eks,b=wye,i=4,x=0.38139939387114097,y=0.13418874328430463\na=wye,b=pan,i=5,x=0.5732889198020006,y=0.8636244699032729\na=zee,b=pan,i=6,x=0.5271261600918548,y=0.49322128674835697\na=eks,b=zee,i=7,x=0.6117840605678454,y=0.1878849191181694\na=zee,b=wye,i=8,x=0.5985540091064224,y=0.976181385699006\na=hat,b=wye,i=9,x=0.03144187646093577,y=0.7495507603507059\na=pan,b=wye,i=10,x=0.5026260055412137,y=0.9526183602969864\n";

    private const string Dups = "g=a,x=3\ng=a,x=1\ng=b,x=3\ng=a,x=2\ng=a,x=3\ng=b,x=5\ng=a,x=1\ng=a,x=-4.5\ng=b,x=0\n";

    private const string Empty = "";

    private const string Flat = "x=0,y=0\nx=0,y=1\n";

    private const string Hetero = "k=a,y=1\nk=a,x=2,y=5\nk=b,x=4\nk=a,x=,y=2\nk=a,x=8,y=3\nk=b,y=7\nk=a,x=1\n";

    private const string Logi = "x=1,y=0\nx=2,y=0\nx=3,y=1\nx=4,y=0\nx=5,y=1\nx=6,y=1\nx=7,y=1\nx=2.5,y=1\n";

    private const string Lone = "x=2,y=1\n";

    private const string Lonelogi = "x=-45.19000000000003,y=0\n";

    private const string Merge = "a_in=1,a_out=2,b_in=5,b_out=,c=hello,d_in=abc\na_in=3,b_in=4,b_out=8,c=,x=9\n";

    private const string Mixed = "a=pan,x=1,y=2,z=abc\na=eks,x=,y=5,z=3\na=pan,x=4.5,w=7\nb=1,x=3,y=-2\na=eks,x=-7,y=0x10,z=\na=pan,x=1,y=2,z=true\n";

    private const string One = "g=a,x=1,y=2\ng=b,x=3,y=\ng=b,x=4,y=7\ng=c,x=abc,y=3\n";

    private const string Ones = "x=1,y=1\nx=2,y=1\nx=3,y=1\n";

    private const string Out = "a=1,b=x y\na=3,b=\n";

    private const string Sep = "x=1,y=0\nx=2,y=0\nx=3,y=1\nx=4,y=1\n";

    private const string Sing = "x=1,y=1\nx=1,y=1\nx=1,y=1\n";

    private const string Single = "x=2,y=3\n";

    private const string Strs = "k=a,x=hello,y=3\nk=a,x=wo,y=true\nk=b,x=,y=-1.5\nk=a,x=0xff,y=7\nk=b,x=-3,y=2e3\n";

    private const string Tenths = "x=0.1\nx=0.1\nx=0.1\n";

    private const string Voids = "x=,y=1\nx=,y=2\n";

    /// <summary>Gets a fixture by file name; <c>-</c> is no input.</summary>
    /// <param name="name">The fixture's file name.</param>
    /// <returns>Its DKVP text.</returns>
    public static string Get(string name) => name switch
    {
        "abixy.dkvp" => Abixy,
        "dups.dkvp" => Dups,
        "empty.dkvp" => Empty,
        "flat.dkvp" => Flat,
        "hetero.dkvp" => Hetero,
        "logi.dkvp" => Logi,
        "lone.dkvp" => Lone,
        "lonelogi.dkvp" => Lonelogi,
        "merge.dkvp" => Merge,
        "mixed.dkvp" => Mixed,
        "one.dkvp" => One,
        "ones.dkvp" => Ones,
        "out.dkvp" => Out,
        "sep.dkvp" => Sep,
        "sing.dkvp" => Sing,
        "single.dkvp" => Single,
        "strs.dkvp" => Strs,
        "tenths.dkvp" => Tenths,
        "voids.dkvp" => Voids,
        _ => string.Empty,
    };
}
