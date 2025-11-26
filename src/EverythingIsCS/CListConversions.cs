using System.Numerics;

namespace EverythingIsCS;

/// <summary>
/// Conversions between natural numbers and cons–lists.
/// </summary>
public static class CListConversions
{
    public static BigInteger ToAtom(BigInteger n) => 2 * n;

    public static BigInteger FromAtom(BigInteger n)
    {
        if (!IsAtom(n)) throw new Exception("Not an atom");
        return n / 2;
    }

    public static bool IsAtom(BigInteger n) => (n % 2 == 0) && (n >= 0);
    public static bool IsCons(BigInteger n) => (n % 2 == 1) && (n > 0);

    public static (BigInteger, BigInteger) Decons(BigInteger n)
    {
        if (!IsCons(n))
            throw new Exception("Not a cons value");
        return Pairing.BitUnpair((n - 1) / 2);
    }

    public static BigInteger Cons(BigInteger x, BigInteger y)
    {
        return 2 * Pairing.BitPair((x, y)) + 1;
    }

    public static CList Nat2Cons(BigInteger n)
    {
        if (IsAtom(n))
            return new CList.Atom(FromAtom(n));
        else if (IsCons(n))
        {
            var (hd, tl) = Decons(n);
            return new CList.Cons(Nat2Cons(hd), Nat2Cons(tl));
        }
        throw new Exception("Invalid nat for CList conversion");
    }

    public static BigInteger Cons2Nat(CList clist)
    {
        if (clist is CList.Atom a)
            return ToAtom(a.Value);
        else if (clist is CList.Cons cons)
            return Cons(Cons2Nat(cons.Head), Cons2Nat(cons.Tail));
        throw new Exception("Unknown CList variant");
    }
}

public class CListTests
{
    [Fact]
    public static void TestIsomorphisms()
    {
        for (BigInteger i = 0; i < 100; i++)
        {
            var list = CListConversions.Nat2Cons(i);
            var n2 = CListConversions.Cons2Nat(list);
            Assert.Equal(i, n2);
        }
    }
}