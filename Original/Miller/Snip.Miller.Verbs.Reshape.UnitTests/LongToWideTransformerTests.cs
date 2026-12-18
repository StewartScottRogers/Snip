using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class LongToWideTransformerTests
{
    // Each row's records and types measured on mlr 6.24.0: mlr {command line} {fixture}, and again
    // with then put 'for (k,v in $*) { $[k] = typeof(v) }'.
    [TestMethod]
    [DataRow("reshape -s k,v", "long", "other=9\nid=2,k=y\nid=1,x=8,y=4\nid=2,x=5\nid=3,b12=1,b2=2,a=3,B=4\nextra=1,id=1,z=7", "other=int\nid=int,k=string\nid=int,x=int,y=int\nid=int,x=int\nid=int,b12=int,b2=int,a=int,B=int\nextra=int,id=int,z=int")]
    [DataRow("reshape -S -s k,v", "long", "other=9\nid=2,k=y\nid=1,x=8,y=4\nid=2,x=5\nid=3,B=4,a=3,b12=1,b2=2\nextra=1,id=1,z=7", "other=int\nid=int,k=string\nid=int,x=int,y=int\nid=int,x=int\nid=int,B=int,a=int,b12=int,b2=int\nextra=int,id=int,z=int")]
    [DataRow("reshape -S -n -s k,v", "long", "other=9\nid=2,k=y\nid=1,x=8,y=4\nid=2,x=5\nid=3,B=4,a=3,b2=2,b12=1\nextra=1,id=1,z=7", "other=int\nid=int,k=string\nid=int,x=int,y=int\nid=int,x=int\nid=int,B=int,a=int,b2=int,b12=int\nextra=int,id=int,z=int")]
    [DataRow("reshape -s v,k", "long", "other=9\nid=2,k=y\nid=1,3=x,4=y,8=x\nid=2,5=x\nid=3,1=b12,2=b2,3=a,4=B\nextra=1,id=1,7=z", "other=int\nid=int,k=string\nid=int,3=string,4=string,8=string\nid=int,5=string\nid=int,1=string,2=string,3=string,4=string\nextra=int,id=int,7=string")]
    [DataRow("reshape -S -n -s k,v", "big", "id=1,001=001,1=1,01=01,0002=0002,002=002,02=02,2=2,3a=3a,3b=3b,005=005,05=05,5=5,07=07,7=7,9=9,10=10,020=020,20=20,0100=0100,100=100,a001=a001,a01=a01,a1=a1,b02=b02,b2=b2,b10=b10,c=c,c01=c01,c1=c1,k09=k09,k9=k9,k010=k010,k10=k10,m=m,m00=m00,m0=m0,q1q01=q1q01,q01q1=q01q1,q1q1=q1q1,r=r,r05=r05,r5=r5,x=x,y=y,z=z", "id=int,001=string,1=int,01=string,0002=string,002=string,02=string,2=int,3a=string,3b=string,005=string,05=string,5=int,07=string,7=int,9=int,10=int,020=string,20=int,0100=string,100=int,a001=string,a01=string,a1=string,b02=string,b2=string,b10=string,c=string,c01=string,c1=string,k09=string,k9=string,k010=string,k10=string,m=string,m00=string,m0=string,q1q01=string,q01q1=string,q1q1=string,r=string,r05=string,r5=string,x=string,y=string,z=string")]
    [DataRow("reshape -S -s k,v", "big", "id=1,0002=0002,001=001,002=002,005=005,01=01,0100=0100,02=02,020=020,05=05,07=07,1=1,10=10,100=100,2=2,20=20,3a=3a,3b=3b,5=5,7=7,9=9,a001=a001,a01=a01,a1=a1,b02=b02,b10=b10,b2=b2,c=c,c01=c01,c1=c1,k010=k010,k09=k09,k10=k10,k9=k9,m=m,m0=m0,m00=m00,q01q1=q01q1,q1q01=q1q01,q1q1=q1q1,r=r,r05=r05,r5=r5,x=x,y=y,z=z", "id=int,0002=string,001=string,002=string,005=string,01=string,0100=string,02=string,020=string,05=string,07=string,1=int,10=int,100=int,2=int,20=int,3a=string,3b=string,5=int,7=int,9=int,a001=string,a01=string,a1=string,b02=string,b10=string,b2=string,c=string,c01=string,c1=string,k010=string,k09=string,k10=string,k9=string,m=string,m0=string,m00=string,q01q1=string,q1q01=string,q1q1=string,r=string,r05=string,r5=string,x=string,y=string,z=string")]
    [DataRow("reshape -S -n -s k,v", "ties", "id=1,00001=00001,0001=0001,001=001,01=01,1=1,00002=00002,0002=0002,002=002,02=02,2=2,00003=00003,0003=0003,003=003,03=03,3=3,00004=00004,0004=0004,004=004,04=04,4=4,005=005,05=05,5=5", "id=int,00001=string,0001=string,001=string,01=string,1=int,00002=string,0002=string,002=string,02=string,2=int,00003=string,0003=string,003=string,03=string,3=int,00004=string,0004=string,004=string,04=string,4=int,005=string,05=string,5=int")]
    [DataRow("reshape -S -n -s k,v", "nat", "id=1,001=001,1=1,01=01,2a=2a,2b=2b,9=9,10=10,99999999999999999998=99999999999999999998,99999999999999999999=99999999999999999999,A=A,a=a,a2=a2,a10=a10,b=b,x1=x1,x1y2=x1y2,x1y10=x1y10,z0=z0,ä=ä,é=é", "id=int,001=string,1=int,01=string,2a=string,2b=string,9=int,10=int,99999999999999999998=float,99999999999999999999=float,A=string,a=string,a2=string,a10=string,b=string,x1=string,x1y2=string,x1y10=string,z0=string,ä=string,é=string")]
    [DataRow("reshape -S -s k,v", "nat", "id=1,001=001,01=01,1=1,10=10,2a=2a,2b=2b,9=9,99999999999999999998=99999999999999999998,99999999999999999999=99999999999999999999,A=A,a=a,a10=a10,a2=a2,b=b,x1=x1,x1y10=x1y10,x1y2=x1y2,z0=z0,ä=ä,é=é", "id=int,001=string,01=string,1=int,10=int,2a=string,2b=string,9=int,99999999999999999998=float,99999999999999999999=float,A=string,a=string,a10=string,a2=string,b=string,x1=string,x1y10=string,x1y2=string,z0=string,ä=string,é=string")]
    public void TransformRecord_Fixture_GivesMlrsRecords(string commandLine, string fixture, string expected, string expectedTypes)
    {
        IReadOnlyList<MillerMap> records = VerbHarness.Run(commandLine, Fixtures.Get(fixture));

        Assert.AreEqual(expected, DkvpText.Write(records));
        Assert.AreEqual(expectedTypes, DkvpText.WriteTypes(records));
    }
}
