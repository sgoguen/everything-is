# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

EverythingIsCS is a C# implementation of mathematical encodings and isomorphisms between natural numbers and various data structures (sets, lists, trees, graphs). The project is heavily inspired by functional programming concepts and implements bidirectional transformations (isomorphisms) between different representations.

## Build and Test Commands

```bash
# Build the project
dotnet build

# Run all tests
dotnet test

# Run tests with detailed output
dotnet test --verbosity normal

# Run a specific test class
dotnet test --filter "FullyQualifiedName~EncodingTests"

# Run a specific test method
dotnet test --filter "FullyQualifiedName~EncodingTests.TestNatIsomorphism"
```

## Core Architecture

### Isomorphism Framework

The foundation of this codebase is the `Iso<T, U>` class (in `Iso.cs`), which represents a bidirectional mapping between types T and U:
- `Forward(T t)`: converts T to U
- `Reverse(U u)`: converts U back to T
- `Compose<V>(Iso<U, V>)`: chains isomorphisms together
- `Borrow/Lend`: lifts functions across the isomorphism
- `Invert()`: swaps the direction

All encodings in this codebase are implemented as isomorphisms to ensure lossless round-trip conversions.

### Encoding Layers

The codebase implements multiple layers of encodings:

1. **Base Layer - Natural Numbers to Sets** (`Nat2Set.cs`)
   - `Nat2Set(BigInteger)`: converts a natural number to a set of bit positions
   - `Set2Nat(IReadOnlySet<BigInteger>)`: converts a set back to a natural number
   - Example: 42 (binary 101010) → {1, 3, 5}

2. **Pairing Functions** (`Pairing.cs`)
   - `BitPair/BitUnpair`: encodes pairs of natural numbers using bit-interleaving
   - Separates even/odd bit positions to encode two numbers in one

3. **Set-to-Function Encoding** (`FunIsomorphisms.cs`)
   - `Set2Fun/Fun2Set`: converts between sets and their characteristic functions
   - Uses difference encoding to represent sets as lists

4. **Hereditarily Finite Sets** (`HereditarilyFinite.cs`, `HF.cs`)
   - `HF` class: represents hereditarily finite trees/sets
   - `Unrank/Rank`: converts between HF trees and natural numbers using any encoder
   - `Hylo`: constructs HF↔BigInteger isomorphisms from BigInteger↔List isomorphisms
   - Two main encodings:
     - **HFS** (`Hfs.cs`): uses nat→set→fun composition
     - **HFF** (`Hff.cs`): uses different encoding strategy

5. **Data Structure Encodings**
   - **CList** (`CList.cs`, `CListConversions.cs`): cons-list structures (Atom or Cons pairs)
   - **Graphs** (`Graphs.cs`): directed graphs as lists of edge pairs
   - **DAGs** (`DAG.cs`): directed acyclic graphs with validation
   - **Hypergraphs** (`Hypergraphs.cs`): lists of edge sets

### Key Patterns

**Composition Pattern**: Encodings are built by composing simpler isomorphisms:
```csharp
// Example from Hfs.cs
var natEncoder = NatIsomorphisms.Nat().Compose(FunIsomorphisms.Set());
var hfsIso = HereditarilyFinite.Hylo(NatIsomorphisms.Nat()).Compose(natEncoder);
```

**Hylo Pattern**: The `Hylo` method (from Haskell's hylomorphism) builds HF↔BigInteger isomorphisms:
- Given: `Iso<BigInteger, List<BigInteger>>`
- Produces: `Iso<HF, BigInteger>`
- Works by ranking/unranking recursively through the tree structure

**Extension Methods**: Some modules provide extension methods for convenient conversions (see `FunIsomorphisms.cs`)

## Important Notes

- All tests are written using xUnit and follow the pattern: encode → decode → verify equality
- The codebase uses `BigInteger` throughout to handle arbitrarily large natural numbers
- Collections use `IReadOnlySet<BigInteger>` (typically `FrozenSet`) for immutable set representations
- The project targets .NET 10.0 with nullable reference types enabled
- `NatIsomorphisms.cs` is marked as obsolete; use `Nat2SetConversion` instead
- When adding new encodings, always implement as an `Iso<T, U>` and include round-trip tests

## Common Development Patterns

When implementing a new isomorphism:
1. Create the forward and reverse functions as static methods
2. Wrap them in an `Iso<T, U>` using `Iso.Create()` or the constructor
3. Add round-trip tests in a corresponding test class
4. Consider if composition with existing isomorphisms can simplify the implementation

When working with encodings:
- Use `Nat2SetConversion.Nat()` (not the obsolete `NatIsomorphisms.Nat()`)
- Pairing uses `Pairing.BitPair/BitUnpair` for consistent casing
- Always verify isomorphisms satisfy: `Reverse(Forward(x)) == x` and `Forward(Reverse(y)) == y`