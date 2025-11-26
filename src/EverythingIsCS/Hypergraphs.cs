using System.Numerics;

namespace EverythingIsCS;

/// <summary>
/// Encoding hypergraphs.
/// In Haskell:
///   hypergraph = compose (Iso hypergraph2set set2hypergraph) set
/// where
///   set2hypergraph = map (nat2set . succ)
///   hypergraph2set = map (pred . set2nat)
/// </summary>
public static class Hypergraphs
{
    public static List<List<BigInteger>> Set2Hypergraph(List<BigInteger> ns)
    {
        return ns.Select(n => NatIsomorphisms.Nat2Set(n + 1)).ToList();
    }

    public static List<BigInteger> Hypergraph2Set(List<List<BigInteger>> h)
    {
        return h.Select(lst => NatIsomorphisms.Set2Nat(lst) - 1).ToList();
    }

    public static Iso<List<List<BigInteger>>, List<BigInteger>> HypergraphIso()
    {
        var iso = new Iso<List<List<BigInteger>>, List<BigInteger>>(
            forward: Hypergraph2Set,
            reverse: Set2Hypergraph
        );
        return iso.Compose(FunIsomorphisms.Set());
    }
}