# Isomorphisms, algebra of types, and borrowing

## Core model — explanatory reconstruction

An isomorphism between `A` and `B` is a pair of functions:

```text
to   : A -> B
from : B -> A

from (to a) = a
to (from b) = b
```

Both laws matter. An encoder with a decoder that recovers its inputs need not reach every value in the decoder's domain. That distinction matters for “every bit counts,” canonical representations, and dense enumeration.

Composition and inversion give the common foundation:

- If `i : A <-> B` and `j : B <-> C`, then `j.to ∘ i.to` goes from `A` to `C`, and the inverse runs in the opposite order.
- Inversion swaps the two directions.
- Identity gives an isomorphism from a type to itself.

A groupoid is a category in which every arrow is invertible. Here the objects can be types/representation spaces and the arrows their isomorphisms. This gives precise content to the groupoid perspective without claiming an isomorphism exists between arbitrary objects.

## Borrowing operations — direction must be explicit

For `i : A <-> B` and an operation `opB : B -> B -> B`, define an operation on `A`:

```text
opA a1 a2 = i.from (opB (i.to a1) (i.to a2))
```

For a unary operation, the same idea is `i.from ∘ opB ∘ i.to`. Transport in the reverse direction swaps `to` and `from`.

This is the mathematical idea behind borrowing/lending behavior across representations. **Do not infer which direction Steve's methods call `Borrow` or `Lend` from these notes. Read their actual signatures and implementation.**

For a lawful total isomorphism, algebraic laws transfer. An associative binary operation stays associative; an identity element transfers through `from`; commutativity and idempotence transfer as well. The resulting operation can behave very differently from the familiar operation on the target type. A transferred list append on naturals is not automatically addition.

Partial functions, overflow, invalid representations, or broken inverse laws can invalidate that reasoning in an implementation.

## What earlier conversations say exists

**Reported code vocabulary, not source recovered here:**

- An F# `Iso` interface.
- `Compose`, `Invert`.
- `Borrow`, `Borrow2`, `BorrowN`.
- `Lend`, `Lend2`, `LendN`.
- `Fit`, `Retrofit`.
- `withE`, `asE`.
- `nat_set`, `set_list`, encoders.
- Hereditarily finite set/function-or-tree representations, described as `HFSet` and `HFFun`.
- Rank/unrank and hylomorphism-oriented work.
- `hfs_union`, successor, and predecessor examples.

Method bodies, type parameter ordering, and edge-case conventions are not available in this handoff. In particular, the meaning of `Fit` and `Retrofit` should be recovered from code rather than guessed.

The representation chain discussed included naturals, finite sets of naturals, and gap lists. For these mappings, recover ordering and gap conventions from the implementation before publishing numerical examples. Set/list conversions generally require canonical ordering or other restrictions to be bijective.

## Candidate demonstrations from prior discussion

1. **Borrow set union into another representation.** Connects representation changes to a familiar algebraic operation.
2. **Borrow list append onto naturals.** An earlier assistant proposed `let appendBits = nat.Lend2 (@)`. This exact expression is only a prior proposal: `nat`'s type and the method direction must be checked. Ordinary binary digit lists have representation restrictions; use an actual bijection to the intended list domain before claiming a transported monoid.
3. **Transport successor/predecessor through a tree or set encoding.** Useful only after choosing the zero/predecessor convention and checking totality.

Names such as `between`, `convert`, `natToBitSet`, and `bitSetToGaps` were suggested as clearer alternatives. They were not established renames.

## Algebra of types

The finite cardinality intuition is:

| Type construction | Cardinality | Interpretation |
| --- | --- | --- |
| Unit | 1 | One possible value |
| Empty type | 0 | No values |
| Tagged sum `A + B` | `|A| + |B|` | Choose a side, then a value |
| Product `A × B` | `|A| × |B|` | Supply both values |

Examples of isomorphisms include product association, sum association, product symmetry, `A × Unit <-> A`, and distribution of products over sums. These are representation equivalences, not F# definitional type equalities.

**Potential narrative bridge:** isomorphisms can both transport operations and change the representation used by a codec/game. That is the common abstraction linking Tarau-style borrowing to the encoding work.

## Distinctions to preserve

- A bijection of sets does not preserve an independently chosen operation unless that relationship is proved or the operation is transported by construction.
- Finite types cannot be bijective with all naturals. Finite ranking uses a bounded interval.
- A surjection used to generate values may contain duplicates; a bijection does not.
- A good enumeration need not provide good shrinking, balanced sampling, or a useful complexity order.
- Integer overflow and machine integer bounds are separate from mathematical natural numbers.
- Groupoid terminology explains invertible composition; it does not by itself implement enumeration, proof, or a DSL.
