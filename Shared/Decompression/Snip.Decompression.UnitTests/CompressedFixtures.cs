using System.Security.Cryptography;
using System.Text;

namespace Snip.Decompression.UnitTests;

/// <summary>Files compressed by bzip2 1.0.8 and xz 5.8.4 with the command each names, and what they decompress to.</summary>
internal static class CompressedFixtures
{
    /// <summary>What the Small fixtures hold.</summary>
    internal const string SmallText = "a,b\n1,2\n";

    /// <summary>What the Rows fixtures hold: enough repetition for every kind of LZMA match.</summary>
    internal static readonly string RowsText = "id,name,square\n" + string.Concat(Enumerable.Range(1, 200).Select(row => $"{row},name{row % 7},{row * row % 1000}\n"));

    /// <summary>What <see cref="FarXz"/> holds: 1,024 hexadecimal digits that come back every 151,024 bytes, so that matches copy from farther back than a window always holds.</summary>
    internal static readonly string FarText = string.Concat(Enumerable.Repeat(
        string.Concat(Enumerable.Range(0, 16).Select(number => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes($"{number}"))))) + new string('.', 150_000), 5));

    /// <summary><c>bzip2 -c</c>.</summary>
    internal static readonly byte[] SmallBzip2 = Convert.FromBase64String("QlpoOTFBWSZTWb+HQH8AAANZAAAQAAQwADAAIAAwwAhpsogjJ4u5IpwoSF/DoD+A");

    /// <summary><c>bzip2 -c</c>.</summary>
    internal static readonly byte[] RowsBzip2 = Convert.FromBase64String("QlpoOTFBWSZTWaFN9WYABG7ZgAAQAAR/4CYjOgBQBDhhg68sVUqYNU9o0NQqUDJhqqn/6ehVSYAAVU//TRVQaNGTIGp7U0gKUDICIqJ6E0DTTT7vKe3106EdgjcRvMRuI8uI3ES4W4jLhtxFuG7EZcNuIlwtxHlxG4jfTEbiPLiNxEuFuIy4bcRbhuxGXDbiJcLcR5cRuI7x7eXh3h0Wc4kDRm5RAbEkUgDl7Zlwa6JbRnPCb/14mwnQvXPZgIggkrklXKbEtjd6i1ybN3bmuRk0YAG9NFzC2FW5TLa88+kW1svs83PzRlI/mY9reJ5b1vTMsLJmaSFzuydkzcsbmjEwU4owVOsQItsQIpiIu9TnapbQNh1AjHmmadycl5bnUnubuN4oYVtjA81FzaWa8TKdToLb2ZzNcvajceLX386PgIIH32W97lPvEupJt2hVTsGagzUGaV5adxzBZeuZmE1nWWQ4nFdplRMqJk9lIFKhBmhBnvw++5NfnMXra97tzymuT4AhItg2BYWMiQli2JYFi2DYGWNcYxvvrnMyMiSFikgWDYtgeEXas5uy96l31p8XJY8BUxzdg2rJPwBJnva2+b3cWM2xNDAMMZIMbGGGt65srN5+YWMXz1+9Odnbnvndcnd18AAwmADDmde7nO91WAAAO593SB1EyomOpFcu7TKtQZFe+H32X7tzi3q760m1174AcDPOmbuYJDrqd1ru9aSAAYAYVrm9OVeaiWF8Sxh95b6uVXZ9yfOmq3wJiCCRBJOXdvOZskIAAB1rXEyoMKUTKkUkmGURFVPgH31U/XmXzy8qaa84z3wEDlcZmriL+EEs3zNt7kgExBJMEgIS9yDNjL4rnO7y+pq98z2/AAJAAM3rOub57nO4TAAL1uZ1WrnbfbXHS5HfhI4rg3dwYg3m7r3NJ+JJAADCtb5qOrzO3rOkxVEyomipFJd2nUtUUTRJ7M5zt3PdvvZ2uewmAGEADl775aa7427a5BbZZLwgg9cfuUEHTlBB0QQerev4u5IpwoSFCm+rMA==");

    /// <summary><c>bzip2 -c</c> of four <c>a</c>, a <c>b</c>, 300 <c>c</c> and a newline.</summary>
    internal static readonly byte[] RunsBzip2 = Convert.FromBase64String("QlpoOTFBWSZTWQTJYyEAAANRAMAQACA4AAAIIAAxDADJgjdRkZ2QHi7kinChIAmSxkI=");

    /// <summary><c>bzip2 -c</c> of 150,000 times <c>ab</c>, then its randomised bit set and its CRCs changed until <c>bzip2 -t</c> accepted it.</summary>
    internal static readonly byte[] RandomisedBzip2 = Convert.FromBase64String("QlpoOTFBWSZTWRXFPD2BJPeBADAAIAAwgCkYKqIjBVREcXckU4UJAVxTw9A=");

    /// <summary><c>xz -c --check=none</c>.</summary>
    internal static readonly byte[] SmallXzWithoutCheck = Convert.FromBase64String("/Td6WFoAAAD/EtlBBMAMCCEBFgAAAAAAAAAAAKx3qqQBAAdhLGIKMSwyCgAAASAIuxnZuwZynnoBAAAAAABZWg==");

    /// <summary><c>xz -c --check=crc32</c>.</summary>
    internal static readonly byte[] SmallXzWithCrc32 = Convert.FromBase64String("/Td6WFoAAAFpIt42BMAMCCEBFgAAAAAAAAAAAKx3qqQBAAdhLGIKMSwyCgB7B5cKAAEkCL/ctd+QQpkNAQAAAAABWVo=");

    /// <summary><c>xz -c</c>.</summary>
    internal static readonly byte[] SmallXzWithCrc64 = Convert.FromBase64String("/Td6WFoAAATm1rRGBMAMCCEBFgAAAAAAAAAAAKx3qqQBAAdhLGIKMSwyCgC+nL1JtRIq/gABKAizkwBzH7bzfQEAAAAABFla");

    /// <summary><c>xz -c --check=sha256</c>.</summary>
    internal static readonly byte[] SmallXzWithSha256 = Convert.FromBase64String("/Td6WFoAAArh+wyhBMAMCCEBFgAAAAAAAAAAAKx3qqQBAAdhLGIKMSwyCgBJLV6klgVvGmplkiQQMvq3ZMMhWWMXkwtPoOHovDt0cAABQAgcciTeGJtLmgEAAAAAClla");

    /// <summary><c>xz -c --delta=dist=1 --lzma2</c>.</summary>
    internal static readonly byte[] SmallXzWithDelta = Convert.FromBase64String("/Td6WFoAAATm1rRGBMEMCAMBACEBFgAAAAAAAAYnxZ4BAAdhyzaoJ/sG2AC+nL1JtRIq/gABKAizkwBzH7bzfQEAAAAABFla");

    /// <summary><c>xz -c --x86 --lzma2</c>.</summary>
    internal static readonly byte[] SmallXzWithX86 = Convert.FromBase64String("/Td6WFoAAATm1rRGBMEMCAQAIQEWAAAAAAAAAMJqzXsBAAdhLGIKMSwyCgC+nL1JtRIq/gABKAizkwBzH7bzfQEAAAAABFla");

    /// <summary><c>xz -c -9e</c>.</summary>
    internal static readonly byte[] RowsXz = Convert.FromBase64String("/Td6WFoAAATm1rRGBMC0BvQUIQEcAAAAAAAAAG9NTujgCnMDLF0ANJkBhYGS6rgtd+ElEaaToLcsIfONYsHxOvZMCEJlaWm3HEWlnidfzdZ+AjQG+FCF95eQvYU8nKNS0Bz5KSd/GMZh28SR5xHUDb27ptc7WXVZ8N9vX8NYt7EUXE4a9PSuZzIR/K0bMSJlq4uWHXiS10U8RjggEPysd2JppN040vTKlob5DhqPGaDZTMzy1/gHR6zncAxaSjDkpy41c3KZEmXQ20ldih7V9/S5A+5h98i0Kxl2JJDIkJlJgUytlCSfe05BKaH89ZP/3M84rvWowJ9GrfEnvPaDQKNtgo0N7zivs3KRz0mQ6q7KXtw68EMhcsbHOjIbBr3EiHSVwNPkEzmJHPBKFBdvWX6EMG15xtq6KL9Rx1LH6Z8lCJx1OgZC07IvDUTbjreH2Kl7VnALoiGW0wh/sS6ERBfG9UfuZQyLD0/KYnKL+6UY15zgaNc/E2sY9xfXepfUuuaDmbaNHtIj2fybETMYcj1iJ2nnXgXXoXASz0lF5TXSvklTMjfBs+K/GTj4IGrImwdNA21PaQAah0CBRCWrZTWchnR8xsE7naAqcLu8aEYzvt2EXvVcqd19t4Db3w3zWQqKTxcQURFlVsOAVO9jAfks/V6aIEavgIJwuNGJTNfS34zt3alyvUGXJFucS+cXQogOHtZ9y9cwqNurJ/fSg3r0gHS66r/CWlw+Kd4hymXTqUymJNCKxTXLGCsxymiHGTe1qxeIcdpekImpKFRvNFDnhG4AAsYWoLLrLyFoY7bgSxO6NHCVRx72AM7eThlA2NFOb0Y6CacpX69eJmB6eiUFyQLhKRAxaN4b3TpGeMBfLiDrUbQ8AydDegtYuBeB79mv+CE7VyIIR3BldmZ4ORCBncNvBxtunaOCar06AjfvV7zj+h7fT4dDuZxXNZ4rN0nDJxDlRjkpqWCb2wYXun8rHWT4UPEuuN41UlVnwcc3huBb/6bkq5TCTHExf/thTrLo6dblEaqxqUcUmO22jUXkq6PI690lcnpZvtn9y6KRaiKYzTXcKjBUpfdeS0eGliWyyGkowxpqezsVxzNGmcLasjkdZ8tdIr5cN8fiDfU9fZ8AYa61BZllsCEAAdAG9BQAAA63AEyxxGf7AgAAAAAEWVo=");

    /// <summary><c>xz -c --check=none --lzma2=lc=0,lp=0,pb=0</c> of <see cref="SmallText"/> eight times.</summary>
    internal static readonly byte[] RepeatedXz = Convert.FromBase64String("/Td6WFoAAAD/EtlBBMAXQCEBFgAAAAAAAAAAAOsyrmrgAD8ADwAAMItfSev97Wpy6MNuAAAAAAAAAStA0gkqIAZynnoBAAAAAABZWg==");

    /// <summary><c>xz -c</c> of 2,100,000 times <c>a</c>, more than one LZMA2 chunk holds.</summary>
    internal static readonly byte[] TwoChunksXz = Convert.FromBase64String("/Td6WFoAAATm1rRGBMCAA6CWgAEhARYAAAAAAI8VQXz//xEBbF0AMO/7v/6jsV7l+D+yqiZV+GhwQXAVD439HkwbikK3GfRpGHGuZiOKik0vow3Zf6bjjCMRU+BZGMV1iuJ3+LaUfwxqwN50SWTi6VxTsgTY90QMq18NbUbp5cN2iLeWV6y2TeFpHW/7S4gQbELLiD9cAI/QTq8mKJRxHz2PJOFwnqcjX+woy4XRlZiKfiqR8id19xnABphNmP3Yr9WQD8QlU/j1kTYxBaWw7m/BcE1HDNGREaqtYB26zrEnGFxZhulmUli+6XasWeTlWwUI+cfarfz7Uit0zR5bIEL53VM9+ClkCTuAyyps37U78MS9Ll+qDz5LZkKQEw7/EJP4cXhZ+AvN/5UoRg+p/Hze+5owLlbAj4Xzg4HAZcQlU/j1kTYxBaWw7m/BcE1HDNGREaqtYB26zrEnGFxZhulmUli+6XasWeTlWwUI+cfarfz7Uit0zR5bIEL53VM9+ClkCTuAyyps37U78MS8SCfmWIAMDQAGANfTfdcAAAAMg7vgCQvZlgABnAOgloABrw0gFrHEZ/sCAAAAAARZWg==");

    /// <summary><c>xz -c --format=lzma</c>.</summary>
    internal static readonly byte[] SmallLzma = Convert.FromBase64String("XQAAgAD//////////wAwiwhApnTSrQimtvX//7G8AAA=");

    /// <summary><c>xz -c -9e --format=lzma</c>.</summary>
    internal static readonly byte[] RowsLzma = Convert.FromBase64String("XQAAAAT//////////wA0mQGFgZLquC134SURppOgtywh841iwfE69kwIQmVpabccRaWeJ1/N1n4CNAb4UIX3l5C9hTyco1LQHPkpJ38YxmHbxJHnEdQNvbum1ztZdVnw329fw1i3sRRcThr09K5nMhH8rRsxImWri5YdeJLXRTxGOCAQ/Kx3Ymmk3TjS9MqWhvkOGo8ZoNlMzPLX+AdHrOdwDFpKMOSnLjVzcpkSZdDbSV2KHtX39LkD7mH3yLQrGXYkkMiQmUmBTK2UJJ97TkEpofz1k//czziu9ajAn0at8Se89oNAo22CjQ3vOK+zcpHPSZDqrspe3DrwQyFyxsc6MhsGvcSIdJXA0+QTOYkc8EoUF29ZfoQwbXnG2roov1HHUsfpnyUInHU6BkLTsi8NRNuOt4fYqXtWcAuiIZbTCH+xLoREF8b1R+5lDIsPT8picov7pRjXnOBo1z8Taxj3F9d6l9S65oOZto0e0iPZ/JsRMxhyPWInaedeBdehcBLPSUXlNdK+SVMyN8Gz4r8ZOPggasibB00DbU9pABqHQIFEJatlNZyGdHzGwTudoCpwu7xoRjO+3YRe9Vyp3X23gNvfDfNZCopPFxBREWVWw4BU72MB+Sz9XpogRq+AgnC40YlM19LfjO3dqXK9QZckW5xL5xdCiA4e1n3L1zCo26sn99KDevSAdLrqv8JaXD4p3iHKZdOpTKYk0IrFNcsYKzHKaIcZN7WrF4hx2l6QiakoVG80UOeEbgACxhagsusvIWhjtuBLE7o0cJVHHvYAzt5OGUDY0U5vRjoJpylfr14mYHp6JQXJAuEpEDFo3hvdOkZ4wF8uIOtRtDwDJ0N6C1i4F4Hv2a/4ITtXIghHcGV2Zng5EIGdw28HG26do4JqvToCN+9XvOP6Ht9Ph0O5nFc1nis3ScMnEOVGOSmpYJvbBhe6fysdZPhQ8S643jVSVWfBxzeG4Fv/puSrlMJMcTF/+2FOsujp1uURqrGpRxSY7baNReSro8jr3SVyelm+2f3LopFqIpjNNdwqMFSl915LR4aWJbLIaSjDGmp7OxXHM0aZwtqyOR1ny10ivlw3x+IN9iLTFEj/37//HA==");

    /// <summary><c>xz -c --check=crc32 --lzma2=dict=192KiB</c> of <see cref="FarText"/>.</summary>
    internal static readonly byte[] FarXz = Convert.FromBase64String("/Td6WFoAAAFpIt42A8CwBrCLLiEBCwAAhUgHeeuFrwMoXQAakYSkN81LG0QVn//yclZUOiZz2IMlltzlxeih19AdzvFI6wMSEcm0rtIxio49P4ntw663DWJthsA/vTVfF3M6oiiEUVSBTXHL6ZU25urklX4gDeJ2pfh/mAX5BHqB2+/MonZ2ZWwLG/R9zqNkfQgMawf20xFXLf3LW4VGDtvJnCsTGh9xutr/YG8/z2uepOKWbzhqUtJhe6EqqdDArMUVjdq25aio2SNrsA/1vJFdAKFpxIkVcEXjeVyOBGxSkqgQeH/rhRmSK9oCB5EnZVAgkZzRAmoc6vVWi4tweUuUXCG6GtpQ8H/rgXcIs3MZc/TFHO5/MymX5FFfzzJ9mtrAIBDiSS51l7UkOkVnITHqdSWSYgBnFP0KyGO7TdEwqsYNiPDL42tlISAjbOxEoHlXxgeV3unZl2HJmO0uVxIuQKc1O+HQvgx9Sknh5GQtB/ONFMR/ET1XEnC12uWqv3uA1FeFMpjwsixyGwgeQl/knHKN/HfbA778a5lVvoBovqvM/9tPG0QXIPbBtLHTqrIWwHSwqWY/PzY/VWv8Z/N1EsmhJtPKX+v5rmSpbyKh8I3NSZXLjX4i1lti4aP3ILt847kvKVeH/qWCE3fSZdisa4uBFjJfDFjNNtIA5zF3D27gxYj1djds0vB8I+IzwiOiGbcKLk0xFfGAxsMLzF4gtHE5shPkokLFVIPNtljSYJulTRZxH7GuMXIp4nkUVMzXVhFG5uy6QvFNz3yoAJUDvSy7L987eyfzAO2gT+2yj3JxlDyueQjGJEo64VYc/K1KlMgJDpW5gSc66pDZMJntmHbxlB2PASMeR2yhiXHwyntaqrIk5rtRS98jbdwuV1tox8qTvTCKnxnfMhdUvNqa7K+cryis/ewCub4xrmItArdNlHxLrJNBiuDAjWR49gKKmrYaenCqfvrOJMPSabZfOK2NhDtDYFmXA+6EBALMZKL5yxCjpBta1Qj5x9qt/PtSK3TNHlsgQvndUz34KWQJO4DLKmzftTvwxL0uX6oPPktmQpATDv8Qk/hxeFn4C83/lShGD6n8fN77mjAuVsCPhfODgbirpgwAAE+JhjAAAcQGsIsuAAjOeT0+MA2LAgAAAAABWVo=");

    /// <summary><see cref="SmallText"/>'s bytes.</summary>
    internal static byte[] SmallBytes => Encoding.ASCII.GetBytes(SmallText);
}
