# Provenance and resume prompt

## How these notes were assembled

These files use conversation excerpts available in the current session and a targeted retrieval of prior conversation context. They are a synthesis, not full transcripts. The local Mac repository was not accessible. No GitHub copy was inspected, no original project build was run, and no new implementation was validated.

Only the Lean fragments explicitly identified in `03-encoding-games-and-lean.md` are presented as retained user-supplied source text. Other code/formulas are labeled as explanations or earlier proposals. API names can be useful search leads even where their full signatures are unavailable.

Some earlier summaries say the Lean proofs were verified. That is preserved as reported progress, not independent confirmation. Earlier assistant claims and designs should not be promoted to user decisions.

## Conversation trail

| Approximate date | Conversation/topic | Relevant context |
| --- | --- | --- |
| November 25–26, 2026 | Every Bit Counts / Lean translation | `ISO`, finite `Game`, six reported proofs, interest in infinite games |
| November 29, 2026 | Branch: Translate Section 2.1 to Lean | `YieldFrom`/`Combine`, additional combinators, `imap`, lists/sets, possible DSL |
| November 29, 2026 | LLM Computational Laboratory Design | Descriptions, backwards questions, translations, RBAC, possible MCP interface |
| November 30–December 1, 2026 | F# Article Ideas | Tarau, groupoids, borrow/lend, active patterns, verified-software concern |
| December 1, 2026 | Branch: F# Article Ideas | Algebra of types plus Lean games, F# focus, operator DSL exploration |
| December 1, 2026 | Car conversation about Advent | Still choosing the story; explaining something matters more than shipping for its own sake |
| December 1, 2026 | This handoff request | Package enough context as Markdown to resume in project mode |

Dates are approximate for older discussions because retained summaries and timezone boundaries differ. Conversation titles are retrieval aids, not guaranteed exact document titles.

## Reference leads

- Steve-supplied official F# computation expression reference: <https://learn.microsoft.com/en-us/dotnet/fsharp/language-reference/computation-expressions>
- “Every Bit Counts,” associated in the conversation with Andrew Kennedy; recover the paper and verify full bibliographic details before publication.
- Paul Tarau's work on bijections, groupoids, and borrowing/lending operations; the exact paper/version/link underlying Steve's source was not recovered. Check repository comments or ask for that particular source if necessary.
- DenseCheck and the 2025 “Happy F# Advent” article are prior project context; no verified URL was recovered.

No external source was reopened to research new technical claims for these notes. Mathematical explanations are reconstructions; source-specific attributions need checking against the actual source before quotation or publication.

## Ready-to-paste resume prompt

```text
We are resuming my everything-is project. Read the Markdown handoff in
docs/context/everything-is-handoff/ (or the attached handoff files), starting
with README.md. These are conversation notes, not an authoritative account
of the current code.

My original local repository is:
/Users/sgoguen/projects/github.com/sgoguen/everything-is
Use the actual checkout made available in this session. If that path is not
accessible, tell me what access is missing rather than pretending you read it.

The immediate goal is a coherent F# explanation connecting isomorphisms,
the algebra of types, and Paul Tarau's borrowing/lending ideas. I am also
interested in connecting the Lean Every Bit Counts ISO/Game work, but keep
the article F#-centric. Operators, active patterns, and computation
expressions are candidate tools, not requirements to cram in.

First inspect the repo and applicable AGENTS.md instructions. Preserve my
local changes. Find the existing Iso/borrow/lend code, any F# game or DSL,
and the Lean definitions/proofs. Reconcile them with the notes and report
what is actually implemented, what builds, and what is still a proposal.
Do not assume the reported six finite-game proofs apply to recursive games
or to the F# code. Check actual theorem statements and implementations.

Then help me choose one small, compelling executable example and develop
the explanation around it. I care about explaining an interesting idea,
not adding architecture for its own sake. Make clear when code is recovered,
newly sketched, compiled, tested, or proved. The Advent deadline mentioned
in the notes was December 3, 2026; account for the current date before
using that as an active planning constraint.
```

If imported elsewhere, adjust the first path in the prompt. These notes are documentation rather than standing instructions that override the repository's own guidance.
