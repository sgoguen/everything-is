# Everything Is — project handoff

Prepared December 1, 2026, for Steve Goguen.

## Purpose

Preserve enough context to resume the `everything-is` project without repeating the exploratory conversations. Intended repository: `/Users/sgoguen/projects/github.com/sgoguen/everything-is`.

**The repository was not accessible during preparation. These notes describe conversations and proposed designs, not a code audit. Existing source files, compiler results, and actual theorem statements take precedence.**

## Read in this order

1. [Project context](01-project-context.md): goals, motivations, constraints, and scope.
2. [Isomorphisms and borrowing](02-isomorphisms-and-borrowing.md): shared mathematical foundation and Tarau-inspired work.
3. [Encoding games and Lean](03-encoding-games-and-lean.md): known fragments, reported proof progress, and recursion questions.
4. [F# DSL design](04-fsharp-dsl-design.md): functions, operators, active patterns, and computation expressions.
5. [Article and next steps](05-article-and-next-steps.md): proposed narrative, decisions to make, and repository reconciliation.
6. [Provenance and resume prompt](06-provenance-and-resume-prompt.md): source limitations, conversation trail, and a ready-to-paste prompt.

## Status vocabulary

- **User direction:** something Steve explicitly wanted or emphasized.
- **Reported progress:** earlier conversation says it was implemented or proved; not checked against this repository.
- **Prior proposal:** an earlier assistant suggestion, not necessarily accepted or implemented.
- **Reconstruction:** explanatory material assembled for this handoff; not recovered source code.
- **Open:** a choice or technical question that remains unresolved.

## Import

Copy this directory into a location such as `docs/context/everything-is-handoff/`, or attach the Markdown files to the new project. They are ordinary documentation, not an `AGENTS.md` replacement. No source code, project configuration, or agent instructions have been overwritten.

Start the next session with the prompt in `06-provenance-and-resume-prompt.md`. The first useful action is to reconcile these notes with the real repository, then choose one small executable example.
