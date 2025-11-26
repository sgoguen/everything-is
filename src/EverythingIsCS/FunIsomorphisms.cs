using System.Collections.Frozen;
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
    extension(IReadOnlySet<BigInteger> set1)
    {
        IReadOnlyList<BigInteger> ToFun() => Set2Fun(set1);
    }
    
    extension(IReadOnlyList<BigInteger> list)
    {
        IReadOnlySet<BigInteger> ToSet() => Fun2Set(list).ToFrozenSet();
    }    
    
    public static Iso<List<BigInteger>, List<BigInteger>> Set()
    {
        return new(Set2Fun, Fun2Set);
    }

    public static List<BigInteger> Set2Fun(List<BigInteger> set)
    {
        var ns = set.OrderBy(x => x).ToList();
        var l = ns.Count;
        var xs = ns.Select(n => n + 1).ToList();
        List<BigInteger> xsExtended = [..xs, 0];
        List<BigInteger> xsPrepended = [0];
        xsPrepended.AddRange(xs);
        var differences = new List<BigInteger>();
        for (var i = 0; i < Math.Min(xsExtended.Count, xsPrepended.Count); i++)
        {
            differences.Add(xsExtended[i] - xsPrepended[i]);
        }
        var funList = differences.Take(l).Select(d => d - 1).ToList();
        return funList;
    }
    
    public static List<BigInteger> Set2Fun(IReadOnlySet<BigInteger> set)
    {
        var ns = set.OrderBy(x => x).ToList();
        var l = ns.Count;
        var xs = ns.Select(n => n + 1).ToList();
        List<BigInteger> xsExtended = [..xs, 0];
        List<BigInteger> xsPrepended = [0];
        xsPrepended.AddRange(xs);
        var differences = new List<BigInteger>();
        for (var i = 0; i < Math.Min(xsExtended.Count, xsPrepended.Count); i++)
        {
            differences.Add(xsExtended[i] - xsPrepended[i]);
        }
        var funList = differences.Take(l).Select(d => d - 1).ToList();
        return funList;
    }
    
    public static List<BigInteger> Fun2Set(IReadOnlyList<BigInteger> fun)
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

public class FunIsomorphismTests
{
    [Fact()]
    public void TestRoundTrip()
    {
        for (int i = 0; i < 100; i++)
        {
            var set1 = Nat2SetConversion.Nat2Set(i);
            var list = FunIsomorphisms.Set2Fun(set1);
            var set2 = FunIsomorphisms.Fun2Set(list);
            Assert.Equal(set1, set2);
        }
    }
}