namespace Snip.Decompression.UnitTests;

/// <summary>Frames made by Node's zlib (zstd 1.5), levels 1 to 19, and the SHA-256 of what each holds.</summary>
internal static class ZstdFixtures
{
    internal const string FlushedSha256 = "7b83c78bc63a5c57412718e43ffb2d09cf52fa77524cb2f6a19afb9b016deaf8";

    internal static readonly byte[] Flushed = Convert.FromBase64String(
        "KLUv/QRgZAgAEgseGIAlagPh7Z//Y4hFLhPA+Mru3plMMbCJ6sJi6dEmn7f910t/64n2TUVM32j6q5vdPuNaK41Pv39pbTovFcuuAhQD2bOumP5hpU3pGq6uWf44EACa2qtbW+vVDkmMYlGSf2kkog5R" +
        "CGt8kkAyWAY0kAQnHQgZzCGKU6iRYG2v7J8B8EKSqg4RsDxrBCMQiRl1HhAssgCL4u3utiDEExQEtnN1OTq3TC/RetTu6u3kWj4p0Ekkt+AXxfGLxFg9yvCKj1Ac0BoeTEFwJK9qC6ogFNb9ri1v/iAf" +
        "HOrW080S/xkN72tyXoKuUL51KFGttkKdQuwjMlWXvQCNxQyq2nUePF+kZTc8ij1RBVQGALNHD0LdbWI6nalZlvh0virXzzTqGv6MdUWjvUy6zpjBvfst1eCdHVbdfs1nK9zCVbs1dendLO/wbC+zTWOH" +
        "KAJOqGBaXgzgwqEZ4gER8Bw2wk9S1nYDuGT7n6Vp5zGEgjcTDIVg5HmAsZ9SbeDUOpheEW93HsgrAFAkFdGQUc0rlSXBRl2odZvrx4QERAtsESiSFQYszgmmTksD+1CqdZLNqp1soZsgUQ0yS0O3fU6g" +
        "udYUcTLlS3BBFz62iD4XDddV0O9OlNjtkQIUBwDTBg5CWVVVlatsrMOqqipTg6bW1K1/U8c1lyk1M/Vdzb2z29vTNebaXbOmVlRVLTU1xorXS01Mo4coAlLooEIZqZsHEZCQZYmgECJUEpYHg9Mx/UYU" +
        "Ccx9944PlKyKvNMLTYoE12wqRvWFKIpQkJfYdGCheuaZiB9dnuwmWSVUqao4/81Cr/8sE5X+lMuRWrDR9k8iPiDC38QLke/cW03nCUj1dWSQEYX2GZOnGd8E2J5GwszubRm5esVxohp+ULxHAMyYeXiA" +
        "xrCYc/fEcqK/z8kvvkDUkfDoiVRSIm19U7NS5AYAk4cPAuKdJJAMlgEdBwK4s6XarZ25+anq/czVcTMNXebMVFpl4Zbt/7vQ7td7Yb0M2u/2MnOazptLb3OlC7dsNgxT+BEwJMsaISFEcJBGPWAzlfSA" +
        "VkD87w90qCqsS4e858jYR6Y/3FmnIiH2g/GRjEReazqwo/dgxX8eWbX+i9qkseH2+kdfL+uJBNiGzMhQLPWoH4mzGckyYHgDKJH7EpVETJ/esJIAg90tIoXE4xUD2OTtJlpQ3QVDYlc0GuC2aLEI6Zqg" +
        "oSbqSXxtiUk3WXXEp4Z4xjNlPO6SN5QGAGPFCoJx7uZm7la97nZ9s3o1uqpXNa0ra5VLraaZWWm5WZp4lZl3LExExMLEOgtR+BEwQIOZsCIaTDujspTFWzTUAZg4R48F76T+l/bKADqp6VU1GOLkIwak" +
        "gUNoATEXHCPLgsQTGgWR/qK72P2Yw8WsRKBLVk3mWii0SN+IZF0MFsf7GwGLe7FwhPiAPqbFBQUeTMIIrB9S3irSD2QJMgL7SpvC9A62Yv9CB39yg1AVzOqElgy34tRslFxL4jPTjePcpR0sTycIj5qK" +
        "GJz04oMEAgEAAK16tfw=");

    internal const string Rows300Sha256 = "570d01d2e3dbaece997f7b24c269af96a75200257e6ad5ec7fe0ceb14eeb9901";

    internal static readonly byte[] Rows300 = Convert.FromBase64String(
        "KLUv/WAsAKUDAIJFEBOwJW0A4xatTsrAXlrZm7CZCTgQ9awRI51P3JTHrsMhzx4hPkts41kzu2fLSEP07Ih5dqBfhMEwBAQHdLieFS8BGKhAXFGi+xkgw5IeEFgS5+oBaXm57cCfLpiLcKjAEicxXX4r" +
        "q+dQhQqvS7qCL3BS");

    internal const string Skewed300Sha256 = "ce4e1f8972b88e6684c8f4f7bb3b3b29c9306f6934249d670921a73f3117bc71";

    internal static readonly byte[] Skewed300 = Convert.FromBase64String(
        "KLUv/WQsAB0DAMbSFwjgGQ57N+hQQRUAFAATAMWKgkfM5l5bzdoAiGZ58iiHtDPHjLIB/SF4ozxikH/sImU2RB7PLxYB4y3cSrmfyvCxSPw+Dl0iGoUkMfIVE+HXwD5OglRJxPwxHtvYz7EBADYIea8=");

    internal const string Rows100Sha256 = "723bdc31c7e7706fc9f6f243a7a731adc7ff5dee90f4a075b8b681c7a0ba0e20";

    internal static readonly byte[] Rows100 = Convert.FromBase64String(
        "KLUv/SRkHQIAhANhPTAsYj04MjMsYz1oZWxsbwphPTEsYj02ODQyLGI9MTA2MyxiPTk4MTQsYj03NDM1LGI9OTczLAQECMAAA8w1x8XKEYo=");

    internal const string Periodic140000Sha256 = "5b300049b7b260cab1ee0afed174a609d7435d723639275bd601212ca13d5f3a";

    internal static readonly byte[] Periodic140000 = Convert.FromBase64String(
        "KLUv/aDgIgIAfAAAOGFiY2RlZmcBAPb/yosRRQAAAAEA3UJ8AQI=");

    internal const string Same700000Sha256 = "c05f819f0cc8152c0a7f0315836c3dd132e1a710ab746c463ab00ae84945c15e";

    internal static readonly byte[] Same700000 = Convert.FromBase64String(
        "KLUv/aBgrgoATAAACHoBAPz/5E4IAgAQegIAEHoCABB6AgAQegNzBXo=");

    internal const string Rows5000Sha256 = "27c04e451a01d6f8140f498f46ab251e466c7286a2c9672de2de0491296b56ea";

    internal static readonly byte[] Rows5000 = Convert.FromBase64String(
        "KLUv/WSIEu0YAGpCyAcUwCXDAcBeDRD+rHBSJilTSpxV4dx7AHMAdQBFtVkliXMu3piS1U008tSOWVJSk6vikfWCQkSkNkPk73PLbDy2SnLrTJi2ipPa3+UpksTuBztFrI8UjUmJjIgunaEvRc/ajySZ" +
        "JzjEiinZ8tmUIkX71QWlOLIMM1/RISo9OFMTOfnUMoqebyAAFBAQCAwMhcFsQ8AgBkJtjLOPGjVVCY38H41FRGy2rRP52t6g8OWS6E82rci09qQyUsx2irmsiFJQ/6iJcSV+R0nDZ0wtQiIWfZGm+Jzs" +
        "8EJhj+8U2U0cNRen6NuFnaIS8i21mkOikQ8yucpEmXc8JpJOeTI1TXLlOOsXotSjnnMki/URlCpH81NmuokE2X5LyFkm86i/KoqI/3RKlpFMa6PE4veSoCHVWfLQRzwVJDTxZxrB2ldSXDj1ODV64eZU" +
        "MrveKfGfsRLT16k09S0znJL6/JCOnMItRkK4FRXJUf/IiC3zqxoupTxHmKvaUOwkmlPk4jIDAgNDYSDbyExFxLewWHmUIjSRcgi1yrvJVL85MqaoeJ99onpDS2V2mFUGVcpvq6aWnuI6quWItWvtJ2oq" +
        "Sonsz9XwtDCqJr08R9JpDAfJWnmapb7xzDzLKO7t64LFzTZpYzRTIUPRyyNMExMlEeWYG41hmCqB/qgRYE3d/hmRW2kM4ZWwY3oOes0itw27L7fJLXJLrmXZHlkJLP/0pSaa7CW9xQ5vh/3DA4s9RV1G" +
        "tKQ36UV6UbmZLhBkm6xJsf/I4zEKeGNSrySyEY3NT90SDqQnIBASCITE96RHAiISy09A9F56UMIhgtIVqAENZS89JhAICARK5qs9XqAD4QQIhMUjCogvJF8BCAgkPUDh1YAOiIKFggTi65LhIIFAIL6w" +
        "iMyG9mwHmA4NJhIWrA+82dBuW9RH02o9pyWHptI0nWb3tqTVoWk1TaX48Ci6cxyO43Acl9dxUVWpqipLVib1kGPdtNTRedN6aVFVrapqLF2ZkrBgf1gnTetrqxsQjW/oyzqNWlY3s7bBR3FpEUWKrNSh" +
        "RRstKvUX8lcBqo3GeA==");
}
