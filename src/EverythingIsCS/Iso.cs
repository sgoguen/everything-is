namespace EverythingIsCS;

public static class Iso
{
    public static Iso<T, U> Create<T, U>(Func<T, U> forward, Func<U, T> reverse) => new(forward, reverse);
}

/// <summary>
/// A generic isomorphism between types T and U.
/// </summary>
public class Iso<T, U>(Func<T, U> forward, Func<U, T> reverse)
{
    public U Forward(T t) => forward(t);
    public T Reverse(U u) => reverse(u);

    /// <summary>
    /// Compose this isomorphism with another.
    /// </summary>
    public Iso<T, V> Compose<V>(Iso<U, V> other)
    {
        return Iso.Create<T, V>(
            t => other.Forward(this.Forward(t)),
            v => this.Reverse(other.Reverse(v))
        );
    }

    /// <summary>
    /// The identity isomorphism.
    /// </summary>
    public static Iso<T, T> Id() => new(x => x, x => x);

    /// <summary>
    /// Borrow: lifts a function on the T–side to the U–side.
    /// </summary>
    public Func<U, U> Borrow(Func<T, T> func) => u => Forward(func(Reverse(u)));

    /// <summary>
    /// Lend: lifts a function on the U–side to the T–side.
    /// </summary>
    public Func<T, T> Lend(Func<U, U> func) => t => Reverse(func(Forward(t)));

    /// <summary>
    /// Inverts an isomorphism.
    /// </summary>
    public Iso<U, T> Invert() => new(reverse, forward);
}