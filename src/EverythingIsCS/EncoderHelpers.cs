using System.Numerics;

namespace EverythingIsCS;

/// <summary>
/// Some helper functions analogous to the Haskell functions nth, nths, stream_of, etc.
/// </summary>
public static class EncoderHelpers
{
    /// <summary>
    /// with: given two encoders (isomorphisms) enc1 : Iso<A,R> and enc2 : Iso<B,R>,
    /// define with(enc1, enc2) = enc1.Compose(enc2.Invert())
    /// </summary>
    public static Iso<T, U> With<T, U, R>(Iso<T, R> enc1, Iso<U, R> enc2)
    {
        return enc1.Compose(enc2.Invert());
    }

    /// <summary>
    /// as: given two encoders encA and encB, as(encA, encB) is a function B -> A.
    /// (In Haskell: as that this = to (with that this))
    /// </summary>
    public static Func<U, T> As<T, U, R>(Iso<T, R> encA, Iso<U, R> encB)
    {
        return u => With(encA, encB).Reverse(u);
    }

    /// <summary>
    /// nth: given an encoder for type T and a natural number n,
    /// decode the nth element.
    /// (In Haskell: nth thing n = as thing nat n)
    /// Here, we assume that our “nat encoder” is NatIsomorphisms.Nat() composed (if needed) with a fun–encoder.
    /// </summary>
    public static T Nth<T>(Iso<T, List<BigInteger>> encoder, BigInteger n,
        Iso<BigInteger, List<BigInteger>> natEnc)
    {
        return As(encoder, natEnc)(n);
    }
}