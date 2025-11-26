using System.Numerics;

namespace EverythingIsCS;

/// <summary>
/// The nat2 encoder for pairs is defined in Haskell as:
///   nat2 = compose (Iso bitpair bitunpair) nat
/// </summary>
public static class Nat2Isomorphism
{
    public static Iso<(BigInteger, BigInteger), List<BigInteger>> Nat2()
    {
        var isoPair = new Iso<(BigInteger, BigInteger), BigInteger>(
            forward: Pairing.Bitpair,
            reverse: Pairing.Bitunpair
        );
        return isoPair.Compose(NatIsomorphisms.Nat());
    }
	
    public static Iso<BigInteger, (BigInteger, BigInteger)> ElegantPair() {
        return new(EncodePair, DecodePair);
    }

    public static (BigInteger, BigInteger) EncodePair(BigInteger z)
    {
        var m = z.Sqrt();
        var m2 = m * m;
        return z - m2 < m ? (z - m2, m) : (m, m2 + 2 * m - z);
    }

    public static BigInteger DecodePair((BigInteger, BigInteger) p)
    {
        var (x, y) = p;
        var m = BigInteger.Max(x, y);
        return m * m + m + x - y;
    }
}

public class Nat2IsomorphismTests
{
    [Fact]
    public void EncodeDecodeTest()
    {
        for (var i = 0; i < 100; i++)
        {
            var pair = Nat2Isomorphism.EncodePair(i);
            var n = Nat2Isomorphism.DecodePair(pair);
            Assert.Equal(i, n);
        }
    }
}