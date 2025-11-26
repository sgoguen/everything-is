using System.Numerics;

namespace EverythingIsCS;

/// <summary>
/// The clist encoder is defined as:
///   clist = compose (Iso cons2nat nat2cons) nat
/// </summary>
public static class ClistEncoder
{
    public static Iso<CList, List<BigInteger>> ClistIso()
    {
        var isoClist = new Iso<CList, BigInteger>(
            forward: CListConversions.Cons2Nat,
            reverse: CListConversions.Nat2Cons
        );
        return isoClist.Compose(NatIsomorphisms.Nat());
    }
}