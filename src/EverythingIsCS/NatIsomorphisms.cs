using System.Collections.Frozen;
using System.Numerics;

namespace EverythingIsCS;

/// <summary>
/// This module corresponds to Haskell’s nat2set / set2nat.
/// A natural number is encoded as the set of exponents at which its binary expansion has a 1.
/// (For example, 42 (binary 101010) becomes [1,3,5].)
/// </summary>
[Obsolete("Use Nat2SetConversion instead")]
public static class NatIsomorphisms
{
    /// <summary>
    /// The isomorphism (nat2set, set2nat).
    /// (Type: BigInteger <-> List(BigInteger))
    /// </summary>
    public static Iso<BigInteger, List<BigInteger>> Nat() => new(Nat2Set, Set2Nat);

    /// <summary>
    /// Converts a natural number into the list of exponents for its 1–bits.
    /// For example, 42 (101010₂) becomes [1,3,5].
    /// </summary>
    public static List<BigInteger> Nat2Set(BigInteger n)
    {
        if (n < 0)
            throw new ArgumentOutOfRangeException(nameof(n), "n must be nonnegative");

        var result = new List<BigInteger>();
        var exponent = 0;
        while (n > 0)
        {
            if ((n & 1) == 1)
                result.Add(exponent);
            n >>= 1;
            exponent++;
        }
        return result;
    }

    /// <summary>
    /// Converts a list of exponents back into a natural number.
    /// For example, [1,3,5] becomes 2¹ + 2³ + 2⁵ = 42.
    /// </summary>
    public static BigInteger Set2Nat(List<BigInteger> set)
    {
        return set.Aggregate(BigInteger.Zero, (n, exp) => n + (BigInteger.One << (int)exp));
    }
}

public class NatIsomorphismTests
{
    [Fact]
    public void TestNat2SetAndBack()
    {
        for (var i = 0; i < 100; i++)
        {
            var set = NatIsomorphisms.Nat2Set(i);
            var n = NatIsomorphisms.Set2Nat(set);
            Assert.Equal(i, n);
        }
    }
}