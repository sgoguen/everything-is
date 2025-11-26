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
        BigInteger M = z.Sqrt();
        BigInteger M2 = M * M;
        return z - M2 < M ? (z - M2, M) : (M, M2 + 2 * M - z);
    }

    public static BigInteger DecodePair((BigInteger, BigInteger) p)
    {
        (BigInteger x, BigInteger y) = p;
        BigInteger M = BigInteger.Max(x, y);
        return M * M + M + x - y;
    }
}