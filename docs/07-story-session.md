# Story session — December 2, 2026

## Steve's direction tonight

We are going to talk and write the page together. The immediate request is to get oriented and take notes, not to rewrite the site before the conversation.

- The subject is changing data representations with isomorphisms; “shape-shifting data types” is a working description, not a settled title.
- The current page does not walk readers through the premise. Steve described it as having “no heart, no soul.”
- Steve likes walking people through a premise **with code**.
- The writing should sound like Steve. Let his explanation in this conversation supply the voice and motivation rather than inventing a personal story for him.
- The earlier handoff outlines are proposals, not an agreed narrative.

## What was observed

Opened both the running local page at <http://localhost:5173/> and the published page at <https://sgoguen.github.io/everything-is/>. Their initial rendered content and section order matched; this was not a byte-for-byte deployment comparison.

Current sequence:

1. Large title about isomorphisms and hylomorphisms, an assertion that numbers can represent all the featured structures, and a number picker.
2. Nine simultaneous views: natural, finite set, gap list, pair, hereditarily finite set, ordered rose tree, directed graph, DAG, hypergraph.
3. Hub-based conversion explorer, introduced as an isomorphism groupoid.
4. Borrowing workbench: successor, predecessor, union, intersection, symmetric difference, append, addition, reversal, pair swap.
5. Recursive unfolding traces for the two tree representations.
6. A bounded executable law checker.
7. Tabbed F# snippets and a Tarau reference/tribute.

Initial value 42 appears as `{1, 3, 5}`, gap list `[1; 1; 1]`, and bit-interleaved pair `(0, 7)`.

**Editorial assessment, not an agreed plan:** the page presents the destination before building the reader's understanding. It offers many controls and mathematical names at once; the substantial code explanation is at the end. There is useful material here, but the next step is to find the question/example that makes a reader want the next piece of code. We have not chosen that opening yet.

## Where we will edit

| File | Role |
| --- | --- |
| `web/src/App.fs` | Page copy, section order, interactive state and controls, and manually embedded code snippets. One large Feliz `App` component. Primary place for narrative edits. |
| `web/src/Iso.fs` | Actual F# implementation: two-way conversions, composition, borrow/lend, active pattern, function/pair/list lifting, CE, encoders, operation metadata, traces, bounded checks. Some explanatory copy also lives here. |
| `web/src/Visuals.fs` | SVG renderers for sets/trees/graphs and the conversion hub. |
| `web/src/styles.css` | Typography, layout, cards, workbench, code blocks, responsive rules. |
| `web/src/Main.fs` | React root and stylesheet import. |
| `web/index.html` | Browser document shell/title. |
| `web/package.json` | `dev` watches F# with Fable and runs Vite; `build` compiles Fable and builds the static bundle. |
| `.github/workflows/pages.yml` | Builds/deploys on relevant pushes to `main`, or manual dispatch. |

The web project targets .NET 10 and uses Fable, Feliz, React 18, and Vite. Steve already has `npm run dev` running. Edit F# source, not generated `web/src/fable` output. No server restart was needed for orientation.

The earlier `docs/01`–`06` notes provide motivation and exploratory designs. `docs/Iso.fsx` and `docs/Game.fsx` are additional source material. `ADVENT_ARTICLE.md` is a separate enumeration/property-testing draft, not the copy rendered by this site and not tonight's agreed story.

## Details to retain when we write

- Code snippets in `App.fs` are strings, not automatically extracted from the implementation. Keep them consistent with executable examples as we edit.
- The chosen conversions matter: this is reversible correspondence, not a claim that every type is interchangeable with every other type or that all existing operations are preserved unchanged.
- `Nat` is an alias for `bigint`; nonnegativity is a domain convention, not enforced by the type. The primary UI bounds values to 0..1,000,000.
- Graph representations are edge sets; there is no separate collection of isolated vertices. The DAG encoding requires labels with `u < v`. Hyperedges are nonempty. Those restrictions matter if these examples enter the explanation.
- Recursive unfolding needs a termination argument for the particular base conversion; an arbitrary bijection alone is insufficient.
- The live checker tests bounded examples; it is not a universal proof. No checker or build was run during this orientation.
- Borrowing's direction in this implementation: for `i : Iso<A,B>`, `i.Borrow f` applies `i.From`, then an operation on A, then `i.To`, yielding an operation on B.

## Session state

The working tree was clean at the start. The initial orientation added only this note.

### First writing and implementation pass

Steve dictated his introduction: discovering Paul through Tomas Petricek's programming-systems course and Prolog implementations; exploring Prolog, miniKanren, and Joseph Goguen's work; discovering bijective Gödel numberings and Tarau's paper; asking what set union transported to numbers would do. The uncertain year (spoken as “I guess 2003”) remains omitted, not corrected by assumption.

Steve then requested page edits, supplied Paul's homepage and photograph, and asked to introduce `Iso` as a regular F# interface, with a Lean explanation of the formal guarantee.

- Added the story, dedication, photograph, and homepage link before the existing explorer in `web/src/App.fs`.
- Added “A way there and a way back”: the exact F# interface, the two inverse laws, and a short Lean `ISO` structure with proof fields.
- Clarified the intended term: a bijection/equivalence of values. “Congruent” is not the claim established by these fields. Preserving pre-existing operations requires additional laws.
- Linked Mathlib's `Equiv` documentation as a reference. The Lean guarantees apply to completed proofs for the Lean functions, not automatically to the F# implementation.
- Added article/portrait/aside styles and navigation anchors. Existing explorer remains below as material for subsequent writing.
- The photograph currently loads from the user-supplied `https://ptarau.github.io/image001.jpg`; direct shell download failed DNS resolution, but its browser rendering was verified.
- Validation: `npm run build` succeeded; the exact embedded Lean declaration plus an identity instance checked successfully with Lean 4.36.0; `git diff --check` passed; local browser inspection confirmed the portrait, F# code, and Lean aside render.

No commits, pushes, or deployment performed. Changes are available on the existing local dev server.

### Narrative order and specifications

Steve clarified that “I wanted to understand what that meant” should lead immediately into the explanation of `Iso`, before the borrowing/union hook. Moved the interface and Lean section there. Added a simple counterexample (two constant-false Boolean functions satisfy the interface but not the inverse laws) and explained how the laws establish uniqueness and coverage. Reframed the Lean passage around specifying operations together with equations, connecting this to Steve's stated fascination with Goguen's algebraic specification work. This is a personal conceptual connection, not a claim that Lean and Goguen's systems are identical. The Lean declaration itself is unchanged from the checked version.

### Markdown editing

Steve requested an editable Markdown source and emphasized that the site must still compile and publish. The article now lives in `web/content/article.md`, including its heading, linked photo, prose, F# code, and Lean aside. This supersedes the earlier instruction to edit the narrative inside `App.fs`.

`App.fs` imports that file with Vite's `?raw`, parses it with Marked, and renders the trusted repository-owned HTML above the existing explorer. Blockquotes are styled as asides; fenced code and Markdown images retain article styling. `web/content/README.md` explains editing and publishing. Interactive components and their labels still live in F#.

Marked 16.4.2 was installed from the existing local npm cache because shell networking was unavailable; package.json and the lockfile use the normal registry dependency for CI. `npm run build` passed with the Markdown bundled into the static output. Browser inspection confirmed article rendering; a temporary prose marker appeared automatically on save without restarting Fable, then was removed. The GitHub Pages workflow is unchanged; no publication was performed.
