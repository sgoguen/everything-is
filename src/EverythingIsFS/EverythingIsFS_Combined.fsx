

// ---- Printer.fs ----
namespace EverythingIsFS

module Printer =

    open System

    type Writer =
        inherit IDisposable

        abstract Write: string -> unit

    type Printer =
        abstract Line: int
        abstract Column: int
        abstract PushIndentation: unit -> unit
        abstract PopIndentation: unit -> unit
        abstract Print: string -> unit
        abstract PrintNewLine: unit -> unit

    type PrinterImpl(writer: Writer, ?indent: string) =
        let indentSpaces = defaultArg indent "    "
        let builder = Text.StringBuilder()
        let mutable indent = 0
        let mutable line = 1
        let mutable column = 0

        member _.Flush() =
            if builder.Length > 0 then
                writer.Write(builder.ToString())
                builder.Clear() |> ignore

        interface IDisposable with
            member _.Dispose() = writer.Dispose()

        interface Printer with
            member _.Line = line
            member _.Column = column

            member _.PrintNewLine() =
                builder.AppendLine() |> ignore
                line <- line + 1
                column <- 0

            member _.PushIndentation() = indent <- indent + 1

            member _.PopIndentation() =
                if indent > 0 then
                    indent <- indent - 1

            member _.Print(str: string) =
                if not (String.IsNullOrEmpty(str)) then

                    if column = 0 then
                        let indent = String.replicate indent indentSpaces
                        builder.Append(indent) |> ignore
                        column <- indent.Length

                    builder.Append(str) |> ignore
                    column <- column + str.Length



// ---- Pairing.fs ----
module EverythingIsFS.Pairing

open System.Numerics

/// Nat2Set conversion: converts a natural number to the set of exponents for its 1-bits.
/// For example, 42 (binary 101010) becomes {1, 3, 5}.
let nat2Set (n: BigInteger) : Set<BigInteger> =
    if n < BigInteger.Zero then
        invalidArg "n" "n must be nonnegative"

    let rec loop acc exponent num =
        if num = BigInteger.Zero then
            acc
        else
            let newAcc =
                if (num &&& BigInteger.One) = BigInteger.One then
                    Set.add exponent acc
                else
                    acc

            loop newAcc (exponent + BigInteger.One) (num >>> 1)

    loop Set.empty BigInteger.Zero n

/// Set2Nat conversion: converts a set of exponents back to a natural number.
/// For example, {1, 3, 5} becomes 2^1 + 2^3 + 2^5 = 42.
let set2Nat (s: Set<BigInteger>) : BigInteger =
    s
    |> Set.fold (fun acc exp -> acc + (BigInteger.One <<< int exp)) BigInteger.Zero

/// BitPair: encodes a pair (i, j) of natural numbers as a single natural number.
/// Uses bit-interleaving: evens(i) ++ odds(j)
/// where evens(i) = map (2*) (nat2set i) and odds(j) = map (2*x + 1) (nat2set j)
let bitPair (i: BigInteger, j: BigInteger) : BigInteger =
    let evens = nat2Set i |> Set.map (fun x -> 2I * x)
    let odds = nat2Set j |> Set.map (fun x -> 2I * x + 1I)
    let combined = Set.union evens odds
    set2Nat combined

/// BitUnpair: decodes a natural number back to a pair (i, j).
/// Partitions the set into even and odd parts, then maps them back.
let bitUnpair (n: BigInteger) : BigInteger * BigInteger =
    let xs = nat2Set n
    let xsEven = xs |> Set.filter (fun x -> x % 2I = 0I)
    let xsOdd = xs |> Set.filter (fun x -> x % 2I <> 0I)

    let decode s =
        s |> Set.map (fun x -> x / 2I) |> set2Nat

    (decode xsEven, decode xsOdd)



// ---- Functions.fs ----
module EverythingIsFS.Functions


/// <summary>
/// Builds a *memoized recursive function* from an open-recursive function body.
/// </summary>
/// 
/// <remarks>
/// <para>
/// This helper exists because memoizing a normal `let rec` function is awkward:
/// the recursive call is baked into the function definition, so you can't wrap
/// the function with a cache.  `memoizeRec` solves this by having you write your
/// function in *open recursion* style—i.e., your function takes its own
/// recursive reference as its first argument.
/// </para>
///
///     ('a -> 'b) -> 'a -> 'b
///
/// You write the function body assuming:  
///   - The first parameter is “myself”, a function you may call recursively.  
///   - The second parameter is your actual input.
///
/// `memoizeRec` then seals this open-recursive body into a closed, memoized
/// function.  The returned function behaves like any ordinary recursive
/// function, except repeated calls with the same input `'a` are returned
/// instantly from a cache.
///
/// <example>
/// <code>
///
///     let fib =
///         memoizeRec (fun self n ->
///             if n <= 1 then n
///             else self (n - 1) + self (n - 2))
///
///     fib 40   // runs instantly due to memoization
///
/// </code>
/// </example>
///
/// <para>
/// This pattern is especially useful for expensive recursive computations,
/// dynamic programming, interpreters, and any recursion with significant
/// overlapping subproblems.
/// </para>
/// </remarks>
let memoizeRec (f: ('a -> 'b) -> 'a -> 'b) : 'a -> 'b =
    // Cache for computed results.  Lazy ensures we don't evaluate
    // the recursive branch eagerly when inserting into the dictionary.
    let cache =
        System.Collections.Concurrent.ConcurrentDictionary<'a, Lazy<'b>>()

    // `recF` is the recursive function we ultimately return.
    // It calls the user-supplied body `f`, passing itself (`recF`)
    // as the recursive reference.
    let rec recF (x: 'a) : 'b =
        cache.GetOrAdd(x, lazy f recF x).Value

    recF


// ---- ComputationExpressions.fs ----
module EverythingIsFS.ComputationExpressions

(*
This module explores how we can construct a computation expression

Methods

Bind - M<'T> * ('T -> M<'U>) -> M<'U>
    * Called for let! and do! in computation expressions.

BindN - (M<'T1> * M<'T2> * ... * M<'TN> * ('T1 * 'T2 ... * 'TN -> M<'U>)) -> M<'U>
    * Called for efficient let! and and! in computation expressions without merging inputs.
    * for example, Bind3, Bind4.

Delay - (unit -> M<'T>) -> Delayed<'T>
    * Wraps a computation expression as a function. Delayed<'T> can be any type, commonly M<'T> or unit -> M<'T> are used. The default implementation returns a M<'T>.

Return - 'T -> M<'T>
    * Called for return in computation expressions.

ReturnFrom - 	M<'T> -> M<'T>
    * Called for return! in computation expressions.

ReturnFromFinal - M<'T> -> M<'T>
    * If present, called for return! and do! when in tail-call position.

BindReturn - (M<'T1> * ('T1 -> 'T2)) -> M<'T2>
    * Called for an efficient let! ... return in computation expressions.

BindNReturn - (M<'T1> * M<'T2> * ... * M<'TN> * ('T1 * 'T2 ... * 'TN -> M<'U>)) -> M<'U>
    * Called for efficient let! ... and! ... return in computation expressions without merging inputs.
    * for example, Bind3Return, Bind4Return.

MergeSources - (M<'T1> * M<'T2>) -> M<'T1 * 'T2>
    * Called for and! in computation expressions.

MergeSourcesN - (M<'T1> * M<'T2> * ... * M<'TN>) -> M<'T1 * 'T2 * ... * 'TN>
    * Called for and! in computation expressions, but improves efficiency by reducing the number of tupling nodes.
    * for example, MergeSources3, MergeSources4.

Run - Delayed<'T> -> M<'T> or M<'T> -> 'T
    * Executes a computation expression.

Combine - M<'T> * Delayed<'T> -> M<'T> or M<unit> * M<'T> -> M<'T>
    * Called for sequencing in computation expressions.

For - seq<'T> * ('T -> M<'U>) -> M<'U> or seq<'T> * ('T -> M<'U>) -> seq<M<'U>>
    * Called for for...do expressions in computation expressions.

TryFinally - Delayed<'T> * (unit -> unit) -> M<'T>
    * Called for try...finally expressions in computation expressions.

TryWith - Delayed<'T> * (exn -> M<'T>) -> M<'T>
    * Called for try...with expressions in computation expressions.

Using - 'T * ('T -> M<'U>) -> M<'U> when 'T :> IDisposable
    * Called for use bindings in computation expressions.

While - (unit -> bool) * Delayed<'T> -> M<'T> or (unit -> bool) * Delayed<unit> -> M<unit>
    * Called for while...do expressions in computation expressions.

Yield - 'T -> M<'T>
    * Called for yield in computation expressions.

YieldFrom - M<'T> -> M<'T>
    * Called for yield! in computation expressions.

YieldFromFinal - M<'T> -> M<'T>
    * If present, called for yield! when in tail-call position.

Zero - unit -> M<unit>
    * Called for empty else branches of if...then expressions in computation expressions.

Quote - Quotations.Expr<'T> -> Quotations.Expr<'T>
    * Indicates that the computation expression is passed to the Run member as a quotation. 
    * It translates all instances of a computation into a quotation.

*)



// ---- Nat.fs ----
module EverythingIsFS.Nat

type Nat = bigint

let sqrt (z: bigint) : bigint =
    if z < 0I then
        invalidArg "z" "Cannot compute the square root of a negative number"
    elif z = 0I then
        0I
    else
        let rec newtonRaphson (x: bigint) : bigint =
            let nextX = (x + z / x) / 2I
            if nextX >= x then x else newtonRaphson nextX

        newtonRaphson z

module MonoPairing =

    let pair (a: Nat) (b: Nat) =
        if a < b then b * b + a else a * a + a + b

    let unpair (n: Nat) =
        let s = sqrt n
        if n - s * s < s then (n - s * s, s) else (s, n - s * s - s)

module Mappings =

    let nat2pair (z: bigint) : bigint * bigint = MonoPairing.unpair z

    let nat2orderedpair (z: bigint) : bigint * bigint =
        let (a, b) = nat2pair z
        (a, a + b)

    let pair2ordered (a: bigint, b: bigint) = (a, a + b + 1I)

    let nat2pairWithId (skip: bigint) (z: bigint) : bigint * bigint =
        if z < skip then
            (z, z)
        else
            let (a, b) = nat2pair (z - skip)
            (a + skip, b + skip)

    let skip (i: bigint) (n: bigint) : bigint = n + i

    let nat2orderedPairWithId (z: bigint) : bigint * bigint =
        let (a, b) = nat2pair z |> pair2ordered
        (a + 1I, b + 1I)


    let nat2set (n: Nat) : Set<Nat> =
        let rec nat2exps n x =
            if n = 0I then
                []
            else
                let xs = nat2exps (n / 2I) (x + 1I)
                if n % 2I = 0I then xs else x :: xs

        (if n >= 0I then nat2exps n 0I else []) |> Set.ofList

    let set2nat (s: Set<Nat>) : Nat =
        s |> Set.fold (fun acc exp -> acc + (1I <<< int exp)) 0I

    let nat2orderedlist (n: Nat) =
        let s = nat2set n |> Set.toSeq
        [ for (i, a) in Seq.indexed s -> a - (bigint i) ]

    let rec nat2unorderedlist (n: Nat) =
        if n = 0I then
            []
        else
            let (b, a) = nat2pair n
            a :: nat2unorderedlist b

    let rec unorderedlist2nat (lst: Nat list) : Nat =
        match lst with
        | [] -> 0I
        | head :: rest ->
            let restEncoded = unorderedlist2nat rest
            MonoPairing.pair restEncoded head



// ---- GodelianToolkit.fs ----
namespace EverythingIsFS

module GodelianTooklit =

    open Nat

    // A constructor for an infinite domain
    type InfCtor<'T> = bigint -> 'T
    
    type Countable<'T> =
        abstract member Decode: bigint -> 'T
        // abstract member Encode: 'T -> bigint
        abstract member IsInfinite: bool
        abstract member DomainSize: bigint

    type FinCtor<'T> = FindCtor of size: bigint * ctor: (bigint -> 'T)

    let encodePair (z: bigint) : bigint * bigint = MonoPairing.unpair z

    let (|Pair|) = encodePair

    let decodePair (a: bigint, b: bigint) : bigint = MonoPairing.pair a b


    let combineChoices (functionList: (InfCtor<'a> -> InfCtor<'a>) list) (n: bigint) : 'a =
        let length = bigint (List.length functionList)

        let rec chooseFunction n =
            let d, r = bigint.DivRem(n, length)
            let f = functionList[int r]
            f chooseFunction d

        chooseFunction n


    let combineChoicesWithContext
        (getOptions: 'a -> (('a -> InfCtor<'b>) -> InfCtor<'b>) list)
        (initialContext: 'a)
        : InfCtor<'b> =

        //  We add a parameter that now includes context
        let rec chooseFunction context n =
            let functionList = getOptions context
            let length = bigint (List.length functionList)
            let d, r = bigint.DivRem(n, length)
            let f = functionList[int r]
            f chooseFunction d

        chooseFunction initialContext


    let tryFiniteFirst
        (numberOfFiniteOptions: int)
        (finiteConstuctor: int -> 'b)
        (infiniteConstructors: ('a -> InfCtor<'b>) list)
        =
        let numberOfFiniteOptions = numberOfFiniteOptions - 1
        let length = bigint (List.length infiniteConstructors)

        if numberOfFiniteOptions >= 0 then
            [ (fun enc n ->
                  if n <= (bigint numberOfFiniteOptions) then
                      finiteConstuctor (int n)
                  else
                      let n = n - (bigint (numberOfFiniteOptions + 1))
                      let d, r = bigint.DivRem(n, length)
                      let f = infiniteConstructors[int r]
                      f enc d) ]
        else
            infiniteConstructors



// ---- MetaFSharp.fs ----
namespace EverythingIsFS

open EverythingIsFS

module MetaFSharp =

    open FSharp.Reflection
    open GodelianTooklit
    open System
    open Functions
    open Nat.Mappings

    /// Given an integer and a count, decode the integer into a list of 'count' integers
    let rec decodeParts (n: bigint) (k: int) : bigint list =
        if k <= 0 then
            []
        elif k = 1 then
            [ n ]
        else
            let a, b = encodePair n
            a :: decodeParts b (k - 1)

    /// Encode a list of integers into a single integer (inverse of decodeParts)
    let rec encodeParts (parts: bigint list) : bigint =
        match parts with
        | [] -> 0I
        | [ n ] -> n
        | head :: rest -> decodePair (head, encodeParts rest)

    //  Convert a bigint to a variable name using letters
    //  a, b, ..., aa, ab, ..., ba, bb, ...
    let toVarName (n: bigint) : string =
        let rec toVarName' n acc =
            if n < 0I then
                acc
            else
                let charCode = int (n % 26I) + int 'a'
                let newChar = char charCode
                toVarName' (n / 26I - 1I) (string newChar + acc)

        toVarName' n ""

    // let (|Primitive|Set|List|Map|Union|Record|) (t:Type) =
    //     if t = typeof<string> then
    //         Primitive(t)
    //     elif t.IsGenericType && t.GetGenericTypeDefinition() = typedefof<Set<_>> then
    //         let elementType = t.GetGenericArguments()[0]
    //         let elementConstructor = lazy (recMake elementType)            
    //         Set(t)
    //     elif t.IsGenericType && t.GetGenericTypeDefinition() = typedefof<list<_>> then
    //         List(t)
    //     elif t.IsGenericType && t.GetGenericTypeDefinition() = typedefof<Map<_, _>> then
    //         Map(t)
    //     elif FSharpType.IsUnion(t) then
    //         Union(t)
    //     elif FSharpType.IsRecord(t) then
    //         Record(t)
    //     else
    //         failwithf $"Type %A{t} is not supported by the Godelian constructor"

    let infinite<'a> (f: bigint -> 'a) : Countable<'a> =
        { new Countable<'a> with
            member _.Decode n = f n
            // member _.Encode v = failwith "Not implemented"
            member _.IsInfinite = true
            member _.DomainSize = -1I }

    let finiteCountable<'a> (size: bigint) (f: bigint -> 'a) : Countable<'a> =
        { new Countable<'a> with
            member _.Decode n = f n
            // member _.Encode v = failwith "Not implemented"
            member _.IsInfinite = false
            member _.DomainSize = size }

    let createCountable (recMake: Type -> Countable<'obj>) (t: Type) : Countable<'obj> =
        if t = typeof<string> then
            infinite <| fun n -> box (toVarName (n))
        else if t = typeof<int> then
            finiteCountable (bigint (int System.Int32.MaxValue)) <| fun n -> box (int n)
        elif t = typeof<bool> then
            // For booleans, we might use even/odd as false/true.
             finiteCountable 2I <| fun n -> box ((n % 2I) = 0I)
        elif t = typeof<bigint> then
            infinite <| fun n -> box n
        elif t.IsGenericType && t.GetGenericTypeDefinition() = typedefof<Set<_>> then
            // For Set<T>, use nat2set to get Set<bigint>, then map each element through the constructor for T
            let elementType = t.GetGenericArguments()[0]
            let elementConstructor = lazy (recMake elementType)

            infinite <| fun (n: bigint) ->
                let indexSet = Pairing.nat2Set n
                // Create a typed array of elements
                let typedArray = System.Array.CreateInstance(elementType, indexSet.Count)

                indexSet
                |> Seq.iteri (fun i idx ->
                    let element = elementConstructor.Value.Decode idx
                    typedArray.SetValue(element, i))
                // Use reflection to call Set.ofArray
                let setType =
                    typedefof<Set<_>>.Assembly.GetType("Microsoft.FSharp.Collections.SetModule")

                let ofArrayMethod =
                    setType.GetMethod("OfArray").MakeGenericMethod([| elementType |])

                ofArrayMethod.Invoke(null, [| typedArray |])
        elif t.IsGenericType && t.GetGenericTypeDefinition() = typedefof<list<_>> then
            // For list<T>, use nat2unorderedlist to get list<bigint>, then map each element through the constructor for T
            let elementType = t.GetGenericArguments()[0]
            let elementConstructor = lazy (recMake elementType)

            infinite <| fun (n: bigint) ->
                let indexList = nat2unorderedlist n
                // Create a typed array of elements
                let typedArray = System.Array.CreateInstance(elementType, indexList.Length)

                indexList
                |> List.iteri (fun i idx ->
                    let element = elementConstructor.Value.Decode idx
                    typedArray.SetValue(element, i))
                // Use reflection to call List.ofArray
                let listModule =
                    typedefof<list<_>>.Assembly.GetType("Microsoft.FSharp.Collections.ListModule")

                let ofArrayMethod =
                    listModule.GetMethod("OfArray").MakeGenericMethod([| elementType |])

                ofArrayMethod.Invoke(null, [| typedArray |])
        elif t.IsGenericType && t.GetGenericTypeDefinition() = typedefof<Map<_, _>> then
            // For Map<K,V>:
            // 1. Split n into (domainNat, valuesNat) via pairing
            // 2. Decode domain as Set<bigint> (key indices)
            // 3. Decode values as List<bigint> using decodeParts
            // 4. Zip keys and values together into Map
            let typeArgs = t.GetGenericArguments()
            let keyType = typeArgs[0]
            let valueType = typeArgs[1]
            let keyConstructor = lazy (recMake keyType)
            let valueConstructor = lazy (recMake valueType)

            infinite <| fun (n: bigint) ->
                // Special case: n=0 maps to empty map
                if n = 0I then
                    let mapModule =
                        typedefof<Map<_, _>>.Assembly.GetType("Microsoft.FSharp.Collections.MapModule")

                    let ofListMethod =
                        mapModule.GetMethod("OfList").MakeGenericMethod([| keyType; valueType |])

                    let emptyList =
                        let tupleType = typedefof<_ * _>.MakeGenericType([| keyType; valueType |])
                        let listType = typedefof<list<_>>.MakeGenericType([| tupleType |])
                        FSharpValue.MakeUnion(FSharpType.GetUnionCases(listType)[0], [||]) // Empty list

                    ofListMethod.Invoke(null, [| emptyList |])
                else
                    // For n > 0: decode (n-1) to ensure domainNat > 0 for non-empty maps
                    let domainNat, valuesNat = encodePair (n - 1I)
                    let domainSet = Pairing.nat2Set (domainNat + 1I) // Ensure at least one key
                    let sortedDomainList = domainSet |> Set.toList |> List.sort
                    let size = List.length sortedDomainList
                    let valueIndices = decodeParts valuesNat size

                    // Create arrays for keys and values
                    let keysArray = System.Array.CreateInstance(keyType, size)
                    let valuesArray = System.Array.CreateInstance(valueType, size)

                    sortedDomainList
                    |> List.iteri (fun i keyIdx ->
                        let key = keyConstructor.Value.Decode keyIdx
                        keysArray.SetValue(key, i))

                    valueIndices
                    |> List.iteri (fun i valueIdx ->
                        let value = valueConstructor.Value.Decode valueIdx
                        valuesArray.SetValue(value, i))

                    // Create typed array of tuples
                    let tupleType = typedefof<_ * _>.MakeGenericType([| keyType; valueType |])
                    let tuplesArray = System.Array.CreateInstance(tupleType, size)

                    for i in 0 .. size - 1 do
                        let key = keysArray.GetValue(i)
                        let value = valuesArray.GetValue(i)
                        let tuple = FSharpValue.MakeTuple([| key; value |], tupleType)
                        tuplesArray.SetValue(tuple, i)

                    // Convert array to list, then to Map
                    let listModule =
                        typedefof<list<_>>.Assembly.GetType("Microsoft.FSharp.Collections.ListModule")

                    let ofArrayMethod =
                        listModule.GetMethod("OfArray").MakeGenericMethod([| tupleType |])

                    let pairsList = ofArrayMethod.Invoke(null, [| tuplesArray |])

                    let mapModule =
                        typedefof<Map<_, _>>.Assembly.GetType("Microsoft.FSharp.Collections.MapModule")

                    let ofListMethod =
                        mapModule.GetMethod("OfList").MakeGenericMethod([| keyType; valueType |])

                    ofListMethod.Invoke(null, [| pairsList |])
        elif FSharpType.IsUnion(t) then
            // For union types, we need to handle nullary cases (0 fields) specially
            // to avoid duplicates. We reserve the first K natural numbers for K nullary cases,
            // then use the pairing function for non-nullary cases.
            let cases = FSharpType.GetUnionCases(t)

            // Identify nullary and non-nullary cases
            let nullaryIndices =
                cases
                |> Array.mapi (fun i c -> (i, c.GetFields().Length = 0))
                |> Array.filter snd
                |> Array.map fst

            let nonNullaryIndices =
                cases
                |> Array.mapi (fun i c -> (i, c.GetFields().Length > 0))
                |> Array.filter snd
                |> Array.map fst

            let caseConstructors =
                lazy
                    cases
                    |> Array.map (fun unionCase ->
                        let fields = unionCase.GetFields()
                        let fieldConstructors = fields |> Array.map (fun f -> recMake f.PropertyType)

                        fun (n: bigint) ->
                            if fieldConstructors.Length = 0 then
                                // Nullary case: no fields.
                                FSharpValue.MakeUnion(unionCase, [||])
                            elif fieldConstructors.Length = 1 then
                                // Single field: pass the entire number.
                                let fieldVal = fieldConstructors[0].Decode n
                                FSharpValue.MakeUnion(unionCase, [| fieldVal |])
                            else
                                // Multiple fields: split n into as many parts as needed.
                                let parts = decodeParts n fieldConstructors.Length
                                let fieldVals = fieldConstructors |> Array.mapi (fun i cons -> cons.Decode parts[i])
                                FSharpValue.MakeUnion(unionCase, fieldVals))

            infinite <| fun (n: bigint) ->
                let caseConstructors = caseConstructors.Value
                let len = Array.length caseConstructors

                if len = 1 then
                    // Only one case, pass entire number to it
                    caseConstructors[0]n
                elif nullaryIndices.Length = 0 then
                    // No nullary cases, use DivRem (correct enumeration)
                    let d, r = bigint.DivRem(n, bigint len)
                    caseConstructors[int r]d
                elif nonNullaryIndices.Length = 0 then
                    // All cases are nullary - this is a FINITE type with exactly len distinct values
                    // Only map 0..len-1 to the cases, anything beyond is invalid
                    let caseIndex = int n

                    if caseIndex < len then
                        caseConstructors[caseIndex]0I
                    else
                        // This is beyond the finite range - treat as out of bounds
                        // Return the last case to maintain totality, but this indicates
                        // the parent encoding should account for finite field types
                        caseConstructors[len - 1]0I
                else
                    // Mixed nullary and non-nullary cases
                    // Reserve first K numbers for K nullary cases
                    let nullaryCount = bigint nullaryIndices.Length

                    if n < nullaryCount then
                        // Use one of the nullary cases
                        caseConstructors[nullaryIndices[int n]]0I
                    else
                        // Use DivRem for non-nullary cases
                        let n' = n - nullaryCount
                        let nonNullaryCount = bigint nonNullaryIndices.Length
                        let d, r = bigint.DivRem(n', nonNullaryCount)
                        caseConstructors[nonNullaryIndices[int r]]d
        elif FSharpType.IsRecord(t) then
            // For records, build a constructor that decodes each field.

            let fieldConstructors =
                lazy
                    let fields = FSharpType.GetRecordFields(t)
                    fields |> Array.map (fun f -> recMake f.PropertyType)

            infinite <| fun (n: bigint) ->
                let fieldConstructors = fieldConstructors.Value

                if fieldConstructors.Length = 0 then
                    FSharpValue.MakeRecord(t, [||])
                elif fieldConstructors.Length = 1 then
                    let fieldVal = fieldConstructors[0].Decode n
                    FSharpValue.MakeRecord(t, [| fieldVal |])
                else
                    let parts = decodeParts n fieldConstructors.Length
                    let fieldVals = fieldConstructors |> Array.mapi (fun i cons -> cons.Decode parts[i])
                    FSharpValue.MakeRecord(t, fieldVals)
        else
            failwithf $"Type %A{t} is not supported by the Godelian constructor"        
    
    // /// Recursively build a Gödelian constructor for any supported type.
    // /// The returned function takes a bigint and produces an instance boxed as obj.
    // let createGodelianConstructorForType (recMake: Type -> InfCtor<'obj>) (t: Type) : InfCtor<'obj> =
    //     if t = typeof<string> then
    //         fun n -> box (toVarName (n))
    //     else if t = typeof<int> then
    //         fun n -> box (int n)
    //     elif t = typeof<bool> then
    //         // For booleans, we might use even/odd as false/true.
    //         fun n -> box ((n % 2I) = 0I)
    //     elif t = typeof<bigint> then
    //         fun n -> box n
    //     elif t.IsGenericType && t.GetGenericTypeDefinition() = typedefof<Set<_>> then
    //         // For Set<T>, use nat2set to get Set<bigint>, then map each element through the constructor for T
    //         let elementType = t.GetGenericArguments()[0]
    //         let elementConstructor = lazy (recMake elementType)

    //         fun (n: bigint) ->
    //             let indexSet = Pairing.nat2Set n
    //             // Create a typed array of elements
    //             let typedArray = System.Array.CreateInstance(elementType, indexSet.Count)

    //             indexSet
    //             |> Seq.iteri (fun i idx ->
    //                 let element = elementConstructor.Value idx
    //                 typedArray.SetValue(element, i))
    //             // Use reflection to call Set.ofArray
    //             let setType =
    //                 typedefof<Set<_>>.Assembly.GetType("Microsoft.FSharp.Collections.SetModule")

    //             let ofArrayMethod =
    //                 setType.GetMethod("OfArray").MakeGenericMethod([| elementType |])

    //             ofArrayMethod.Invoke(null, [| typedArray |])
    //     elif t.IsGenericType && t.GetGenericTypeDefinition() = typedefof<list<_>> then
    //         // For list<T>, use nat2unorderedlist to get list<bigint>, then map each element through the constructor for T
    //         let elementType = t.GetGenericArguments()[0]
    //         let elementConstructor = lazy (recMake elementType)

    //         fun (n: bigint) ->
    //             let indexList = nat2unorderedlist n
    //             // Create a typed array of elements
    //             let typedArray = System.Array.CreateInstance(elementType, indexList.Length)

    //             indexList
    //             |> List.iteri (fun i idx ->
    //                 let element = elementConstructor.Value idx
    //                 typedArray.SetValue(element, i))
    //             // Use reflection to call List.ofArray
    //             let listModule =
    //                 typedefof<list<_>>.Assembly.GetType("Microsoft.FSharp.Collections.ListModule")

    //             let ofArrayMethod =
    //                 listModule.GetMethod("OfArray").MakeGenericMethod([| elementType |])

    //             ofArrayMethod.Invoke(null, [| typedArray |])
    //     elif t.IsGenericType && t.GetGenericTypeDefinition() = typedefof<Map<_, _>> then
    //         // For Map<K,V>:
    //         // 1. Split n into (domainNat, valuesNat) via pairing
    //         // 2. Decode domain as Set<bigint> (key indices)
    //         // 3. Decode values as List<bigint> using decodeParts
    //         // 4. Zip keys and values together into Map
    //         let typeArgs = t.GetGenericArguments()
    //         let keyType = typeArgs[0]
    //         let valueType = typeArgs[1]
    //         let keyConstructor = lazy (recMake keyType)
    //         let valueConstructor = lazy (recMake valueType)

    //         fun (n: bigint) ->
    //             // Special case: n=0 maps to empty map
    //             if n = 0I then
    //                 let mapModule =
    //                     typedefof<Map<_, _>>.Assembly.GetType("Microsoft.FSharp.Collections.MapModule")

    //                 let ofListMethod =
    //                     mapModule.GetMethod("OfList").MakeGenericMethod([| keyType; valueType |])

    //                 let emptyList =
    //                     let tupleType = typedefof<_ * _>.MakeGenericType([| keyType; valueType |])
    //                     let listType = typedefof<list<_>>.MakeGenericType([| tupleType |])
    //                     FSharpValue.MakeUnion(FSharpType.GetUnionCases(listType)[0], [||]) // Empty list

    //                 ofListMethod.Invoke(null, [| emptyList |])
    //             else
    //                 // For n > 0: decode (n-1) to ensure domainNat > 0 for non-empty maps
    //                 let domainNat, valuesNat = encodePair (n - 1I)
    //                 let domainSet = Pairing.nat2Set (domainNat + 1I) // Ensure at least one key
    //                 let sortedDomainList = domainSet |> Set.toList |> List.sort
    //                 let size = List.length sortedDomainList
    //                 let valueIndices = decodeParts valuesNat size

    //                 // Create arrays for keys and values
    //                 let keysArray = System.Array.CreateInstance(keyType, size)
    //                 let valuesArray = System.Array.CreateInstance(valueType, size)

    //                 sortedDomainList
    //                 |> List.iteri (fun i keyIdx ->
    //                     let key = keyConstructor.Value keyIdx
    //                     keysArray.SetValue(key, i))

    //                 valueIndices
    //                 |> List.iteri (fun i valueIdx ->
    //                     let value = valueConstructor.Value valueIdx
    //                     valuesArray.SetValue(value, i))

    //                 // Create typed array of tuples
    //                 let tupleType = typedefof<_ * _>.MakeGenericType([| keyType; valueType |])
    //                 let tuplesArray = System.Array.CreateInstance(tupleType, size)

    //                 for i in 0 .. size - 1 do
    //                     let key = keysArray.GetValue(i)
    //                     let value = valuesArray.GetValue(i)
    //                     let tuple = FSharpValue.MakeTuple([| key; value |], tupleType)
    //                     tuplesArray.SetValue(tuple, i)

    //                 // Convert array to list, then to Map
    //                 let listModule =
    //                     typedefof<list<_>>.Assembly.GetType("Microsoft.FSharp.Collections.ListModule")

    //                 let ofArrayMethod =
    //                     listModule.GetMethod("OfArray").MakeGenericMethod([| tupleType |])

    //                 let pairsList = ofArrayMethod.Invoke(null, [| tuplesArray |])

    //                 let mapModule =
    //                     typedefof<Map<_, _>>.Assembly.GetType("Microsoft.FSharp.Collections.MapModule")

    //                 let ofListMethod =
    //                     mapModule.GetMethod("OfList").MakeGenericMethod([| keyType; valueType |])

    //                 ofListMethod.Invoke(null, [| pairsList |])
    //     elif FSharpType.IsUnion(t) then
    //         // For union types, we need to handle nullary cases (0 fields) specially
    //         // to avoid duplicates. We reserve the first K natural numbers for K nullary cases,
    //         // then use the pairing function for non-nullary cases.
    //         let cases = FSharpType.GetUnionCases(t)

    //         // Identify nullary and non-nullary cases
    //         let nullaryIndices =
    //             cases
    //             |> Array.mapi (fun i c -> (i, c.GetFields().Length = 0))
    //             |> Array.filter snd
    //             |> Array.map fst

    //         let nonNullaryIndices =
    //             cases
    //             |> Array.mapi (fun i c -> (i, c.GetFields().Length > 0))
    //             |> Array.filter snd
    //             |> Array.map fst

    //         let caseConstructors =
    //             lazy
    //                 cases
    //                 |> Array.map (fun unionCase ->
    //                     let fields = unionCase.GetFields()
    //                     let fieldConstructors = fields |> Array.map (fun f -> recMake f.PropertyType)

    //                     fun (n: bigint) ->
    //                         if fieldConstructors.Length = 0 then
    //                             // Nullary case: no fields.
    //                             FSharpValue.MakeUnion(unionCase, [||])
    //                         elif fieldConstructors.Length = 1 then
    //                             // Single field: pass the entire number.
    //                             let fieldVal = fieldConstructors[0]n
    //                             FSharpValue.MakeUnion(unionCase, [| fieldVal |])
    //                         else
    //                             // Multiple fields: split n into as many parts as needed.
    //                             let parts = decodeParts n fieldConstructors.Length
    //                             let fieldVals = fieldConstructors |> Array.mapi (fun i cons -> cons parts[i])
    //                             FSharpValue.MakeUnion(unionCase, fieldVals))

    //         fun (n: bigint) ->
    //             let caseConstructors = caseConstructors.Value
    //             let len = Array.length caseConstructors

    //             if len = 1 then
    //                 // Only one case, pass entire number to it
    //                 caseConstructors[0]n
    //             elif nullaryIndices.Length = 0 then
    //                 // No nullary cases, use DivRem (correct enumeration)
    //                 let d, r = bigint.DivRem(n, bigint len)
    //                 caseConstructors[int r]d
    //             elif nonNullaryIndices.Length = 0 then
    //                 // All cases are nullary - this is a FINITE type with exactly len distinct values
    //                 // Only map 0..len-1 to the cases, anything beyond is invalid
    //                 let caseIndex = int n

    //                 if caseIndex < len then
    //                     caseConstructors[caseIndex]0I
    //                 else
    //                     // This is beyond the finite range - treat as out of bounds
    //                     // Return the last case to maintain totality, but this indicates
    //                     // the parent encoding should account for finite field types
    //                     caseConstructors[len - 1]0I
    //             else
    //                 // Mixed nullary and non-nullary cases
    //                 // Reserve first K numbers for K nullary cases
    //                 let nullaryCount = bigint nullaryIndices.Length

    //                 if n < nullaryCount then
    //                     // Use one of the nullary cases
    //                     caseConstructors[nullaryIndices[int n]]0I
    //                 else
    //                     // Use DivRem for non-nullary cases
    //                     let n' = n - nullaryCount
    //                     let nonNullaryCount = bigint nonNullaryIndices.Length
    //                     let d, r = bigint.DivRem(n', nonNullaryCount)
    //                     caseConstructors[nonNullaryIndices[int r]]d
    //     elif FSharpType.IsRecord(t) then
    //         // For records, build a constructor that decodes each field.

    //         let fieldConstructors =
    //             lazy
    //                 let fields = FSharpType.GetRecordFields(t)
    //                 fields |> Array.map (fun f -> recMake f.PropertyType)

    //         fun (n: bigint) ->
    //             let fieldConstructors = fieldConstructors.Value

    //             if fieldConstructors.Length = 0 then
    //                 FSharpValue.MakeRecord(t, [||])
    //             elif fieldConstructors.Length = 1 then
    //                 let fieldVal = fieldConstructors[0]n
    //                 FSharpValue.MakeRecord(t, [| fieldVal |])
    //             else
    //                 let parts = decodeParts n fieldConstructors.Length
    //                 let fieldVals = fieldConstructors |> Array.mapi (fun i cons -> cons parts[i])
    //                 FSharpValue.MakeRecord(t, fieldVals)
    //     else
    //         failwithf $"Type %A{t} is not supported by the Godelian constructor"


    let makeConstructor = memoizeRec createCountable

    /// The public API: automatically create a Gödelian constructor for type 'T.
    let createGodelianConstructorFor<'T> () : bigint -> 'T =
        let cons = makeConstructor (typeof<'T>)
        fun n -> cons.Decode n |> unbox<'T>



// ---- AutoConstructor.fs ----
module EverythingIsFS.AutoConstructor

open GodelianTooklit

    
open MetaFSharp
        
    //  What we want to do is create an algebraic specification for this language that tightens the
    //  space so we're not creating these duplicate and redundant terms in the first place using 
    //  algebraic rules like so:
    
    //  0 + a = a                  //  0 is the identity
    //  a + b = b + a              //  Addition is commutative
    //  (a + b) + c = a + (b + c)  //  Addition is associative
    //  
    //  0 * a = 0                  //  0 is ????  for multiplication
    //  1 * a = a                  //  1 is the identity for multiplication
    //  a * b = b + a              //  Multiplication is commutative
    //  (a * b) * c = a * (b * c)  //  Multiplication is associative
    //  
    //  The OBJ and Maude programming languages have built in features that can easily apply these
    //  rules to constructors.  When terms are constructed, they are automatically reduced to their 
    //  normal form.
    //
    //  For example, commutivity implies the thing reduce to a form where the left component is always
    //  less than the right component.
    //
    //  A non-associative, non-commutative binary operation can be used to construct a binary tree 
    //  whereas an associative, non-commutative binary operation can be used to construct a list.
    //  Adding commutivity to the list turns the list into an ordered list, resembling a multiset.
    //  If one defines idempotence as (a * a = a), that multiset turns into an ordered list with 
    //  distinct elements which reflects a set.
    //
    //  I want you to consider how the above functions in the Mappings module, like nat2set and pair2ordered,
    //  play a role in creating a tighter bijection.  
    //
    //  Let's consider a number of different ways to approach this:
    //
    //  1. We could annotate types with attributes.
    //  2. Rather than createGodelianConstructorFor returning a (bigint -> 'T) function, we could
    //     return an object that would allow us to further refine construction:
    //
    //     For example:
    //
    //     let ctor = createGodelianConstructorFor<Term>()
    //                  .MarkCommutative(Add)
    //                  .HasIdentity(Add, 0)
    //  3. Ideally, it would be cool to leverage expressions to define these rules, for example:
    //
    //     let ctor = createGodelianConstructorFor<Term>()
    //                  .Refine(fun (a) -> Add(a, a) = a)
    //                  .Refine(fun (a, b) -> Add(a, b) = Add(b, a))
    //
    //     But I don't know how to go about beginning to implement that.  I feel like need to deeply understand
    //     OBJ / Maude and Instutions to begin to approach it.
    //  
    //  I'm not thrilled about the above suggestions and I'm open to other ideas, but I'd like to explore
    //  how to approach this problem.
    
    
    



// module Example3 = 
//     open System
//
//     type expression =
//       | Variable of int (* a variable *)
//       | Numeral of int (* integer constant *)
//       | Plus of expression * expression  (* addition [e1 + e2] *)
//       //| Minus of expression * expression (* difference [e1 - e2] *)
//       //| Times of expression * expression (* product [e1 * e2] *)
//       //| Divide of expression * expression (* quotient [e1 / e2] *)
//       //| Remainder of expression * expression (* remainder [e1 % e2] *)
//
//     type boolean =
//       | True (* constant [true] *)
//       | False (* constant [false] *)
//       | Equal of expression * expression (* equal [e1 = e2] *)
//       | Less of expression * expression (* less than [e1 < e2] *)
//       | And of boolean * boolean (* conjunction [b1 and b2] *)
//       | Or of boolean * boolean (* disjunction [b1 or b2] *)
//       | Not of boolean (* negation [not b] *)
//
//     type command =
//       //| Skip (* no operation [skip] *)
//       //| New of string * expression * command (* variable declaration [new x := e in c] *)
//       //| Print of expression (* print expression [print e] *)
//       | Assign of string * expression (* assign a variable [x := e] *)
//       | Sequence of command * command (* sequence commands [c1 ; c2] *)
//       | While of boolean * command (* loop [while b do c done] *)
//       | Conditional of boolean * command * command (* conditional [if b then c1 else c2 end] *)
//
//
//     let rec printCommand (p: Printer.Printer) (c:command) : unit = 
//         //  Let's print the above commands to resemble that of a language that
//         //  resembles JavaScript where we don't have to declare variables before we use them
//                 match c with
//                 | Assign(var, expr) ->
//                     p.Print(var)
//                     p.Print(" = ")
//                     printExpression expr p
//                     p.Print(";")
//                 | Sequence(c1, c2) ->
//                     printCommand p c1
//                     p.PrintNewLine()
//                     printCommand p c2
//                 | While(cond, body) ->
//                     p.Print("while (")
//                     printBoolean cond p
//                     p.Print(") {")
//                     p.PushIndentation()
//                     p.PrintNewLine()
//                     printCommand p body
//                     p.PopIndentation()
//                     p.PrintNewLine()
//                     p.Print("}")
//                 | Conditional(cond, thenCmd, elseCmd) ->
//                     p.Print("if (")
//                     printBoolean cond p
//                     p.Print(") {")
//                     p.PushIndentation()
//                     p.PrintNewLine()
//                     printCommand p thenCmd
//                     p.PopIndentation()
//                     p.PrintNewLine()
//                     p.Print("} else {")
//                     p.PushIndentation()
//                     p.PrintNewLine()
//                     printCommand p elseCmd
//                     p.PopIndentation()
//                     p.PrintNewLine()
//                     p.Print("}")
//         
//     and printExpression (e: expression) (p: Printer.Printer): unit =
//         match e with
//         | Variable v -> p.Print(sprintf "x%d" v)
//         | Numeral n -> p.Print(sprintf "%d" n)
//         | Plus(e1, e2) ->
//             printExpression e1 p
//             p.Print(" + ")
//             printExpression e2 p
//
//     and printBoolean (b: boolean) (p: Printer.Printer): unit =
//         match b with
//         | True -> p.Print("true")
//         | False -> p.Print("false")
//         | Equal(e1, e2) ->
//             printExpression e1 p
//             p.Print(" == ")
//             printExpression e2 p
//         | Less(e1, e2) ->
//             printExpression e1 p
//             p.Print(" < ")
//             printExpression e2 p
//         | And(b1, b2) ->
//             printBoolean b1 p
//             p.Print(" && ")
//             printBoolean b2 p
//         | Or(b1, b2) ->
//             printBoolean b1 p
//             p.Print(" || ")
//             printBoolean b2 p
//         | Not(b) ->
//             p.Print("!")
//             printBoolean b p
//         
//         
//     
//
//     //  Now, let's see what we can do to implement it for this...
//     let pick = createGodelianConstructorFor<command>()
//
//     type ConsoleWriter() = 
//         interface Printer.Writer with
//             member _.Write(s: string) = Console.Write(s)
//         interface IDisposable with
//             member _.Dispose() = ()
//     
//     let testFSharp(n: bigint) = 
//         use writer = new ConsoleWriter()
//         use printer = new Printer.PrinterImpl(writer)  // :> Printer.Printer
//
//         pick n |> printCommand printer
//         
//         printer.Flush()

//  Prints the following
//
//  while (x10 == x0 + x0 + x0 + x0 || false || true && false || true && !false) {
//    if (478 == 18 + x0) {
//        if (true) {
//            a = x0;
//        } else {
//            a = x0;
//        }
//        a = x0;
//        a = x0;
//        if (false) {
//            a = x0;
//            a = x0;
//        } else {
//            a = x0;
//        }
//    } else {
//        if (true) {
//            a = x0;
//            a = x0;
//        } else {
//            a = x0;
//        }
//        e = 1;
//    }
//  }


//  


// ---- Example1.fs ----
module EverythingIsFS.Example1

open EverythingIsFS.GodelianTooklit

type Term =
    | Var of int
    | Lambda of Term
    | App of Term * Term


let naiveConstructor: bigint -> Term =
    combineChoices
        [ fun _ n -> Var(int (n))
          fun enc (Pair(_, body)) -> Lambda(enc body)
          fun enc (Pair(l, r)) -> App(enc l, enc r) ]



// ---- Example2.fs ----
module EverythingIsFS.Example2

open EverythingIsFS.MetaFSharp

//  Consider this language
type Term =
    | Value of bigint
    | Add of Term * Term
    | Mul of Term * Term

    override this.ToString() =
        match this with
        | Value b -> $"%A{b}"
        | Add(t1, t2) -> $"({t1} + {t2})"
        | Mul(t1, t2) -> $"({t1} * {t2})"


//  Now, let's see what we can do to implement it for this...
let pick = createGodelianConstructorFor<Term> ()

let testIt () =
    for i in 0I .. 100I do
        printfn $"//  %A{i} - %s{(pick i).ToString()}"

//  0 - 0
//  1 - (0 + 0)
//  2 - (0 * 0)
//  3 - 1
//  4 - (0 + (0 + 0))
//  5 - (0 * (0 + 0))
//  6 - 2
//  7 - ((0 + 0) + 0)
//  8 - ((0 + 0) * 0)
//  9 - 3
//  10 - ((0 + 0) + (0 + 0))
//  11 - ((0 + 0) * (0 + 0))
//  12 - 4
//  13 - (0 + (0 * 0))
//  14 - (0 * (0 * 0))
//  15 - 5
//  16 - ((0 + 0) + (0 * 0))
//  17 - ((0 + 0) * (0 * 0))
//  18 - 6
//  19 - ((0 * 0) + 0)
//  20 - ((0 * 0) * 0)
//  21 - 7
//  22 - ((0 * 0) + (0 + 0))
//  23 - ((0 * 0) * (0 + 0))
//  24 - 8
//  25 - ((0 * 0) + (0 * 0))
//  26 - ((0 * 0) * (0 * 0))
//  27 - 9
//  28 - (0 + 1)



// ---- Example3.fs ----
namespace EverythingIsFS

open System.Collections.Generic
open System.Text
open EverythingIsFS.MetaFSharp
open Xunit

module Example3 =
    open System

    type expression =
        | Variable of int (* a variable *)
        | Numeral of int (* integer constant *)
        | Plus of expression * expression (* addition [e1 + e2] *)
    //| Minus of expression * expression (* difference [e1 - e2] *)
    //| Times of expression * expression (* product [e1 * e2] *)
    //| Divide of expression * expression (* quotient [e1 / e2] *)
    //| Remainder of expression * expression (* remainder [e1 % e2] *)

    type boolean =
        | True (* constant [true] *)
        | False (* constant [false] *)
        | Equal of expression * expression (* equal [e1 = e2] *)
        | Less of expression * expression (* less than [e1 < e2] *)
        | And of boolean * boolean (* conjunction [b1 and b2] *)
        | Or of boolean * boolean (* disjunction [b1 or b2] *)
        | Not of boolean (* negation [not b] *)

    type command =
        //| Skip (* no operation [skip] *)
        //| New of string * expression * command (* variable declaration [new x := e in c] *)
        //| Print of expression (* print expression [print e] *)
        | Assign of string * expression (* assign a variable [x := e] *)
        | Sequence of command * command (* sequence commands [c1 ; c2] *)
        | While of boolean * command (* loop [while b do c done] *)
        | Conditional of boolean * command * command (* conditional [if b then c1 else c2 end] *)


    let rec printCommand (p: Printer.Printer) (c: command) : unit =
        //  Let's print the above commands to resemble that of a language that
        //  resembles JavaScript where we don't have to declare variables before we use them
        match c with
        | Assign(var, expr) ->
            p.Print(var)
            p.Print(" = ")
            printExpression expr p
            p.Print(";")
        | Sequence(c1, c2) ->
            printCommand p c1
            p.PrintNewLine()
            printCommand p c2
        | While(cond, body) ->
            p.Print("while (")
            printBoolean cond p
            p.Print(") {")
            p.PushIndentation()
            p.PrintNewLine()
            printCommand p body
            p.PopIndentation()
            p.PrintNewLine()
            p.Print("}")
        | Conditional(cond, thenCmd, elseCmd) ->
            p.Print("if (")
            printBoolean cond p
            p.Print(") {")
            p.PushIndentation()
            p.PrintNewLine()
            printCommand p thenCmd
            p.PopIndentation()
            p.PrintNewLine()
            p.Print("} else {")
            p.PushIndentation()
            p.PrintNewLine()
            printCommand p elseCmd
            p.PopIndentation()
            p.PrintNewLine()
            p.Print("}")

    and printExpression (e: expression) (p: Printer.Printer) : unit =
        match e with
        | Variable v -> p.Print(sprintf "x%d" v)
        | Numeral n -> p.Print(sprintf "%d" n)
        | Plus(e1, e2) ->
            printExpression e1 p
            p.Print(" + ")
            printExpression e2 p

    and printBoolean (b: boolean) (p: Printer.Printer) : unit =
        match b with
        | True -> p.Print("true")
        | False -> p.Print("false")
        | Equal(e1, e2) ->
            printExpression e1 p
            p.Print(" == ")
            printExpression e2 p
        | Less(e1, e2) ->
            printExpression e1 p
            p.Print(" < ")
            printExpression e2 p
        | And(b1, b2) ->
            printBoolean b1 p
            p.Print(" && ")
            printBoolean b2 p
        | Or(b1, b2) ->
            printBoolean b1 p
            p.Print(" || ")
            printBoolean b2 p
        | Not(b) ->
            p.Print("!")
            printBoolean b p




    //  Now, let's see what we can do to implement it for this...
    let pick = createGodelianConstructorFor<command> ()

    type StringWriter() =
        let sb = new StringBuilder()
        member this.GetCode() = sb.ToString()
        interface Printer.Writer with
            member _.Write(s: string) = sb.Append(s) |> ignore
        interface IDisposable with
            member _.Dispose() = ()
            
    let toCode (c: command) =
        use writer = new StringWriter()
        use printer = new Printer.PrinterImpl(writer)
        
        c |> printCommand printer
        printer.Flush()
        writer.GetCode()
        
    
    type ConsoleWriter() =
        interface Printer.Writer with
            member _.Write(s: string) = Console.Write(s)

        interface IDisposable with
            member _.Dispose() = ()

    let testFSharp (n: bigint) =
        use writer = new ConsoleWriter()
        use printer = new Printer.PrinterImpl(writer) // :> Printer.Printer

        pick n |> printCommand printer

        printer.Flush()


    [<Fact>]
    let ``First 1000 should be distinct`` () =
        let alreadyCreated = new Dictionary<command, bigint>()
        for i in 0I..1000I do
            let created = pick i
            let added = alreadyCreated.TryAdd(created, i)
            if added = false then
                let foundAt = alreadyCreated[created]
                Assert.Fail($"Duplicate {i} found at {foundAt} for object {created}")


// ---- Example4.fs ----
namespace EverythingIsFS

open System.Collections.Generic
open System.Text
open EverythingIsFS.MetaFSharp
open Xunit

module Example4 =

    type boolean =
            | False
            | True
            | Not of boolean 
            | And of boolean Set  //  This is not supported
            | Or of boolean list 

    let pick = createGodelianConstructorFor<boolean> ()

    [<Fact>]
    let ``First 1000 should be distinct`` () =
        let alreadyCreated = new Dictionary<boolean, bigint>()
        for i in 0I..1000I do
            let created = pick i
            let added = alreadyCreated.TryAdd(created, i)
            if added = false then
                let foundAt = alreadyCreated[created]
                Assert.Fail($"Duplicate {i} found at {foundAt} for object {created}")

    // Example with Map
    type expr =
        | Var of string
        | Num of int
        | Lookup of Map<string, expr>  // Map support!
        | Add of expr * expr

    let pickExpr = createGodelianConstructorFor<expr> ()

    [<Fact>]
    let ``First 1000 expressions should be distinct`` () =
        let alreadyCreated = new Dictionary<expr, bigint>()
        for i in 0I..1000I do
            let created = pickExpr i
            let added = alreadyCreated.TryAdd(created, i)
            if added = false then
                let foundAt = alreadyCreated[created]
                Assert.Fail($"Duplicate {i} found at {foundAt} for object {created}")
                
    type FsPrimitive = 
        | Int
        | Bool
        | Char
        | String
        | Unit
        | Float
        | BigInt

    type FsType =
            | Primitive of FsPrimitive
            | Tuple of FsType list
            | Record of Map<string, FsType>
            
    let pickType = createGodelianConstructorFor<FsType> ()
    
    [<Fact(Skip = "Taking too long")>]
    let ``First 1000 types should be distinct`` () =
        let alreadyCreated = new Dictionary<FsType, bigint>()
        for i in 0I..1000I do
            let created = pickType i
            let added = alreadyCreated.TryAdd(created, i)
            if added = false then
                let foundAt = alreadyCreated[created]
                Assert.Fail($"Duplicate {i} found at {foundAt} for object {created}")    


// ---- Tests.fs ----
module Tests

open System
open System.Numerics
open Xunit
open EverythingIsFS.Pairing
open EverythingIsFS.Nat.Mappings
open EverythingIsFS.MetaFSharp

[<Fact>]
let ``nat2Set and set2Nat are inverses for small numbers`` () =
    for i in 0..99 do
        let n = BigInteger(i)
        let result = n |> nat2Set |> set2Nat
        Assert.Equal(n, result)

[<Fact>]
let ``nat2Set converts 42 to {1, 3, 5}`` () =
    let result = nat2Set 42I
    let expected = Set.ofList [ 1I; 3I; 5I ]
    Assert.Equal<Set<BigInteger>>(expected, result)

[<Fact>]
let ``nat2Set converts 0 to empty set`` () =
    let result = nat2Set 0I
    Assert.Equal<Set<BigInteger>>(Set.empty, result)

[<Fact>]
let ``set2Nat converts {1, 3, 5} to 42`` () =
    let input = Set.ofList [ 1I; 3I; 5I ]
    let result = set2Nat input
    Assert.Equal(42I, result)

[<Fact>]
let ``set2Nat converts empty set to 0`` () =
    let result = set2Nat Set.empty
    Assert.Equal(0I, result)

[<Fact>]
let ``bitPair and bitUnpair are inverses for small numbers`` () =
    for i in 0..99 do
        let n = BigInteger(i)
        let (i', j') = bitUnpair n
        let result = bitPair (i', j')
        Assert.Equal(n, result)

[<Fact>]
let ``bitPair (0, 0) equals 0`` () =
    let result = bitPair (0I, 0I)
    Assert.Equal(0I, result)

[<Fact>]
let ``bitPair encodes and decodes pairs correctly`` () =
    let testCases =
        [ (0I, 0I); (1I, 0I); (0I, 1I); (1I, 1I); (5I, 7I); (42I, 17I); (100I, 200I) ]

    for (i, j) in testCases do
        let encoded = bitPair (i, j)
        let (i', j') = bitUnpair encoded
        Assert.Equal(i, i')
        Assert.Equal(j, j')

[<Fact>]
let ``bitPair is injective - different pairs produce different results`` () =
    let pairs = [ (0I, 1I); (1I, 0I); (1I, 1I); (2I, 3I) ]

    let encoded = pairs |> List.map bitPair
    let uniqueEncoded = encoded |> Set.ofList

    Assert.Equal(List.length pairs, Set.count uniqueEncoded)

[<Fact>]
let ``bitUnpair round-trip for large numbers`` () =
    let large = BigInteger.Parse("123456789012345678901234567890")
    let (i, j) = bitUnpair large
    let result = bitPair (i, j)
    Assert.Equal(large, result)

[<Fact>]
let ``nat2Set rejects negative numbers`` () =
    Assert.Throws<ArgumentException>(fun () -> nat2Set -1I |> ignore)

[<Fact>]
let ``encodeParts and decodeParts are inverses`` () =
    
    let testLists = [
        []
        [1I]
        [1I; 2I]
        [5I; 3I; 7I]
        [0I; 0I; 0I]
        [42I; 17I; 99I; 1I]
    ]
    for lst in testLists do
        let encoded = encodeParts lst
        let decoded = decodeParts encoded (List.length lst)
        Assert.Equal<BigInteger list>(lst, decoded)

[<Fact>]
let ``decodeParts and encodeParts round trip for various counts`` () =
    for i in 0..20 do
        let n = BigInteger(i)
        for count in 1..5 do
            let parts = decodeParts n count
            let encoded = encodeParts parts
            Assert.Equal(n, encoded)

// [<Fact>]
// let ``nat2unorderedlist and unorderedlist2nat are inverses`` () =
//     for i in 0..99 do
//         let n = BigInteger(i)
//         let result = n |> nat2unorderedlist |> unorderedlist2nat
//         Assert.Equal(n, result)

// [<Fact>]
// let ``unorderedlist2nat converts empty list to 0`` () =
//     let result = unorderedlist2nat []
//     Assert.Equal(0I, result)

// [<Fact>]
// let ``nat2unorderedlist converts 0 to empty list`` () =
//     let result = nat2unorderedlist 0I
//     Assert.Equal<BigInteger list>([], result)

// [<Fact>]
// let ``unorderedlist2nat and nat2unorderedlist round trip for various lists`` () =
//     let testLists = [
//         []
//         [1I]
//         [1I; 2I]
//         [5I; 3I; 7I]
//         [0I; 0I; 0I]
//     ]
//     for lst in testLists do
//         let encoded = unorderedlist2nat lst
//         let decoded = nat2unorderedlist encoded
//         Assert.Equal<BigInteger list>(lst, decoded)

