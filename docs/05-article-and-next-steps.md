# Article plan, decisions, and next steps

## A possible central claim

**New synthesis for this handoff, not an agreed title or thesis:**

> Once we describe a representation change in both directions, we can reuse more than values: we can transport operations and compose descriptions of data.

This connects the algebra of types, Tarau-inspired borrowing, and encoding games without requiring the article to explain every part of the research project.

## Proposed article shape

1. **Begin with one surprising executable example.** Use an operation on one representation that becomes a meaningful new operation on another. Choose between borrowed set union and list append after inspecting the existing code.
2. **Expose the two-way conversion.** Introduce `Iso`, its two laws, composition, and inversion in ordinary F#.
3. **Derive borrowing.** Show the conversion–operation–conversion expression before wrapping it in a method or operator. State one transferred law.
4. **Connect to algebra of types.** Use sums and products to show how reversible descriptions are assembled.
5. **Show one F# affordance.** Operators, active patterns, or a small computation expression should make the example easier to understand. Avoid presenting three unrelated DSLs.
6. **Optional encoding-game bridge.** Explain that the same isomorphism idea lets a type be described as reversible choices. Include Lean proof context only to clarify guarantees.
7. **Close with a specific next question.** For example, recursively describing lists/trees or proving an extension. Avoid promising a complete general laboratory.

If that is too broad, split it into a borrowing article and a later encoding-game article. The connection can be a short closing section instead of a second full implementation.

## Decision ledger

| Question | Current evidence/status |
| --- | --- |
| Keep the article F#-centric? | Yes: explicit user direction |
| Combine algebra of types with Tarau's ideas? | Explicit interest; exact balance open |
| Use Lean as supporting context? | User asked to incorporate the work; extent open |
| Make operators the final public API? | Open; user requested exploration |
| Require a computation expression? | Open; explored repeatedly, not a fixed requirement |
| Use active patterns? | Open possibility |
| One unified game/rank/codec abstraction? | Prior proposal, not established |
| Support infinite games in the immediate article? | Open; significant proof/termination questions |
| Implement an MCP laboratory now? | No such commitment recorded |
| Rewrite existing code? | No; inspect and reconcile first |

## First session with the repository

1. Read applicable `AGENTS.md` files and inspect repository status. Preserve local changes.
2. Identify project files, language/toolchain versions, entry points, tests, and examples.
3. Locate `Iso`, borrow/lend methods, `nat_set`, `set_list`, HF representations, and any F# game or builder code.
4. Locate Lean `ISO`, `Game`, encoder/decoder definitions, theorem statements, and any state-based game experiment.
5. Compare actual definitions with the reported progress in these notes.
6. Run the repository's relevant build/check commands. Record exact results without claiming broader verification.
7. Identify one example already closest to a compelling explanation. Make that the first vertical slice.

Search leads, not assumed file names:

```text
Iso ISO Compose Invert Borrow Borrow2 BorrowN Lend Lend2 LendN
Fit Retrofit withE asE nat_set set_list HFSet HFFun hfs_union
Game GameStep GameSystem succIso UnaryState Encodes
dec_enc enc_injective enc_prefix enc_dec dec_nonredundant every_bit_counts
YieldFrom Combine Delay Run MergeSources imap
```

## Validation relevant to the technical claims

- Check inverse laws on representative and boundary values; exhaust finite domains where feasible.
- Check the borrowing example against its explicit transport formula.
- Check a transferred algebraic law, such as associativity, with suitable examples/tests; distinguish this from a universal proof.
- Exercise zero, empty sets/lists, singleton values, and invalid/out-of-range ranks where applicable.
- For codecs, test truncated input, leftover bits, round trips, and any claimed canonical representation property.
- For Lean, inspect theorem assumptions and build the exact files being cited.
- Compile every F# snippet used in the article, especially operator and CE syntax.

These are targeted checks for the claims the article makes, not a requirement to build a large new test framework.

## Scope risks

- Spending the whole article on syntax while leaving the interesting operation unexplained.
- Presenting an elegant assistant sketch as existing working code.
- Conflating a finite verified game with a generic recursive codec.
- Treating tests in F# as proof of inverse laws.
- Overloading “everything is” into a universal mathematical assertion.
- Expanding the deadline-driven article into a language, theorem prover, and MCP service at once.

## A concrete next-session outcome

Aim for one compiled example, the precise laws it depends on, an explanation of what makes it interesting, and a short list of remaining gaps. Choose the article outline after seeing that example run.
