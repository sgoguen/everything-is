# Encoding games and Lean

## Source of the idea

Earlier work discussed Andrew Kennedy's “Every Bit Counts” and translating its encoding-game ideas into Lean. Paper filenames surfaced in the conversation context:

- `every-bit-counts.pdf`
- `every-bit-counts-the-binary-representation-of-typed-data-and-programs.pdf`

These filenames are retrieval leads, not verified repository paths. The papers were not independently reopened for this handoff. Verify bibliographic details and exact definitions before citing them in the article.

## Exact Lean fragments visible in the conversation context

The following text was supplied in earlier user messages and retained in the available context. It has not been compiled in this handoff.

```lean
structure ISO (α β : Type) where
  toFun : α → β
  invFun : β → α
  left_inv : ∀ x : α, invFun (toFun x) = x
  right_inv : ∀ y : β, toFun (invFun y) = y

def boolIso : ISO Bool (Sum Unit Unit) where
  toFun
  | true => Sum.inl ()
  | false => Sum.inr ()
  invFun
  | Sum.inl () => true
  | Sum.inr () => false
  left_inv x := by cases x <;> rfl
  right_inv y := by cases y <;> rfl

inductive Game : Type → Type 1 where
  | single {α : Type} : ISO α Unit → Game α
  | split {α β γ : Type} : ISO α (Sum β γ) → Game β → Game γ → Game α
```

The retained message also began a `unitIso` definition, but its full text is unavailable here. It has deliberately not been completed and presented as recovered code.

## Reading the finite game

**Explanatory reconstruction:** `single` describes a type with exactly one value, witnessed by an isomorphism to `Unit`. `split` describes a reversible choice between two subgames. A branch decision can be represented by a bit; the game continues until a singleton leaf identifies the value.

The concrete bit convention and decoder result type must be recovered from the code. A useful conceptual decoder returns both a value and unconsumed input; exact-input decoding and prefix decoding are different interfaces.

This inductive game describes finite trees. It cannot directly express the cyclic equation for a game of all naturals simply by referring back to itself as an ordinary inductive value.

## Reported finite-game proof progress

Earlier conversations report these six theorem names as proved:

| Name | What to recover from source |
| --- | --- |
| `dec_enc` | Exact round-trip statement, including leftover input |
| `enc_injective` | Injectivity statement and any premises |
| `enc_prefix` | Exact prefix/extension property; the name alone is insufficient |
| `enc_dec` | Conditions under which decoding then encoding recovers consumed bits |
| `dec_nonredundant` | Precise definition of nonredundancy |
| `every_bit_counts` | Full statement and its relation to the other laws |

**Status:** reported proved in the finite Lean development around November 25–29. No proof files or build were inspected here. Do not claim that a later recursive representation or an F# port inherits those proofs automatically.

Also do not interpret “every bit counts” as “every finite bitstring is a complete codeword.” Some inputs can be incomplete prefixes; a successful prefix decoder can leave a suffix. The theorem's actual quantifiers and interface settle the claim.

## Infinite games and the coalgebra proposal

**Prior direction:** use a state-transition description, rather than trying to store an infinite inductive tree. A coalgebra here means a description that reveals one observation/step of a potentially ongoing structure.

Names recorded in earlier assistant proposals:

- `GameStep S` for a step containing isomorphism information and successor states.
- `GameSystem` with state information and a `step` operation.
- `succIso : ISO Nat (Sum Unit Nat)`.
- `UnaryState` with `unit` and `nat` cases.
- `unaryStep`, `unarySystem`.
- An `Encodes sys state value bits` relation as a possible way to express finite encoding paths.

These are design leads, not recovered declarations. Dependent typing details and universes still need to be read from the real development.

The key termination distinction was:

- A decoder that consumes a bit on each branch can recurse on a finite input, provided its operational rules actually decrease that input.
- An encoder cannot assume arbitrary state transitions eventually reach a leaf. It needs termination/path evidence, a decreasing measure, or an explicit partiality model.

A natural-number example can expose zero versus successor. That does not by itself prove a generic encoder terminates for every user-defined game.

**Reported unresolved work:** generic encoding for the coalgebra design; restoring the six correctness properties for the chosen new model; composition, especially dependent composition; then revisiting the paper's Section 2.3 combinators. Verify the section numbering against the actual paper version.

## Questions to resolve before writing a combined F#/Lean story

1. Does the repository contain only the finite game, or also the proposed state-based version?
2. Which exact definitions do the six proofs refer to?
3. Does the F# design encode the same semantics, or only borrow the idea?
4. Are invalid/incomplete bitstreams explicit in the API?
5. Are there uninhabited branches, filtering, or partial games? Those can change decoder guarantees.
6. Is rank/unrank a separate interpretation from bit encoding? How is their relationship defined?

Lean can provide a concise account of the laws and proof boundary in the article. It need not become the main language of the F# explanation.
