using System.Numerics;

namespace EverythingIsCS;

/// <summary>
/// Encoding directed graphs.
/// In Haskell:
///   digraph2set ps = map bitpair ps
///   set2digraph ns = map bitunpair ns
///   digraph = compose (Iso digraph2set set2digraph) set
/// (Here we use the fun–encoder for lists.)
/// </summary>
public static class Graphs
{
    public static List<BigInteger> Digraph2Set(List<(BigInteger, BigInteger)> ps)
    {
        return ps.Select(p => Pairing.BitPair(p)).ToList();
    }

    public static List<(BigInteger, BigInteger)> Set2Digraph(List<BigInteger> ns)
    {
        return ns.Select(n => Pairing.BitUnpair(n)).ToList();
    }

    public static Iso<List<(BigInteger, BigInteger)>, List<BigInteger>> DigraphIso()
    {
        var iso = new Iso<List<(BigInteger, BigInteger)>, List<BigInteger>>(
            forward: Digraph2Set,
            reverse: Set2Digraph
        );
        return iso.Compose(FunIsomorphisms.Set());
    }
}