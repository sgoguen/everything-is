using System.Numerics;

namespace EverythingIsCS;

public class EncodingTests
{
    [Fact]
    public void TestIsoIdentityAndCompose()
    {
        var iso1 = new Iso<int, int>(x => x + 1, x => x - 1);
        var iso2 = new Iso<int, int>(x => x * 2, x => x / 2);
        var composed = iso1.Compose(iso2);
        Assert.Equal(22, composed.Forward(10)); // (10+1)*2 = 22
        Assert.Equal(10, composed.Reverse(22));   // (22/2)-1 = 10
    }

    [Fact]
    public void TestNatIsomorphism()
    {
        var natIso = NatIsomorphisms.Nat();
        BigInteger n = 42;
        var set = natIso.Forward(n);
        var n2 = natIso.Reverse(set);
        Assert.Equal(n, n2);
        // 42 in binary is 101010 so expect exponents [1,3,5]
        var expected = new List<BigInteger> { 1, 3, 5 };
        Assert.Equal(expected, set);
    }

    [Fact]
    public void TestFunIsomorphism()
    {
        var setEnc = FunIsomorphisms.Set();
        var original = new List<BigInteger> { 1, 3, 5 };
        var fun = setEnc.Forward(original);
        var roundtrip = setEnc.Reverse(fun);
        Assert.Equal(original.OrderBy(x => x), roundtrip.OrderBy(x => x));
    }

    [Fact]
    public void TestHfsIsomorphism()
    {
        // Build an HF tree by unranking 0 (should be the empty set)
        var hf = HereditarilyFinite.Unrank(NatIsomorphisms.Nat().Forward, 0);
        // Now, roundtrip using Hfs encoder
        var hfsIso = Hfs.HfsIso();
        var encoded = hfsIso.Forward(hf);
        var hf2 = hfsIso.Reverse(encoded);
        Assert.Equal(hf.ToString(), hf2.ToString());
    }

    [Fact]
    public void TestHffIsomorphism()
    {
        // Use a nontrivial natural number (say 42)
        var hf = HereditarilyFinite.Unrank(NatIsomorphisms.Nat().Forward, 42);
        var hffIso = Hff.HffIso();
        var encoded = hffIso.Forward(hf);
        var hf2 = hffIso.Reverse(encoded);
        Assert.Equal(hf.ToString(), hf2.ToString());
    }

    [Fact]
    public void TestPairing()
    {
        var pair = ((BigInteger)60, (BigInteger)26);
        var n = Pairing.Bitpair(pair);
        var pair2 = Pairing.Bitunpair(n);
        Assert.Equal(pair, pair2);
    }

    [Fact]
    public void TestNat2Isomorphism()
    {
        var nat2Iso = Nat2Isomorphism.Nat2();
        var originalPair = ((BigInteger)60, (BigInteger)26);
        var encoded = nat2Iso.Forward(originalPair);
        var decodedPair = nat2Iso.Reverse(encoded);
        Assert.Equal(originalPair, decodedPair);
    }

    [Fact]
    public void TestCListIsomorphism()
    {
        // Try converting a natural number to a CList and back.
        BigInteger n = 123456789;
        var list = CListConversions.Nat2Cons(n);
        var n2 = CListConversions.Cons2Nat(list);
        Assert.Equal(n, n2);
    }

    [Fact]
    public void TestDigraph()
    {
        var digraph = new List<(BigInteger, BigInteger)>
        {
            (0,0), (1,1), (2,0), (2,1), (3,1), (0,2), (1,2), (0,3)
        };
        var iso = Graphs.DigraphIso();
        var encoded = iso.Forward(digraph);
        var roundtrip = iso.Reverse(encoded);
        Assert.Equal(digraph, roundtrip);
    }

    [Fact]
    public void TestDag()
    {
        var dagEdges = new List<(BigInteger, BigInteger)>
        {
            (0,1),(1,2),(0,2),(1,3),(2,3),(3,4),(4,5),(1,6)
        };
        var dagIso = Dag.DagIso();
        var encoded = dagIso.Forward(dagEdges);
        var roundtrip = dagIso.Reverse(encoded);
        Assert.Equal(dagEdges, roundtrip);
    }

    [Fact]
    public void TestHypergraph()
    {
        var hypergraph = new List<List<BigInteger>>
        {
            new List<BigInteger>{0},
            new List<BigInteger>{2},
            new List<BigInteger>{0,2},
            new List<BigInteger>{0,1,2},
            new List<BigInteger>{3},
            new List<BigInteger>{0,3},
            new List<BigInteger>{1,3},
            new List<BigInteger>{0,1,3}
        };
        var iso = Hypergraphs.HypergraphIso();
        var encoded = iso.Forward(hypergraph);
        var roundtrip = iso.Reverse(encoded);
        Assert.Equal(hypergraph, roundtrip);
    }

    [Fact]
    public void TestNth()
    {
        // For example, using the nat encoder itself.
        var natEnc = Nat2SetConversion.Nat();
        // nth nat 42 should be the same as natEnc.Reverse( natEnc.Forward(42) )
        //		var result = EncoderHelpers.Nth(natEnc.Compose(FunIsomorphisms.Set()), 42, natEnc);
        //		Assert.Equal(42, NatIsomorphisms.Set2Nat(result));
    }
}