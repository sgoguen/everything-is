using System.Collections.Frozen;
using System.Numerics;

namespace EverythingIsCS;

/// <summary>
/// This module encodes a pair of natural numbers as a single natural number.
/// </summary>
public static class Pairing
{
    /// <summary>
    /// bitpair: given a pair (i,j), compute:
    ///   bitpair(i,j) = set2nat(evens(i) ++ odds(j))
    /// where evens(i) = map (2*) (nat2set i) and odds(j) = map (succ . (2*)) (nat2set j)
    /// </summary>
    public static BigInteger BitPair((BigInteger, BigInteger) pair)
    {
        var (i, j) = pair;
        var evens = Nat2SetConversion.Nat2Set(i).Select(x => 2 * x).ToList();
        var odds = Nat2SetConversion.Nat2Set(j).Select(x => 2 * x + 1).ToList();
        var combined = evens.Concat(odds).ToFrozenSet();
        return Nat2SetConversion.Set2Nat(combined);
    }

    /// <summary>
    /// bitunpair: given n, compute the pair (i,j) such that
    ///   i = set2nat(map (/2) (evens-part)) and
    ///   j = set2nat(map (/2) (odds-part))
    /// where the even/odd parts are partitioned from nat2set n.
    /// </summary>
    public static (BigInteger, BigInteger) BitUnpair(BigInteger n)
    {
        var xs = Nat2SetConversion.Nat2Set(n);
        var xsEven = xs.Where(x => x % 2 == 0).ToList();
        var xsOdd = xs.Where(x => x % 2 != 0).ToList();
        BigInteger f(IEnumerable<BigInteger> list) =>
            Nat2SetConversion.Set2Nat(list.Select(x => x / 2).ToFrozenSet());
        return (f(xsEven), f(xsOdd));
    }
}

public class PairingTests
{
    [Fact]
    public void TestBitpair()
    {
        for (var i = 0; i < 100; i++)
        {
            var pair = Pairing.BitUnpair(i);
            var n = Pairing.BitPair(pair);
            Assert.Equal(i, n);
        }
    }
} 