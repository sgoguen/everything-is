# Enumerating All F# Values: A Gödelian Approach to Property Testing

*Or: How I Learned to Stop Worrying and Love Bijections*

## Introduction

If you've done property-based testing with QuickCheck or FsCheck, you're familiar with the dance: generate random values, run tests, hope you find the bugs. But what if I told you there's another way? What if, instead of randomly sampling from the space of all possible values, we could **enumerate them systematically**?

In this article, I'll show you a surprisingly elegant technique that assigns every possible F# value a unique natural number—and vice versa. This creates a bijection (a one-to-one mapping) between `bigint` and any F# type you can throw at it: discriminated unions, records, lists, sets, even maps!

The implications are fascinating:
- **Deterministic testing**: Test case 1000 is always the same value
- **Exhaustive testing**: Know exactly which values you've tested
- **Debuggability**: Found a bug? The number tells you exactly which case failed
- **Serialization**: Any F# value becomes a single number

## The Core Idea: Pairing Functions

The foundation of this approach is the **pairing function**—a bijection between `bigint × bigint` and `bigint`. Think of it as a way to encode two natural numbers into one, reversibly.

```fsharp
// Cantor's pairing function
let pair (a: bigint) (b: bigint) : bigint =
    ((a + b) * (a + b + 1I)) / 2I + b

let unpair (z: bigint) : bigint * bigint =
    let w = bigint (floor (sqrt (float (8I * z + 1I)) - 1.0) / 2.0)
    let t = (w * w + w) / 2I
    let b = z - t
    let a = w - b
    (a, b)
```

This gives us the building blocks to encode tuples, and from tuples we can build... well, everything!

## From Numbers to Collections

### Lists

For lists, we need a bijection between `bigint` and `list<bigint>`. One elegant approach treats the binary representation of a number as a set of positions:

```fsharp
// Convert a number to a set of indices where bits are 1
let nat2Set (n: bigint) : Set<bigint> =
    if n = 0I then Set.empty
    else
        let rec loop acc bit pos =
            if bit > n then acc
            else
                let newAcc = if n &&& bit <> 0I then Set.add pos acc else acc
                loop newAcc (bit <<< 1) (pos + 1I)
        loop Set.empty 1I 0I

// For unordered lists, treat the number as a multiset
let nat2unorderedlist (n: bigint) : list<bigint> =
    if n = 0I then []
    else
        let rec extractElements current acc =
            if current = 0I then acc
            else
                let (elem, rest) = unpair (current - 1I)
                extractElements rest (elem :: acc)
        extractElements n []
```

### Maps

Maps are trickier but follow a beautiful pattern:
1. Split the input number into two parts: domain and values
2. Decode the domain as a set (the keys)
3. Decode the values as a list
4. Zip them together!

```fsharp
let constructMap (n: bigint) =
    if n = 0I then Map.empty
    else
        let domainNat, valuesNat = unpair (n - 1I)
        let keys = nat2Set (domainNat + 1I) |> Set.toList |> List.sort
        let values = decodeParts valuesNat (List.length keys)
        List.zip keys values |> Map.ofList
```

## Automatic Construction via Reflection

Here's where it gets really fun. Using F# reflection, we can automatically build these constructors for **any** F# type:

```fsharp
let rec createGodelianConstructorForType (recMake: Type -> InfCtor<obj>) (t: Type) =
    if t = typeof<string> then
        fun n -> box(toVarName(n))  // a, b, c, ..., aa, ab, ...
    elif t = typeof<int> then
        fun n -> box (int n)
    elif FSharpType.IsUnion(t) then
        let cases = FSharpType.GetUnionCases(t)
        // Handle nullary cases specially to avoid duplicates
        fun (n: bigint) ->
            let caseIndex, fieldData = /* split n appropriately */
            let fieldConstructors = /* recursively build field constructors */
            FSharpValue.MakeUnion(cases[caseIndex], fieldData)
    elif FSharpType.IsRecord(t) then
        // Decode fields and construct record
        fun (n: bigint) -> (* build record from parts *)
    // ... handle lists, sets, maps, etc.
```

The key insight: **composition all the way down**. Records and unions decompose into their fields, which decompose into their components, until we hit primitive types.

## Seeing It In Action

Let's define a simple expression language:

```fsharp
type expr =
    | Var of string
    | Num of int
    | Add of expr * expr
    | Lookup of Map<string, expr>

let pickExpr = createGodelianConstructorFor<expr>()
```

Now we can enumerate all possible expressions:

```fsharp
pickExpr 0I  // Var "a"
pickExpr 1I  // Num 0
pickExpr 2I  // Var "b"
pickExpr 3I  // Add (Var "a", Var "a")
// ... and so on, forever
```

Each number gives us a unique expression, and each expression has a unique number. Magic!

## Property Testing: Beyond Random

Traditional property-based testing with FsCheck might look like:

```fsharp
[<Property>]
let ``addition is commutative`` (x: int) (y: int) =
    x + y = y + x
```

With our approach, you can:

```fsharp
[<Fact>]
let ``first 10000 values are distinct`` () =
    let seen = Dictionary<command, bigint>()
    for i in 0I..10000I do
        let cmd = pick i
        if seen.ContainsKey(cmd) then
            Assert.Fail($"Duplicate at {i}, first seen at {seen[cmd]}")
        seen.Add(cmd, i)
```

Or systematically test properties:

```fsharp
[<Fact>]
let ``all commands in range serialize correctly`` () =
    for i in 0I..1000I do
        let cmd = pick i
        let serialized = toCode cmd
        let parsed = parseCode serialized
        Assert.Equal(cmd, parsed)  // If parse fails, you know exactly which case
```

## A Complete Example: Mini Language

Here's a working example that generates a JavaScript-like language:

```fsharp
type boolean =
    | True
    | False
    | Equal of expression * expression
    | Less of expression * expression
    | And of boolean * boolean
    | Not of boolean

type command =
    | Assign of string * expression
    | Sequence of command * command
    | While of boolean * command
    | Conditional of boolean * command * command

let pick = createGodelianConstructorFor<command>()
```

Now `pick 42I` might give us:

```javascript
while (x0 < 0) {
  if (true) {
    x1 = x0 + 1;
  } else {
    x2 = 2;
  }
}
```

Each number is a valid program!

## When to Use This vs FsCheck

**Use Gödelian enumeration when:**
- You need deterministic, reproducible tests
- You want to test small values exhaustively (e.g., first 10,000)
- Debugging is important (knowing the exact index helps)
- You need to serialize complex structures compactly

**Use FsCheck when:**
- You need truly random distribution across large spaces
- You want shrinking (finding minimal counterexamples)
- You're testing with very large or infinite ranges
- You need custom generators with specific distributions

## The Math Behind It

For the mathematically inclined, what we've built is a **computable bijection** between ℕ (natural numbers) and the initial algebra of any polynomial functor. The pairing function gives us products, and careful enumeration of union cases gives us coproducts. The reflection-based approach is essentially applying these combinators recursively.

This connects to **Gödel numbering**, which Gödel used to encode logical formulas as numbers in his incompleteness theorems. We're doing the same thing, but for F# types!

## Conclusion

By establishing bijections between natural numbers and F# types, we've created a powerful tool that complements traditional property-based testing. It's deterministic, exhaustive, and surprisingly practical.

The full implementation handles:
- Primitive types (int, string, bool, bigint)
- Collections (list, Set, Map)
- Discriminated unions (with proper handling of nullary cases)
- Records
- Nested combinations of all the above

Whether you use this for testing, serialization, or just as a mind-bending exploration of how we can encode all possible F# values, I hope you've enjoyed this journey into the world of bijections!

## Try It Yourself

The complete source code is available on GitHub: [everything-is](https://github.com/sgoguen/everything-is)

Clone it, run the tests, and see what happens when you enumerate your own types. Who knows what you might discover lurking at index 12,345,678?

Happy F# Advent! 🎄

---

*Special thanks to the F# community and the pioneers of property-based testing. This work stands on the shoulders of giants—we're just counting them systematically!*
