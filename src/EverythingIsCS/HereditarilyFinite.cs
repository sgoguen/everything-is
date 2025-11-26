using System.Numerics;

namespace EverythingIsCS;

/// <summary>
/// Functions for ranking/unranking (i.e. converting between HF and numbers)
/// </summary>
public static class HereditarilyFinite
{
    /// <summary>
    /// Unrank: given a function f : BigInteger -> List(BigInteger) and a natural number n,
    /// construct the hereditarily finite tree.
    /// </summary>
    public static HF Unrank(Func<BigInteger, List<BigInteger>> f, BigInteger n)
    {
        var xs = f(n);
        var children = xs.Select(x => Unrank(f, x)).ToList();
        return new HF(children);
    }

    /// <summary>
    /// Rank: given a function g : List(BigInteger) -> BigInteger and a hereditarily finite tree,
    /// compute its rank.
    /// </summary>
    public static BigInteger Rank(Func<List<BigInteger>, BigInteger> g, HF t)
    {
        var xs = t.Children.Select(child => Rank(g, child)).ToList();
        return g(xs);
    }

    /// <summary>
    /// tsize: size of a hereditarily finite tree.
    /// Defined as: tsize t = rank(xs => 1 + sum(xs)) t
    /// </summary>
    public static BigInteger TSize(HF t)
    {
        return Rank(xs => 1 + xs.Aggregate(BigInteger.Zero, (a, b) => a + b), t);
    }

    /// <summary>
    /// Hylo: given an isomorphism Iso<BigInteger, List(BigInteger)>,
    /// build the corresponding isomorphism between HF and BigInteger.
    /// (hylo (Iso f g) = Iso (rank g) (unrank f))
    /// </summary>
    public static Iso<HF, BigInteger> Hylo(this Iso<BigInteger, List<BigInteger>> iso)
    {
        return new(
            forward: t => Rank(iso.Reverse, t),
            reverse: n => Unrank(iso.Forward, n)
        );
    }

    /// <summary>
    /// Hylos: for lists of HF (i.e. the children)
    /// </summary>
    public static Iso<List<HF>, List<BigInteger>> Hylos(this Iso<BigInteger, List<BigInteger>> iso)
    {
        return new(
            forward: ts => ts.Select(t => Rank(iso.Reverse, t)).ToList(),
            reverse: ns => ns.Select(n => Unrank(iso.Forward, n)).ToList()
        );
    }
}