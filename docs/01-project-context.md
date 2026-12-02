# Project context

## What Steve is trying to explain

**User direction:** explore the connection between the algebra of types, reversible representations, and Paul Tarau's work on bijections and borrowing operations. Keep the immediate article recognizably about F#.

The working title/theme “everything is” expresses an interest in moving between representations: numbers, lists, sets, trees, syntax, and other structures. It is not a claim that every type is bijective with every other type. Cardinality, restrictions on representations, computability, and the chosen operations matter.

Steve's stated priority in the recent Advent conversation was explaining something he cares about, rather than merely shipping a thing. He was still choosing the central story. Do not treat a previous assistant outline as an agreed article specification.

## Immediate writing context

- F# Advent 2026 article, with a stated deadline of December 3, 2026.
- Previous Advent article: “Happy F# Advent” (December 2, 2025), associated with DenseCheck.
- Desired ingredients: algebra of types, Tarau's borrow/lend perspective, possibly active patterns, and a useful F# DSL.
- Steve explicitly asked whether his Lean `ISO`/`Game` work could contribute while keeping the article F#-centric.
- He asked to explore operator overloading; that was exploration, not a final choice over computation expressions or ordinary functions.
- Verified software matters to him. F# examples should distinguish executable laws and testing from machine-checked proofs.

The deadline is historical planning context for this handoff. A future session should not assume it is still upcoming.

## Relevant project background

Steve has explored bijective Gödel numberings, natural-number-to-AST mappings, dense enumeration, and property-based testing. Related work includes DenseCheck, an RBAC access-rule enumerator, closed lambda terms, pairing functions, and tree-oriented representations.

The recurring appeal is compositionality: describe small pieces, combine them, and use the resulting structure to encode, decode, enumerate, test, or transfer an operation. Avoid collapsing these into one capability without specifying its laws.

Earlier discussions also considered promoting descriptions into lists, sets, and other containers. That motivates a reusable algebra rather than a one-off Boolean codec.

## Longer-term research direction

**User interest:** an LLM-assisted computational laboratory for exploring descriptions, examples, counterexamples, translations, and conditions producing particular outputs. Steve mentioned a minimal language/transpiler, possible verification, and RBAC as concrete scenarios. A plugin or MCP server was a possible interface.

**Prior proposals, not accepted architecture:** first-class `Structure`, `Theory`, `Morphism`, and `Evidence`; operations such as `inhabit`, `refute`, `constrain`, `distinguish`, `compose`, and `fork`; workspace tools such as `define`, `inspect`, and `query`.

A representative earlier example was:

```fsharp
let authorize suspended admin owner =
    if suspended then false
    elif admin then true
    else owner
```

Its authorization condition is `not suspended && (admin || owner)`. This illustrates asking for conditions on inputs, not a claim that arbitrary programs are invertible.

Keep this larger research direction separate from the article's minimum useful demonstration. No evidence establishes an implemented laboratory or an agreed service architecture.

## Collaboration preferences relevant here

- Be explicit about recovered code versus a newly proposed sketch.
- Explain mathematical vocabulary briefly, without flattening meaningful distinctions.
- Do not praise every possible direction as equally good. Help choose a coherent explanation.
- Prefer small, inspectable examples whose laws can be stated clearly.
- Check the repository before replacing existing abstractions or inventing a new API.
- Keep unrelated personal context out of the project documentation.
