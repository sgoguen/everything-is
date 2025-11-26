using System.Numerics;

namespace EverythingIsCS;

/// <summary>
/// The HFF encoder is defined as:
///   hff = compose (hylo nat) nat
/// (i.e. we use nat (without the set conversion) on both sides)
/// </summary>
public static class Hff
{
    public static Iso<HF, List<BigInteger>> HffIso()
    {
        var hyloIso = HereditarilyFinite.Hylo(NatIsomorphisms.Nat());
        return hyloIso.Compose(NatIsomorphisms.Nat());
    }
}