using System.Numerics;
using EverythingIsCS;

namespace EverythingIsCS;

public class BigIntegerExtensionsTest
{
    [Fact]
    public void TestSqrt()
    {
        for (BigInteger i = 0; i < 100; i++)
        {
            var r = i.Sqrt();
            Assert.True(r * r <= i && i < (r + 1) * (r + 1));
        }
    }
}