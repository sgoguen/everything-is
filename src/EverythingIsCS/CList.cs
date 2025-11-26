using System.Numerics;

namespace EverythingIsCS;

/// <summary>
/// A cons–list is either an Atom (with a natural number) or a Cons (of two CLists).
/// </summary>
public abstract class CList
{
    public class Atom : CList
    {
        public BigInteger Value { get; }
        public Atom(BigInteger value) { Value = value; }
        public override string ToString() => $"Atom({Value})";
        public override bool Equals(object obj) =>
            obj is Atom a && Value.Equals(a.Value);
        public override int GetHashCode() => Value.GetHashCode();
    }

    public class Cons : CList
    {
        public CList Head { get; }
        public CList Tail { get; }
        public Cons(CList head, CList tail) { Head = head; Tail = tail; }
        public override string ToString() => $"Cons({Head}, {Tail})";
        public override bool Equals(object obj) =>
            obj is Cons c && Head.Equals(c.Head) && Tail.Equals(c.Tail);
        public override int GetHashCode() => Head.GetHashCode() * 31 + Tail.GetHashCode();
    }
}