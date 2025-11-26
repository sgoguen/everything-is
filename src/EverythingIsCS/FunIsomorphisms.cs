using System.Numerics;

namespace EverythingIsCS;

/// <summary>
/// In Haskell, the “set” encoder for lists is defined as
///   set = Iso set2fun fun2set
/// where set2fun and fun2set rearrange a set (assumed to be a list without duplicates).
/// Here we assume the input list is already a set (we sort it to be safe).
/// </summary>
public static class FunIsomorphisms
{
    public static Iso<List<BigInteger>, List<BigInteger>> Set()
    {
        return new(Set2Fun, Fun2Set);
    }

    private static List<BigInteger> Set2Fun(List<BigInteger> set)
    {
        var ns = set.OrderBy(x => x).ToList();
        int l = ns.Count;
        var xs = ns.Select(n => n + 1).ToList();
        var xsExtended = new List<BigInteger>(xs);
        xsExtended.Add(0);
        var xsPrepended = new List<BigInteger> { 0 };
        xsPrepended.AddRange(xs);
        var differences = new List<BigInteger>();
        for (int i = 0; i < Math.Min(xsExtended.Count, xsPrepended.Count); i++)
        {
            differences.Add(xsExtended[i] - xsPrepended[i]);
        }
        var funList = differences.Take(l).Select(d => d - 1).ToList();
        return funList;
    }

    private static List<BigInteger> Fun2Set(List<BigInteger> fun)
    {
        var increments = fun.Select(n => n + 1).ToList();
        var scan = new List<BigInteger> { 0 };
        foreach (var inc in increments)
        {
            scan.Add(scan.Last() + inc);
        }
        var setList = scan.Skip(1).Select(x => x - 1).ToList();
        return setList;
    }
}