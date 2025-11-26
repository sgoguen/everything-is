using System.Numerics;

namespace EverythingIsCS;

/// <summary>
/// Encoding directed acyclic graphs (DAGs).
/// In Haskell:
///   dag = compose (Iso dag2digraph digraph2dag) digraph
/// where
///   digraph2dag = map (\(x,y) -> (x, y+x+1))
///   dag2digraph = map (\(x,y) -> (x, y-x-1))
/// </summary>
public static class DAG
{
    public static List<(BigInteger, BigInteger)> Digraph2Dag(List<(BigInteger, BigInteger)> ps)
    {
        return ps.Select(p => (p.Item1, p.Item2 + p.Item1 + 1)).ToList();
    }

    public static List<(BigInteger, BigInteger)> Dag2Digraph(List<(BigInteger, BigInteger)> ps)
    {
        return ps.Select(p => (p.Item1, p.Item2 - p.Item1 - 1)).ToList();
    }

    public static Iso<List<(BigInteger, BigInteger)>, List<(BigInteger, BigInteger)>> DagIso()
    {
        return new(Digraph2Dag, Dag2Digraph);
    }
}