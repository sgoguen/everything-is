using System.Numerics;

namespace EverythingIsCS;

/// <summary>
/// The HFS encoder is defined in Haskell as:
///   hfs = compose (hylo nat_set) nat
/// where nat = compose nat_set set
/// Here we define a “nat encoder” that composes NatIsomorphisms.Nat with FunIsomorphisms.Set.
/// </summary>
public static class Hfs
{
    /// <summary>
    /// The nat encoder: converts BigInteger to List(BigInteger).
    /// (nat = compose nat_set set)
    /// </summary>
    public static Iso<BigInteger, List<BigInteger>> NatEncoder()
    {
        return NatIsomorphisms.Nat().Compose(FunIsomorphisms.Set());
    }

    /// <summary>
    /// The HFS encoder: an isomorphism between HF and List(BigInteger).
    /// (hfs = compose (hylo nat_set) nat)
    /// </summary>
    public static Iso<HF, List<BigInteger>> HfsIso()
    {
        // hylo nat_set: HF <-> BigInteger
        var hyloIso = HereditarilyFinite.Hylo(NatIsomorphisms.Nat());
        // compose with nat encoder: BigInteger <-> List(BigInteger)
        return hyloIso.Compose(NatEncoder());
    }

    /// <summary>
    /// Example: hfs_succ and hfs_pred.
    /// Here we “borrow” (lift) the succ and pred functions along the isomorphism.
    /// </summary>
    public static HF HfsSucc(HF t)
    {
        // Compose HfsIso with the inverse of the nat encoder.
        var iso = HfsIso().Compose(NatEncoder().Invert());
        return iso.Reverse(iso.Forward(t) + 1);
    }

    public static HF HfsPred(HF t)
    {
        var iso = HfsIso().Compose(NatEncoder().Invert());
        return iso.Reverse(iso.Forward(t) - 1);
    }

    /// <summary>
    /// hfs_union: union of two HF trees.
    /// We “borrow2” a binary function along an isomorphism.
    /// </summary>
    public static HF HfsUnion(HF t1, HF t2)
    {
        // Define an isomorphism from HF to List(BigInteger) using:
        // with set hfs = compose (HfsIso) (FunIsomorphisms.Set().Invert())
        var iso = HfsIso().Compose(FunIsomorphisms.Set().Invert());
        // Borrow2: apply a binary function on the fun representation and lift back.
        List<BigInteger> fun1 = iso.Forward(t1);
        List<BigInteger> fun2 = iso.Forward(t2);
        // Use union (set–union)
        var unionFun = fun1.Union(fun2).ToList();
        return iso.Reverse(unionFun);
    }
}