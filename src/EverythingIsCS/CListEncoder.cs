using System.Numerics;

namespace EverythingIsCS;

/// <summary>
/// The clist encoder is defined as:
///   clist = compose (Iso cons2nat nat2cons) nat
/// </summary>
public static class CListEncoder
{
    public static Iso<CList, List<BigInteger>> CListIso()
    {
        var isoCList = new Iso<CList, BigInteger>(
            forward: CListConversions.Cons2Nat,
            reverse: CListConversions.Nat2Cons
        );
        return isoCList.Compose(NatIsomorphisms.Nat());
    }
}