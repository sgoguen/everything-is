# Shapeshifting Data Types with *Isomorphisms* & *Hylomorphisms*

[![Paul Tarau](https://ptarau.github.io/image001.jpg)](https://ptarau.github.io/)
*Photograph from [Paul’s homepage](https://ptarau.github.io/).*

**I want to dedicate today’s post to the late Paul Tarau.**

I came across Paul’s work while following along with Tomas Petricek’s class on programming systems. Tomas had his students implement a handful of programming languages, and Prolog was one of them. While looking for Prolog implementations, I kept running into Paul. Java, Python, and several others—I couldn’t keep track.

Something else I discovered about Paul was his interest in **bijective Gödel numberings**: giving every program in a language its own number, so that every program has exactly one number and every number is exactly one program. No gaps, no repeats. I had been playing with that idea for tiny languages like the lambda calculus. Then I found Paul’s paper, [“Everything Is Everything” Revisited](https://wpmedia.wolfram.com/sites/13/2019/03/18-4-6.pdf), with its subtitle about *shapeshifting data types*. I wanted to understand what that meant.

So let’s figure it out together. Paul wrote his version in Haskell. We’ll use F#.

<a id="iso"></a>

## A way there and a way back

Here’s an ordinary F# interface. It has two members, and each one gives us a function:

```fsharp
[<Interface>]
type Iso<'A, 'B> =
    abstract To: ('A -> 'B)
    abstract From: ('B -> 'A)
```

`To` takes an `'A` and gives us a `'B`. `From` goes the other way. That’s the whole interface. We’ll also want a quick way to build one from two functions:

```fsharp
let makeIso (convertTo: 'A -> 'B) (convertFrom: 'B -> 'A) =
    { new Iso<'A, 'B> with
        member _.To = convertTo
        member _.From = convertFrom }
```

Now, here’s the thing. Just because something implements this interface doesn’t mean it’s any good. If both types are `bool`, I could make `To` and `From` both always return `false`. The compiler is perfectly happy. But hand it `true`, and it’s gone. There’s no way back.

That one’s obviously silly, so let’s try one that looks reasonable. Say I want to turn a number into a set of numbers. Easy: take its digits. 42 becomes {2, 4}.

Now go back. {2, 4}… was that 42? Or 24? Or 4,422? We can’t tell. Two different numbers walked in and came out looking identical. Once that happens, nothing can sort them out again.

So the functions can’t just have the right types. They have to *undo each other exactly*. Whichever direction we go, the round trip has to land us right back where we started:

```fsharp
i.From (i.To a) = a     // there and back
i.To (i.From b) = b     // back and there
```

The first rule says nothing gets lost on the way over: two different `a`s never turn into the same `b`. The second says nothing gets skipped: every `b` is something we can reach. Together, they say every `'A` is paired with exactly one `'B`, and every `'B` with exactly one `'A`. Mathematicians call a pairing like that a *bijection*, and a pair of functions that undo each other an *isomorphism*.

F# checks the types. It does **not** check these rules. When we implement `Iso`, we’re making a promise.

> ### What if the compiler held us to it?
>
> In a language like Lean, we can write the promise into the type itself:
>
> ```lean
> structure ISO (α β : Type) where
>   toFun : α → β
>   invFun : β → α
>   left_inv : ∀ a : α, invFun (toFun a) = a
>   right_inv : ∀ b : β, toFun (invFun b) = b
> ```
>
> The last two fields aren’t functions; they’re *proofs* of our two rules (∀ means “for every”). You can’t build one of these without convincing Lean the round trips really work. I love this, because it’s the idea that drew me to Joseph Goguen’s work on algebraic specification: describe a type by its operations *and* the laws they obey. Mathlib calls this [`Equiv`](https://leanprover-community.github.io/mathlib4_docs/Mathlib/Logic/Equiv/Defs.html#Equiv). Back in F#, we’ll keep the promise ourselves.

## Numbers are sets in disguise

My digits idea failed because different numbers could share the same digits. So we need a way of breaking a number into pieces where that *can’t* happen.

Binary does it. Every number has exactly one way to be written in binary, so let’s write 42 in binary and number the positions from the right, starting at zero:

| position | 5 | 4 | 3 | 2 | 1 | 0 |
| --- | --- | --- | --- | --- | --- | --- |
| bit | 1 | 0 | 1 | 0 | 1 | 0 |

The 1s are at positions 1, 3, and 5. So 42 becomes the set **{1, 3, 5}**.

Going back is just as easy. Each position is worth a power of two, so {1, 3, 5} is 2¹ + 2³ + 2⁵ = 2 + 8 + 32 = 42. Try it yourself:

<!-- widget: bits -->

Notice that nothing can go wrong here. Every number has one binary form, so two numbers never collapse into the same set. And every finite set of positions describes some number, so no set gets left out. Both rules hold.

Here it is in F#:

```fsharp
type Nat = bigint

let natToSet (n: Nat) : Set<Nat> =
    let rec loop n position =
        if n = 0I then Set.empty
        elif n % 2I = 1I then Set.add position (loop (n / 2I) (position + 1I))
        else loop (n / 2I) (position + 1I)
    loop n 0I

let setToNat (s: Set<Nat>) : Nat =
    s |> Seq.sumBy (fun position -> pown 2I (int position))

let natSet = makeIso natToSet setToNat
```

So every number *is* a set, just wearing a different outfit. And that raises a fun question.

## What’s the union of two numbers?

We know how to take the union of two sets: put everything from both into one set. But numbers? “The union of 42 and 12” sounds like nonsense.

Except now we have a way across. Turn each number into a set, take the union over there, and bring the answer back:

```fsharp
let union (a: Nat) (b: Nat) : Nat =
    natSet.From (Set.union (natSet.To a) (natSet.To b))
```

42 is {1, 3, 5}. 12 is {2, 3}. Their union is {1, 2, 3, 5}, which is 2 + 4 + 8 + 32 = **46**.

So the union of 42 and 12 is 46. Is that some operation we already know? It’s not addition: 42 + 12 is 54. Play with it below, and pay attention to the columns of bits.

<!-- widget: union -->

Each column is checked on its own. If either number has a 1 there, the answer gets a 1. That’s **bitwise OR**, written `42 ||| 12` in F#. Switch to intersection and you get **bitwise AND**: a 1 only where *both* numbers have one.

We never wrote a line of bit-twiddling code. We wrote a way to turn numbers into sets and back, and OR and AND fell out on their own. We *borrowed* them from sets.

This pattern of converting, doing the work on the other side, and converting back is the heart of Paul’s paper. It comes up so often that the `Iso` type gets helpers for it: `natSet.Lend2 Set.union` builds exactly the `union` function above. The set side lends its operation to the number side.

<!--
Next sections (outline agreed with Steve, not written yet):
- Lending the other way: +1 on sets is binary carry; strange_sort.
- A second iso: sets <-> lists (gaps). Numbers borrow reverse (2008 -> 1135) and append. One hub type; withE / asE.
- Why it's interesting: nth / free enumeration and random generation (FsCheck); apply natSet to its own elements -> trees, Ackermann encoding, the hylomorphism; Gödel numbering, every bit counts.
- Short close back to Paul; link to the playground below.
-->

## Playground

Everything below is the bigger explorer I built while working through the paper. It goes much further than this post: trees, graphs, and more ways of borrowing.
