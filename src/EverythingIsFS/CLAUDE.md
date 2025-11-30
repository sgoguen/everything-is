# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

EverythingIsFS is an F# implementation of Gödelian encodings that map natural numbers to arbitrary F# data structures. The core idea is that every computable type can be enumerated by the natural numbers, providing a bijection between ℕ and any F# type (unions, records, primitives, sets, lists, etc.).

This enables:
- Automatic generation of all possible values of a type
- Property-based testing without explicit generators
- Enumeration of programs in domain-specific languages
- Mathematical exploration of type spaces

## Build and Test Commands

```bash
# Build the project
dotnet build src/EverythingIsFS

# Run all tests
dotnet test src/EverythingIsFS

# Run tests with detailed output
dotnet test src/EverythingIsFS --verbosity normal

# Run a specific test
dotnet test --filter "FullyQualifiedName~Example3" src/EverythingIsFS
```

## Core Architecture

### Gödelian Constructor System

The heart of this codebase is the **MetaFSharp** module, which provides `createGodelianConstructorFor<'T>()`. This function automatically builds a constructor `bigint -> 'T` for any supported F# type using reflection and recursive descent.

**Example Usage:**
```fsharp
type Expr =
    | Var of string
    | Num of int
    | Plus of Expr * Expr

let pick = createGodelianConstructorFor<Expr>()

// Generate the 42nd expression
let expr42 = pick 42I

// Enumerate all expressions
for i in 0I..1000I do
    printfn "%A" (pick i)
```

### Encoding Layers

The system is built on several layers of encodings:

#### 1. **Base Encodings** (Nat.fs)

**Pairing Functions:**
- `MonoPairing.pair(a, b)` - Encodes two natural numbers as one
- `MonoPairing.unpair(n)` - Decodes a number back to a pair
- Uses the Cantor pairing function variant

**Set Encoding:**
- `nat2set(n)` - Converts a natural number to a set of bit positions
- `set2nat(s)` - Converts a set back to a natural number
- Example: `42` (binary `101010`) ↔ `{1, 3, 5}`

**List Encoding:**
- `nat2unorderedlist(n)` - Converts a natural number to a list
- `unorderedlist2nat(lst)` - Converts a list back to a natural number
- Uses recursive pairing: `[head; ...rest]` → `pair(encode(rest), head)`

#### 2. **Type-Level Encodings** (MetaFSharp.fs)

The `createGodelianConstructorForType` function handles:

**Primitive Types:**
- `string` → Uses variable names (a, b, ..., aa, ab, ...)
- `int` → Direct conversion from bigint
- `bool` → Even/odd encoding (even = false, odd = true)
- `bigint` → Identity function

**Generic Collections:**
- `Set<'T>` → Maps `nat2set` indices through element constructor
- `list<'T>` → Maps `nat2unorderedlist` indices through element constructor

**Discriminated Unions:**
- Uses `DivRem` to select union case and field values
- **Special handling for nullary cases** to avoid duplicates
- Reserves first K natural numbers for K nullary cases
- Non-nullary cases use standard DivRem encoding

**Records:**
- Decodes fields using `decodeParts` (recursive pairing)
- Supports records with any number of fields

**Tuples:**
- Handled via union/record machinery in F# reflection

### Critical Design Decision: Nullary Cases

Union types with nullary cases (like `True` and `False`) require special handling:

**Problem:** Nullary constructors ignore their input parameter, causing duplicates.
- Without special handling: `True` appears at positions 0, 5, 10, 15, ... (for a 5-case union)

**Solution:** Reserve specific natural numbers for nullary cases
- First K numbers (0, 1, ..., K-1) map to K nullary cases
- Remaining numbers use DivRem on non-nullary cases only
- See MetaFSharp.fs:76-144 for implementation

### Key Patterns

**Memoization:**
- `makeConstructor` uses `memoizeRec` to cache type constructors
- Prevents redundant reflection operations
- Enables lazy evaluation of recursive types

**Reflection-based Generic Construction:**
- For `Set<'T>` and `list<'T>`, we:
  1. Get the element type via reflection
  2. Recursively create element constructor
  3. Build typed arrays using `System.Array.CreateInstance`
  4. Use reflection to call `Set.ofArray` or `List.ofArray`

**Type Safety via Unboxing:**
- All internal constructors work with `obj`
- Public API uses `unbox<'T>` for type-safe results

## Examples

### Example3: Command Language
Demonstrates encoding of a simple imperative language with:
- Variables, numerals, arithmetic expressions
- Boolean conditions
- Commands (assignment, sequence, while, conditional)

The test verifies that the first 1000 programs are all distinct.

### Example4: Boolean Expressions
Showcases both `Set<'T>` and `list<'T>` support:
```fsharp
type boolean =
    | False
    | True
    | Not of boolean
    | And of boolean Set    // Set operations
    | Or of boolean list    // List operations
```

The test verifies that the first 1000 boolean formulas are all distinct.

## Important Implementation Notes

### Reflection Gotchas

1. **Generic Type Detection:**
   ```fsharp
   t.IsGenericType && t.GetGenericTypeDefinition() = typedefof<Set<_>>
   ```

2. **Creating Typed Arrays:**
   ```fsharp
   let typedArray = System.Array.CreateInstance(elementType, count)
   ```
   Must use typed arrays, not `obj[]`, when calling F# module functions via reflection.

3. **FSharp.Core Module Access:**
   ```fsharp
   typedefof<Set<_>>.Assembly.GetType("Microsoft.FSharp.Collections.SetModule")
   ```

### Testing Strategy

All isomorphisms must satisfy round-trip properties:
- `decode(encode(x)) = x`
- `encode(decode(y)) = y`

Tests verify:
1. Round-trip correctness for small values (0-99)
2. Specific examples (e.g., 42 ↔ {1,3,5})
3. Edge cases (empty set/list, 0, large numbers)
4. **Distinctness** - most important for Gödelian constructors

### Performance Considerations

- First call to `createGodelianConstructorFor<'T>()` uses reflection (slow)
- Subsequent calls are memoized (fast)
- Constructors themselves are pure functions (no side effects)
- Large natural numbers create deeply nested structures

## Common Development Patterns

### Adding Support for New Types

To support a new generic type `Foo<'T>`:

1. Add detection in `createGodelianConstructorForType`:
   ```fsharp
   elif t.IsGenericType && t.GetGenericTypeDefinition() = typedefof<Foo<_>> then
   ```

2. Choose an encoding (nat → some structure of nats)

3. Recursively construct elements:
   ```fsharp
   let elementConstructor = lazy (recMake elementType)
   ```

4. Build result using reflection or direct construction

5. Add round-trip tests

### Debugging Gödelian Constructors

When tests show duplicates at positions `i` and `j`:

1. Generate both values: `pick i` and `pick j`
2. Check if they're truly equal (structural equality)
3. Look at the encoding path - which union case or field?
4. Verify the math: are `i` and `j` hitting the same case with same field data?
5. Often indicates nullary case issues or incorrect DivRem

## Module Organization

- **Nat.fs** - Core natural number operations, pairing, set/list encoding
- **Pairing.fs** - Bit-level pairing functions using interleaving
- **GodelianToolkit.fs** - Helper types and combinators
- **MetaFSharp.fs** - Main Gödelian constructor system
- **Functions.fs** - Memoization and utility functions
- **Printer.fs** - Pretty-printing infrastructure
- **Example3.fs** - Command language example
- **Example4.fs** - Boolean expression example with sets/lists
- **Tests.fs** - Unit tests for encodings

## Future Directions

Potential extensions:
- Support for F# arrays (`'T[]`)
- Support for F# options (`Option<'T>`)
- Support for arbitrary-arity tuples
- Performance optimizations for large natural numbers
- Inverse direction: `'T -> bigint` encoders
- Integration with property-based testing frameworks

## Related Work

This project is inspired by:
- Gödel numbering and arithmetization
- Lawvere's fixed-point theorem
- Hereditarily finite sets
- The Ackermann encoding
- Pairing functions (Cantor, Szudzik)