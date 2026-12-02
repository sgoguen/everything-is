# F# DSL design exploration

## User direction and current status

Steve wants to explore useful F# syntax for composing the ideas. He has specifically raised computation expressions, active patterns, ordinary combinators/fluent APIs, and operator overloading. None is established as the final interface.

**All signatures below are explanatory sketches, not recovered or compiled implementation.** Existing source should determine naming and parameter order.

## A possible semantic core

Prior discussion separated domain descriptions, their composition algebra, and interpretations such as encoding or enumeration. A small function-based core could be expressed schematically as:

```text
one     : Game<unit>
sum     : Game<A> -> Game<B> -> Game<Choice<A,B>>
product : Game<A> -> Game<B> -> Game<A * B>
via     : Iso<A,B> -> Game<A> -> Game<B>
```

This is one chosen orientation for `via`, not a claim about Steve's implementation. If `i.to : A -> B`, the transported game encodes `b` using the old encoder on `i.from b`, and decodes to `B` by applying `i.to` to the decoded `A`.

The laws of the isomorphism matter because an arbitrary function `A -> B` can lose information. A reversible codec cannot generally support ordinary `map` with the same guarantees. An `imap`-style operation accepts both directions, or preferably an `Iso` packaging their relationship.

F# can package functions without checking their inverse laws. Testing those laws helps; it is not equivalent to Lean carrying proofs in the structure.

## Proposed operators

An earlier assistant suggested the following vocabulary:

| Token | Intended role in the proposal |
| --- | --- |
| `one` | Singleton/unit building block |
| `.+.` | Sum composition |
| `.*.` | Product composition |
| `>->` | Isomorphism composition |
| `invert` | Reverse an isomorphism |
| `<~` | Representation transport; exact operand orientation still open |

Treat these as candidate spellings. The previous overload sketches were experimental and uncompiled. Check F# parsing, precedence, inference, generic constraints, and member resolution before including any operator expression in an article.

Distinguish defining an ordinary custom operator function from implementing overloaded static operators on types. They have different implementation and inference implications. Prefer whichever supports the explanation with less machinery.

## Computation expressions

Steve asked specifically about starting with `YieldFrom` and `Combine`, and about the other combinators that do not fit neatly into a computation-expression builder.

Prior proposals included separate product and sum builders, plus possible `Delay` and `Run` members. The intention was to let multiple `yield!` descriptions compose.

**Unresolved, requiring a compiler experiment:**

- Which minimal member set supports the exact desired syntax?
- Can each `yield!` have a distinct result type?
- What nesting and association of tuples or choices does translation produce?
- Does the builder need `Zero` for any advertised syntax?
- Does `Delay` merely defer construction, or does it participate in genuinely recursive descriptions?
- Would `MergeSources`/applicative syntax communicate product composition more clearly?
- What semantics could a `Bind` preserve, rather than just making the syntax compile?

Do not state that `YieldFrom` and `Combine` alone support every desired block shape. The actual translation must be checked for the selected example. Ordinary functions remain useful even if a builder is added.

The official reference supplied by Steve is:

<https://learn.microsoft.com/en-us/dotnet/fsharp/language-reference/computation-expressions>

It was not reopened for this handoff. Consult it during implementation rather than treating these notes as a language-specification substitute.

## Dependent composition

An intriguing extension makes the next description depend on an earlier value. To preserve reversibility, the result may need to retain the information that selects the continuation. Arbitrarily forgetting that information can break invertibility.

Earlier discussion called this dependent product or information-preserving `Bind`. No accepted F# representation or verified implementation is recorded. Keep it out of the minimal article unless it earns its complexity through a small working example.

## Active patterns

**User interest:** connect borrowing and representation changes to F# active patterns.

A possible explanatory use is matching a value through an alternative representation. An active pattern exposes a view; it does not itself supply or prove a reverse constructor. Keep the two directions visible in the `Iso` even if matching syntax uses only one.

No exact active-pattern definition was recovered. Build the example from the existing conversion functions after inspecting the repo.

## Rank/unrank and a proposed combined Game API

An earlier assistant proposed a `Game<'T>` surface with `Size`, `Rank`, `Unrank`, `Encode`, and `Decode`, and combinators `sum`, `product`, `via`, and `between`.

This is not an established unified design. Clarify before adopting it:

- `Size` has straightforward meaning for a finite domain; infinite domains need a different representation or separate abstraction.
- `Unrank` for a finite type must address out-of-range input.
- A rank order is not automatically induced by any particular variable-length bit encoding.
- `between` based on shared ranks requires compatible rank domains and cardinalities.
- Empty domains fit type algebra but are not represented by a singleton-or-inhabited-split game without extensions.
- Lists and trees introduce recursion and potentially infinite cardinality.

## Useful implementation order — new recommendation

1. Recover the existing `Iso` API and one concrete representation pair.
2. State and check round-trip laws.
3. Implement or reuse one operation transport example.
4. Add a small `sum`/`product`/`via` example if it supports the chosen article story.
5. Compare a plain-function spelling with one operator spelling.
6. Add a CE or active pattern only when the resulting explanation improves.

This sequence is a proposed next step, not a retrospective claim about work already done.
