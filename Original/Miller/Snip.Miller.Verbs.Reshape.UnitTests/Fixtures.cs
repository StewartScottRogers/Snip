namespace Snip.Miller.Verbs.Reshape;

/// <summary>The DKVP fixtures the verb tests run, each also run through mlr 6.24.0 to measure the expected records.</summary>
internal static class Fixtures
{
    /// <summary>Gives a fixture's records by name.</summary>
    /// <param name="name">The fixture's name.</param>
    /// <returns>The DKVP text.</returns>
    public static string Get(string name) => All[name];

    private static readonly Dictionary<string, string> All = new(StringComparer.Ordinal)
    {
        ["sparse"] = "a=1,b=,c=3\na=,b=2\nb=,c=\na=4,b=5,c=6",
        ["wide"] = "id=1,x=3,y=4,z=5\nid=2,y=6\nid=3",
        ["long"] = "id=1,k=x,v=3\nid=1,k=y,v=4\nid=2,k=x,v=5\nother=9\nid=2,k=y\nid=3,k=b12,v=1\nid=3,k=b2,v=2\nid=3,k=a,v=3\nid=3,k=B,v=4\nextra=1,id=1,k=z,v=7\nid=1,k=x,v=8",
        ["nested"] = "x=a;b;c,y=d\nx=,y=e\ny=f\nx=p:1;q;r:2:3,y=g",
        ["imploded"] = "x_1=a,y=d,x_2=b\nx_1=c,y=d\ny=e\nx_3=z",
        ["times"] = "t=0,u=1500000000.123456,v=hello,w=,x=-1.5,y=0xff,z=1e3\nt=-86401,u=253402300800,v=1700000000123,w=17,x=true\nt=-62135596801,u=1.5e9,v=-1",
        ["big"] = "id=1,k=10,v=10\nid=1,k=9,v=9\nid=1,k=01,v=01\nid=1,k=1,v=1\nid=1,k=001,v=001\nid=1,k=a1,v=a1\nid=1,k=a01,v=a01\nid=1,k=a001,v=a001\nid=1,k=b2,v=b2\nid=1,k=b02,v=b02\nid=1,k=b10,v=b10\nid=1,k=x,v=x\nid=1,k=y,v=y\nid=1,k=z,v=z\nid=1,k=100,v=100\nid=1,k=0100,v=0100\nid=1,k=7,v=7\nid=1,k=07,v=07\nid=1,k=3b,v=3b\nid=1,k=3a,v=3a\nid=1,k=2,v=2\nid=1,k=02,v=02\nid=1,k=002,v=002\nid=1,k=0002,v=0002\nid=1,k=c,v=c\nid=1,k=c1,v=c1\nid=1,k=c01,v=c01\nid=1,k=k9,v=k9\nid=1,k=k09,v=k09\nid=1,k=k10,v=k10\nid=1,k=k010,v=k010\nid=1,k=m,v=m\nid=1,k=m0,v=m0\nid=1,k=m00,v=m00\nid=1,k=20,v=20\nid=1,k=020,v=020\nid=1,k=5,v=5\nid=1,k=05,v=05\nid=1,k=005,v=005\nid=1,k=q1q1,v=q1q1\nid=1,k=q01q1,v=q01q1\nid=1,k=q1q01,v=q1q01\nid=1,k=r,v=r\nid=1,k=r5,v=r5\nid=1,k=r05,v=r05",
        ["ties"] = "id=1,k=1,v=1\nid=1,k=01,v=01\nid=1,k=001,v=001\nid=1,k=0001,v=0001\nid=1,k=00001,v=00001\nid=1,k=2,v=2\nid=1,k=02,v=02\nid=1,k=002,v=002\nid=1,k=0002,v=0002\nid=1,k=00002,v=00002\nid=1,k=3,v=3\nid=1,k=03,v=03\nid=1,k=003,v=003\nid=1,k=0003,v=0003\nid=1,k=00003,v=00003\nid=1,k=4,v=4\nid=1,k=04,v=04\nid=1,k=004,v=004\nid=1,k=0004,v=0004\nid=1,k=00004,v=00004\nid=1,k=5,v=5\nid=1,k=05,v=05\nid=1,k=005,v=005",
        ["nat"] = "id=1,k=a10,v=a10\nid=1,k=a2,v=a2\nid=1,k=a,v=a\nid=1,k=10,v=10\nid=1,k=9,v=9\nid=1,k=01,v=01\nid=1,k=1,v=1\nid=1,k=x1y2,v=x1y2\nid=1,k=x1y10,v=x1y10\nid=1,k=x1,v=x1\nid=1,k=b,v=b\nid=1,k=001,v=001\nid=1,k=99999999999999999999,v=99999999999999999999\nid=1,k=99999999999999999998,v=99999999999999999998\nid=1,k=2b,v=2b\nid=1,k=2a,v=2a\nid=1,k=A,v=A\nid=1,k=ä,v=ä\nid=1,k=é,v=é\nid=1,k=z0,v=z0",
        ["grouped"] = "x=1,y=2\nx=3,y=2\ny=2,x=4\nx=5\nx=6,y=3\nz=1",
        ["matching"] = "x_1=a,y=,x_2=,x_3=c\ny=d\nq=1,x_9=",
    };
}
