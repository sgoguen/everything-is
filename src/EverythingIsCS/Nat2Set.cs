using System.Collections.Frozen;
using System.Numerics;

namespace EverythingIsCS;

public static class Nat2SetConversion
{
    /// <summary>
    /// The isomorphism (nat2set, set2nat).
    /// (Type: BigInteger <-> List(BigInteger))
    /// </summary>
    public static Iso<BigInteger, IReadOnlySet<BigInteger>> Nat() => new(Nat2Set, Set2Nat);

    /// <summary>
    /// Converts a natural number into the list of exponents for its 1–bits.
    /// For example, 42 (101010₂) becomes [1,3,5].
    /// </summary>
    public static IReadOnlySet<BigInteger> Nat2Set(BigInteger n)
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
        return result.ToFrozenSet();
    }

    /// <summary>
    /// Converts a list of exponents back into a natural number.
    /// For example, [1,3,5] becomes 2¹ + 2³ + 2⁵ = 42.
    /// </summary>
    public static BigInteger Set2Nat(IReadOnlySet<BigInteger> set)
    {
        return set.Aggregate(BigInteger.Zero, (n, exp) => n + (BigInteger.One << (int)exp));
    }
}

public class Nat2SetConversionTests
{
    [Fact]
    public void TestNat2SetAndBack()
    {
        for (var i = 0; i < 100; i++)
        {
            var set = Nat2SetConversion.Nat2Set(i);
            var n = Nat2SetConversion.Set2Nat(set);
            Assert.Equal(i, n);
        }
    }
}