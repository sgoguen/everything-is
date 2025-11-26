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

public class HffTests
{
    [Fact]
    public static void HffIsomorphisms()
    {
        var iso = Hff.HffIso();
        for (var i = 0; i < 100; i++)
        {
            var set1 = NatIsomorphisms.Nat2Set(i);
            var set1b = Nat2SetConversion.Nat2Set(i).ToList();
            Assert.Equal(set1, set1b);
            var hf = iso.Reverse(set1);
            var set2 = iso.Forward(hf);
            Assert.Equal(set1.Count, set2.Count);
            Assert.Equal(set1, set2);
        }
    }
}