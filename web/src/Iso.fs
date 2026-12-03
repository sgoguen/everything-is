module EverythingIs.Iso

#nowarn "3535"

// =============================================================================
// Core Isomorphism Groupoid (adapted from docs/Iso.fsx & Paul Tarau 2010)
// =============================================================================

[<Interface>]
type Iso<'A, 'B> =
    abstract To: ('A -> 'B)
    abstract From: ('B -> 'A)

let (|As|) (iso: Iso<'A, 'B>) (value: 'A) = iso.To value

let makeIso (convertTo: 'A -> 'B) (convertFrom: 'B -> 'A) =
    { new Iso<'A, 'B> with
        member _.To = convertTo
        member _.From = convertFrom }

let identity<'A> () : Iso<'A, 'A> = makeIso id id

let invert (iso: Iso<'A, 'B>) : Iso<'B, 'A> = makeIso iso.From iso.To

let compose (f: Iso<'A, 'B>) (g: Iso<'B, 'C>) : Iso<'A, 'C> =
    makeIso (f.To >> g.To) (g.From >> f.From)

let functionIso (input: Iso<'A, 'B>) (output: Iso<'C, 'D>) : Iso<('A -> 'C), ('B -> 'D)> =
    let convertTo f = input.From >> f >> output.To
    let convertFrom g = input.To >> g >> output.From
    makeIso convertTo convertFrom

let pairIso (left: Iso<'A, 'B>) (right: Iso<'C, 'D>) : Iso<'A * 'C, 'B * 'D> =
    makeIso
        (fun (a, c) -> left.To a, right.To c)
        (fun (b, d) -> left.From b, right.From d)

let listIso (iso: Iso<'A, 'B>) : Iso<'A list, 'B list> =
    makeIso (List.map iso.To) (List.map iso.From)

let borrow (iso: Iso<'A, 'B>) (f: 'A -> 'A) : 'B -> 'B =
    iso.From >> f >> iso.To

let borrow2 (iso: Iso<'A, 'B>) (f: 'A -> 'A -> 'A) : 'B -> 'B -> 'B =
    fun x y -> f (iso.From x) (iso.From y) |> iso.To

let lend (iso: Iso<'A, 'B>) (f: 'B -> 'B) : 'A -> 'A =
    borrow (invert iso) f

let lend2 (iso: Iso<'A, 'B>) (f: 'B -> 'B -> 'B) : 'A -> 'A -> 'A =
    borrow2 (invert iso) f

type Iso<'A, 'B> with
    member this.Compose<'C>(other: Iso<'B, 'C>) : Iso<'A, 'C> =
        makeIso (fun a -> other.To(this.To a)) (fun c -> this.From(other.From c))

    member this.Function<'C, 'D>(other: Iso<'C, 'D>) = functionIso this other
    member this.Pair<'C, 'D>(other: Iso<'C, 'D>) = pairIso this other
    member this.List() = listIso this
    member this.Invert() = makeIso this.From this.To

    member this.Borrow(f: 'A -> 'A) : 'B -> 'B =
        fun b -> this.From b |> f |> this.To

    member this.Borrow2(f: 'A -> 'A -> 'A) : 'B -> 'B -> 'B =
        fun b1 b2 -> f (this.From b1) (this.From b2) |> this.To

    member this.BorrowN(f: 'A list -> 'A) : 'B list -> 'B =
        fun bs -> bs |> List.map this.From |> f |> this.To

    member this.Lend(f: 'B -> 'B) : 'A -> 'A =
        fun a -> this.To a |> f |> this.From

    member this.Lend2(f: 'B -> 'B -> 'B) : 'A -> 'A -> 'A =
        fun a1 a2 -> f (this.To a1) (this.To a2) |> this.From

    member this.LendN(f: 'B list -> 'B) : 'A list -> 'A =
        fun xs -> xs |> List.map this.To |> f |> this.From

    member this.Fit(f: 'B -> 'C) : 'A -> 'C = this.To >> f
    member this.Retrofit(f: 'A -> 'C) : 'B -> 'C = this.From >> f

type IsoBuilder() =
    member _.YieldFrom(iso: Iso<'A, 'B>) = iso
    member _.Combine(first: Iso<'A, 'B>, rest: unit -> Iso<'B, 'C>) = first.Compose(rest ())
    member _.Delay(f) = f
    member _.Run(f) = f ()

let iso = IsoBuilder()

// =============================================================================
// Natural Numbers & Safe Arithmetic Helpers
// =============================================================================

type Nat = bigint

let pow2 (n: Nat) : Nat =
    let rec loop acc baseVal exp =
        if exp <= 0I then acc
        elif exp % 2I = 1I then loop (acc * baseVal) (baseVal * baseVal) (exp / 2I)
        else loop acc (baseVal * baseVal) (exp / 2I)
    if n < 0I then 0I else loop 1I 2I n

let clampNat (n: Nat) : Nat = if n < 0I then 0I else n

// =============================================================================
// Base Bijections: Nat <-> Set<Nat> <-> Nat list (Root)
// =============================================================================

module SetToListModule =
    let setToList (is: Set<Nat>) : Nat list =
        let ns = is |> Set.toList
        let l = List.length ns
        let next n = if n >= 0I then n + 1I else n
        let xs = List.map next ns
        let ys =
            List.zip (List.append xs [ 0I ]) (0I :: xs)
            |> List.map (fun (x, y) -> x - y)
        List.map (fun x -> x - 1I) (List.take l ys)

    let listToSet (ns: Nat list) : Set<Nat> =
        let next n = if n >= 0I then n + 1I else n
        let xs = List.map next ns
        List.map (fun x -> x - 1I) (List.tail (List.scan (+) 0I xs))
        |> Set.ofList

    let set_list: Iso<Set<Nat>, Nat list> = makeIso setToList listToSet

module NatToSet =
    let natToSet (n: Nat) : Set<Nat> =
        let rec nat2exps curr bitPos acc =
            if curr <= 0I then
                acc
            else
                let nextAcc = if curr % 2I = 1I then Set.add bitPos acc else acc
                nat2exps (curr / 2I) (bitPos + 1I) nextAcc
        if n <= 0I then Set.empty else nat2exps n 0I Set.empty

    let setToNat (ns: Set<Nat>) : Nat =
        ns |> Seq.sumBy pow2

    let nat_set: Iso<Nat, Set<Nat>> = makeIso natToSet setToNat

// =============================================================================
// Hub-and-Spoke Encoders (The Isomorphism Groupoid through Root)
// =============================================================================

module Encoders =
    type Root = Nat list
    type Encoder<'a> = Iso<'a, Root>

    let withE (this: Encoder<'a>) (that: Encoder<'b>) : Iso<'a, 'b> =
        this.Compose(that.Invert())

    let asE (this: Encoder<'a>) (that: Encoder<'b>) : 'b -> 'a =
        (withE this that).From

    let funE: Encoder<Root> = makeIso id id
    let setE: Encoder<Set<Nat>> = SetToListModule.set_list
    let nat: Encoder<Nat> = NatToSet.nat_set.Compose SetToListModule.set_list

// =============================================================================
// Bit-Interleaving Pairing (Nat <-> Nat * Nat)
// =============================================================================

module Pairing =
    open Encoders

    let bitPair ((i, j): Nat * Nat) : Nat =
        let evens = NatToSet.natToSet i |> Set.map (fun x -> 2I * x)
        let odds = NatToSet.natToSet j |> Set.map (fun x -> 2I * x + 1I)
        NatToSet.setToNat (Set.union evens odds)

    let bitUnpair (n: Nat) : Nat * Nat =
        let xs = NatToSet.natToSet n
        let evens = xs |> Set.filter (fun x -> x % 2I = 0I) |> Set.map (fun x -> x / 2I)
        let odds = xs |> Set.filter (fun x -> x % 2I = 1I) |> Set.map (fun x -> (x - 1I) / 2I)
        (NatToSet.setToNat evens, NatToSet.setToNat odds)

    let nat_pair: Iso<Nat, Nat * Nat> = makeIso bitUnpair bitPair
    let pairE: Encoder<Nat * Nat> = (invert nat_pair).Compose nat

// =============================================================================
// Hereditarily Finite Sets (HFSet) via Ackermann Hylomorphism
// =============================================================================

module HFSet =
    open Encoders

    type T = H of Set<T>

    let rec unrank (f: Nat -> Set<Nat>) (n: Nat) : T =
        H(f n |> Set.map (unrank f))

    let rec rank (g: Set<Nat> -> Nat) (H ts) : Nat =
        ts |> Set.map (rank g) |> g

    let tsize (t: T) : int =
        let rec loop (H ts) = 1 + (ts |> Seq.sumBy loop)
        loop t

    let rec depth (H ts) : int =
        if Set.isEmpty ts then 0
        else 1 + (ts |> Seq.map depth |> Seq.max)

    let private hylo (baseIso: Iso<Nat, Set<Nat>>) : Iso<T, Nat> =
        makeIso (rank baseIso.From) (unrank baseIso.To)

    let hfs: Encoder<T> = (hylo NatToSet.nat_set).Compose nat

    let ackermann: T -> Nat = asE nat hfs
    let inverseAckermann: Nat -> T = asE hfs nat

    let succ (x: Nat) = x + 1I
    let predTrunc (x: Nat) = if x > 0I then x - 1I else 0I

    let union = (withE setE hfs).Borrow2 Set.union
    let intersect = (withE setE hfs).Borrow2 Set.intersect
    let successor = (withE nat hfs).Borrow succ
    let predecessor = (withE nat hfs).Borrow predTrunc

    let rec format (H ts) : string =
        if Set.isEmpty ts then
            "∅"
        else
            let inner =
                ts
                |> Set.toList
                |> List.sortBy ackermann
                |> List.map format
                |> String.concat ", "
            "{" + inner + "}"

// =============================================================================
// Hereditarily Finite Functions / Ordered Rose Trees (HFFun)
// =============================================================================

module HFFun =
    open Encoders

    type T = H of T list

    let rec unrank (f: Nat -> Nat list) (n: Nat) : T =
        H(f n |> List.map (unrank f))

    let rec rank (g: Nat list -> Nat) (H ts) : Nat =
        ts |> List.map (rank g) |> g

    let rec tsize (H ts) : int =
        1 + List.sumBy tsize ts

    let rec depth (H ts) : int =
        match ts with
        | [] -> 0
        | _ -> 1 + (ts |> List.map depth |> List.max)

    let private hylo (baseIso: Iso<Nat, Nat list>) : Iso<T, Nat> =
        makeIso (rank baseIso.From) (unrank baseIso.To)

    let hff: Encoder<T> = (hylo nat).Compose nat

    let toTree: Nat -> T = asE hff nat
    let toNat: T -> Nat = asE nat hff

    let rec format (H ts) : string =
        match ts with
        | [] -> "[]"
        | _ -> "[" + (ts |> List.map format |> String.concat ", ") + "]"

// =============================================================================
// Directed Graphs (Digraph), DAGs, and Hypergraphs (Tarau 2010)
// =============================================================================

module Digraph =
    open Encoders

    type Edge = Nat * Nat
    type T = Set<Edge>

    let digraphToSet (es: T) : Set<Nat> = es |> Set.map Pairing.bitPair
    let setToDigraph (ns: Set<Nat>) : T = ns |> Set.map Pairing.bitUnpair

    let digraph_set: Iso<T, Set<Nat>> = makeIso digraphToSet setToDigraph
    let digraph: Encoder<T> = digraph_set.Compose setE

    let fromNat: Nat -> T = asE digraph nat
    let toNat: T -> Nat = asE nat digraph

    let format (es: T) : string =
        if Set.isEmpty es then
            "∅"
        else
            es
            |> Set.toList
            |> List.map (fun (u, v) -> sprintf "(%s→%s)" (string u) (string v))
            |> String.concat ", "
            |> sprintf "{%s}"

module DAG =
    open Encoders

    type Edge = Nat * Nat
    type T = Set<Edge>

    let digraphToDag (es: Digraph.T) : T =
        es |> Set.map (fun (x, y) -> (x, y + x + 1I))

    let dagToDigraph (es: T) : Digraph.T =
        es |> Set.map (fun (x, y) -> (x, y - x - 1I))

    let dag_digraph: Iso<T, Digraph.T> = makeIso dagToDigraph digraphToDag
    let dag: Encoder<T> = dag_digraph.Compose Digraph.digraph

    let fromNat: Nat -> T = asE dag nat
    let toNat: T -> Nat = asE nat dag

    let format (es: T) : string = Digraph.format es

module Hypergraph =
    open Encoders

    type T = Set<Set<Nat>>

    let setToHypergraph (ns: Set<Nat>) : T =
        ns |> Set.map (fun n -> NatToSet.natToSet (n + 1I))

    let hypergraphToSet (hs: T) : Set<Nat> =
        hs |> Set.map (fun edge -> NatToSet.setToNat edge - 1I)

    let hypergraph_set: Iso<T, Set<Nat>> = makeIso hypergraphToSet setToHypergraph
    let hypergraph: Encoder<T> = hypergraph_set.Compose setE

    let fromNat: Nat -> T = asE hypergraph nat
    let toNat: T -> Nat = asE nat hypergraph

    let format (hs: T) : string =
        if Set.isEmpty hs then
            "∅"
        else
            hs
            |> Set.toList
            |> List.sortBy NatToSet.setToNat
            |> List.map (fun edge ->
                edge
                |> Set.toList
                |> List.map string
                |> String.concat ", "
                |> sprintf "{%s}")
            |> String.concat ", "
            |> sprintf "{%s}"

// =============================================================================
// Unified World Metadata & Shapeshifter Helpers for UI
// =============================================================================

type WorldId =
    | WNat
    | WSet
    | WList
    | WPair
    | WHFSet
    | WHFFun
    | WDigraph
    | WDAG
    | WHypergraph

type WorldMeta =
    { Id: WorldId
      Name: string
      ShortName: string
      FSharpType: string
      EncoderExpr: string
      AccentColor: string
      Description: string }

let allWorlds: WorldMeta list =
    [ { Id = WNat
        Name = "Natural Number"
        ShortName = "Nat"
        FSharpType = "bigint"
        EncoderExpr = "nat"
        AccentColor = "#c2410c"
        Description = "Arbitrary-precision non-negative integer; binary bits encode set membership." }
      { Id = WSet
        Name = "Finite Set of Naturals"
        ShortName = "Set<Nat>"
        FSharpType = "Set<Nat>"
        EncoderExpr = "setE"
        AccentColor = "#0f766e"
        Description = "Set of exponents of 2 whose sum equals the natural number." }
      { Id = WList
        Name = "Sequence (Root Hub)"
        ShortName = "Nat list"
        FSharpType = "Nat list"
        EncoderExpr = "funE"
        AccentColor = "#1d4ed8"
        Description = "Gap-encoded finite sequence—the central hub (Root) connecting every encoder." }
      { Id = WPair
        Name = "Natural Pair"
        ShortName = "Nat * Nat"
        FSharpType = "Nat * Nat"
        EncoderExpr = "pairE"
        AccentColor = "#b45309"
        Description = "Even/odd bit-interleaving bijection (Morton / Z-order pairing)." }
      { Id = WHFSet
        Name = "Hereditarily Finite Set"
        ShortName = "HFSet"
        FSharpType = "HFSet.T"
        EncoderExpr = "HFSet.hfs"
        AccentColor = "#7c2d12"
        Description = "Pure sets built recursively via Ackermann's bijection (hylo nat_set)." }
      { Id = WHFFun
        Name = "Ordered Rose Tree"
        ShortName = "HFFun"
        FSharpType = "HFFun.T"
        EncoderExpr = "HFFun.hff"
        AccentColor = "#15803d"
        Description = "Hereditarily finite functions / ordered trees via recursive gap lists (hylo nat)." }
      { Id = WDigraph
        Name = "Directed Graph"
        ShortName = "Digraph"
        FSharpType = "Set<Nat * Nat>"
        EncoderExpr = "Digraph.digraph"
        AccentColor = "#4338ca"
        Description = "Each element of Set<Nat> unpairs into a directed edge (u → v)." }
      { Id = WDAG
        Name = "Directed Acyclic Graph"
        ShortName = "DAG"
        FSharpType = "Set<Nat * Nat>"
        EncoderExpr = "DAG.dag"
        AccentColor = "#0369a1"
        Description = "Shifts every edge (x, y) to (x, y + x + 1) so every arrow strictly increases index." }
      { Id = WHypergraph
        Name = "Hypergraph"
        ShortName = "Hypergraph"
        FSharpType = "Set<Set<Nat>>"
        EncoderExpr = "Hypergraph.hypergraph"
        AccentColor = "#9d174d"
        Description = "Each n in Set<Nat> becomes a non-empty hyperedge natToSet(n + 1)." } ]

let worldMeta (id: WorldId) : WorldMeta =
    allWorlds |> List.find (fun w -> w.Id = id)

let formatNatSet (s: Set<Nat>) : string =
    if Set.isEmpty s then "∅"
    else "{" + (s |> Set.toList |> List.map string |> String.concat ", ") + "}"

let formatNatList (xs: Nat list) : string =
    "[" + (xs |> List.map string |> String.concat "; ") + "]"

let formatInWorld (w: WorldId) (n: Nat) : string =
    let n = clampNat n
    match w with
    | WNat -> string n
    | WSet -> formatNatSet (NatToSet.natToSet n)
    | WList -> formatNatList (Encoders.nat.To n)
    | WPair ->
        let (a, b) = Pairing.bitUnpair n
        sprintf "(%s, %s)" (string a) (string b)
    | WHFSet -> HFSet.format (HFSet.inverseAckermann n)
    | WHFFun -> HFFun.format (HFFun.toTree n)
    | WDigraph -> Digraph.format (Digraph.fromNat n)
    | WDAG -> DAG.format (DAG.fromNat n)
    | WHypergraph -> Hypergraph.format (Hypergraph.fromNat n)

let toBinaryString (n: Nat) : string =
    let n = clampNat n
    if n = 0I then
        "0"
    else
        let rec loop curr acc =
            if curr = 0I then acc
            else
                let bit = if curr % 2I = 1I then "1" else "0"
                loop (curr / 2I) (bit + acc)
        loop n ""

// =============================================================================
// Borrowed Operations Showcase (Real Borrow / Borrow2 via Encoders)
// =============================================================================

type BorrowOpId =
    | OpSucc
    | OpPred
    | OpAdd
    | OpSetUnion
    | OpSetIntersect
    | OpSetSymDiff
    | OpListAppend
    | OpListRev
    | OpPairSwap

type BorrowOpMeta =
    { Id: BorrowOpId
      Name: string
      DonorWorld: WorldId
      IsBinary: bool
      Symbol: string
      FSharpOp: string
      AlgebraicNote: string
      Explanation: string }

let allBorrowOps: BorrowOpMeta list =
    [ { Id = OpSucc
        Name = "Successor (+1)"
        DonorWorld = WNat
        IsBinary = false
        Symbol = "succ"
        FSharpOp = "(fun x -> x + 1I)"
        AlgebraicNote = "Injective step through every structure in the universe"
        Explanation = "Increments the underlying natural number by 1, stepping to the very next tree, set, digraph, or DAG." }
      { Id = OpPred
        Name = "Predecessor (trunc)"
        DonorWorld = WNat
        IsBinary = false
        Symbol = "pred"
        FSharpOp = "(fun x -> if x > 0I then x - 1I else 0I)"
        AlgebraicNote = "Left-inverse of succ on nonzero values; clamped at 0 for totality"
        Explanation = "Decrements the underlying natural number by 1 (clamped at 0 so the operation remains total)." }
      { Id = OpSetUnion
        Name = "Set Union (∪)"
        DonorWorld = WSet
        IsBinary = true
        Symbol = "∪"
        FSharpOp = "Set.union"
        AlgebraicNote = "Commutative, associative, idempotent monoid with identity ∅ (0)"
        Explanation = "On Nat this is bitwise OR; on HFSet it is genuine set-theoretic union; on Digraph/DAG/Hypergraph it merges edge sets!" }
      { Id = OpSetIntersect
        Name = "Set Intersection (∩)"
        DonorWorld = WSet
        IsBinary = true
        Symbol = "∩"
        FSharpOp = "Set.intersect"
        AlgebraicNote = "Commutative, associative, idempotent semilattice"
        Explanation = "On Nat this is bitwise AND; on HFSet it keeps common members; on Digraph/DAG it takes common edges!" }
      { Id = OpSetSymDiff
        Name = "Symmetric Diff (△)"
        DonorWorld = WSet
        IsBinary = true
        Symbol = "△"
        FSharpOp = "symDiff"
        AlgebraicNote = "Abelian group of exponent 2 (self-inverse: x △ x = 0)"
        Explanation = "On Nat this is bitwise XOR; on Digraph/DAG it toggles edges present in exactly one graph!" }
      { Id = OpListAppend
        Name = "List Append (@)"
        DonorWorld = WList
        IsBinary = true
        Symbol = "@"
        FSharpOp = "(@)"
        AlgebraicNote = "Associative, non-commutative monoid with identity [] (0)"
        Explanation = "Concatenates gap-encoded Root lists! Borrowed onto Nat, it creates a surprising associative, non-commutative binary operator on integers." }
      { Id = OpAdd
        Name = "Addition (+)"
        DonorWorld = WNat
        IsBinary = true
        Symbol = "+"
        FSharpOp = "(+)"
        AlgebraicNote = "Commutative, associative monoid with identity 0"
        Explanation = "Lets you add two trees, two hereditarily finite sets, or two graphs together with full Peano arithmetic laws." }
      { Id = OpListRev
        Name = "List Reverse"
        DonorWorld = WList
        IsBinary = false
        Symbol = "rev"
        FSharpOp = "List.rev"
        AlgebraicNote = "Involution (rev (rev x) = x) on every structure!"
        Explanation = "Reverses the gap-encoded sequence in Root—creating an order-2 self-inverse symmetry on numbers, sets, trees, and graphs." }
      { Id = OpPairSwap
        Name = "Swap Pair"
        DonorWorld = WPair
        IsBinary = false
        Symbol = "swap"
        FSharpOp = "(fun (a, b) -> (b, a))"
        AlgebraicNote = "Involution (swap (swap x) = x) exchanging even & odd bits"
        Explanation = "Swaps the even-indexed and odd-indexed bits of a number (2k ↔ 2k+1 in Set<Nat>), giving an order-2 symmetry across every world!" } ]

let borrowOpMeta (id: BorrowOpId) : BorrowOpMeta =
    allBorrowOps |> List.find (fun op -> op.Id = id)

let private symDiff (a: Set<Nat>) (b: Set<Nat>) : Set<Nat> =
    Set.union (Set.difference a b) (Set.difference b a)

// Execute the actual borrowed operation through Encoders.withE + Borrow/Borrow2!
let runBorrowedOp (opId: BorrowOpId) (xNat: Nat) (yNat: Nat) : Nat * string * string option * string =
    let x = clampNat xNat
    let y = clampNat yNat
    match opId with
    | OpSucc ->
        let res = (Encoders.withE Encoders.nat Encoders.nat).Borrow HFSet.succ x
        (res, string x, None, string res)
    | OpPred ->
        let res = (Encoders.withE Encoders.nat Encoders.nat).Borrow HFSet.predTrunc x
        (res, string x, None, string res)
    | OpAdd ->
        let res = (Encoders.withE Encoders.nat Encoders.nat).Borrow2 (+) x y
        (res, string x, Some (string y), string res)
    | OpSetUnion ->
        let isoSetNat = Encoders.withE Encoders.setE Encoders.nat
        let dx, dy = isoSetNat.From x, isoSetNat.From y
        let dres = Set.union dx dy
        let res = isoSetNat.Borrow2 Set.union x y
        (res, formatNatSet dx, Some (formatNatSet dy), formatNatSet dres)
    | OpSetIntersect ->
        let isoSetNat = Encoders.withE Encoders.setE Encoders.nat
        let dx, dy = isoSetNat.From x, isoSetNat.From y
        let dres = Set.intersect dx dy
        let res = isoSetNat.Borrow2 Set.intersect x y
        (res, formatNatSet dx, Some (formatNatSet dy), formatNatSet dres)
    | OpSetSymDiff ->
        let isoSetNat = Encoders.withE Encoders.setE Encoders.nat
        let dx, dy = isoSetNat.From x, isoSetNat.From y
        let dres = symDiff dx dy
        let res = isoSetNat.Borrow2 symDiff x y
        (res, formatNatSet dx, Some (formatNatSet dy), formatNatSet dres)
    | OpListAppend ->
        let isoListNat = Encoders.withE Encoders.funE Encoders.nat
        let dx, dy = isoListNat.From x, isoListNat.From y
        let dres = dx @ dy
        let res = isoListNat.Borrow2 (@) x y
        (res, formatNatList dx, Some (formatNatList dy), formatNatList dres)
    | OpListRev ->
        let isoListNat = Encoders.withE Encoders.funE Encoders.nat
        let dx = isoListNat.From x
        let dres = List.rev dx
        let res = isoListNat.Borrow List.rev x
        (res, formatNatList dx, None, formatNatList dres)
    | OpPairSwap ->
        let isoPairNat = Encoders.withE Pairing.pairE Encoders.nat
        let (a, b) = isoPairNat.From x
        let dres = (b, a)
        let res = isoPairNat.Borrow (fun (u, v) -> (v, u)) x
        (res, sprintf "(%s, %s)" (string a) (string b), None, sprintf "(%s, %s)" (string (fst dres)) (string (snd dres)))

// =============================================================================
// Hylomorphism Unfold Trace (for Interactive Walkthrough)
// =============================================================================

type HyloStep =
    { Depth: int
      Label: string
      Expression: string }

let rec private expandHfsAtDepth (maxDepth: int) (n: Nat) : string =
    if maxDepth <= 0 then
        string n
    else
        let s = NatToSet.natToSet n
        if Set.isEmpty s then
            "∅"
        else
            s
            |> Set.toList
            |> List.map (expandHfsAtDepth (maxDepth - 1))
            |> String.concat ", "
            |> sprintf "{%s}"

let traceHfsUnfold (n: Nat) : HyloStep list =
    let n = clampNat n
    let tree = HFSet.inverseAckermann n
    let maxD = HFSet.depth tree
    [ for d in 0 .. maxD + 1 ->
        { Depth = d
          Label =
            if d = 0 then "Start: Nat"
            elif d = maxD + 1 then "Fixed point: HFSet.T"
            else sprintf "Unfold step %d (nat_set)" d
          Expression = expandHfsAtDepth d n } ]
    |> List.distinctBy (fun s -> s.Expression)

let rec private expandHffAtDepth (maxDepth: int) (n: Nat) : string =
    if maxDepth <= 0 then
        string n
    else
        let xs = Encoders.nat.To n
        match xs with
        | [] -> "[]"
        | _ ->
            xs
            |> List.map (expandHffAtDepth (maxDepth - 1))
            |> String.concat ", "
            |> sprintf "[%s]"

let traceHffUnfold (n: Nat) : HyloStep list =
    let n = clampNat n
    let tree = HFFun.toTree n
    let maxD = HFFun.depth tree
    [ for d in 0 .. maxD + 1 ->
        { Depth = d
          Label =
            if d = 0 then "Start: Nat"
            elif d = maxD + 1 then "Fixed point: HFFun.T"
            else sprintf "Unfold step %d (nat)" d
          Expression = expandHffAtDepth d n } ]
    |> List.distinctBy (fun s -> s.Expression)

// =============================================================================
// Executable Law Verifier (Property Checks — not formal proofs!)
// =============================================================================

type LawCheckResult =
    { Name: string
      Category: string
      Passed: bool
      TestedCount: int
      Detail: string }

let runLawSuite (limit: int) : LawCheckResult list =
    let maxN = max 1 (min 500 limit)
    let range = [ 0 .. maxN ] |> List.map bigint

    let checkRoundTrip name (enc: Encoders.Encoder<'a>) =
        let isoNatA = Encoders.withE Encoders.nat enc
        let mutable ok = true
        let mutable failMsg = ""
        for n in range do
            if ok then
                let a = isoNatA.To n
                let n2 = isoNatA.From a
                let a2 = isoNatA.To n2
                if n <> n2 || a <> a2 then
                    ok <- false
                    failMsg <- sprintf "Counterexample at n=%s (got %s)" (string n) (string n2)
        { Name = name
          Category = "Bijection Round-Trip"
          Passed = ok
          TestedCount = maxN + 1
          Detail =
            if ok then sprintf "from (to n) = n and to (from a) = a for all n ∈ [0..%d]" maxN
            else failMsg }

    let roundTrips =
        [ checkRoundTrip "Nat ↔ Set<Nat> (nat_set)" Encoders.setE
          checkRoundTrip "Nat ↔ Nat list (Root / gap encoding)" Encoders.funE
          checkRoundTrip "Nat ↔ Nat * Nat (bitPair / bitUnpair)" Pairing.pairE
          checkRoundTrip "Nat ↔ HFSet (Ackermann hylo)" HFSet.hfs
          checkRoundTrip "Nat ↔ HFFun (Rose tree hylo)" HFFun.hff
          checkRoundTrip "Nat ↔ Digraph" Digraph.digraph
          checkRoundTrip "Nat ↔ DAG (strictly acyclic)" DAG.dag
          checkRoundTrip "Nat ↔ Hypergraph" Hypergraph.hypergraph ]

    // Check DAG acyclicity property: every edge (u, v) satisfies u < v
    let dagAcyclic =
        let mutable ok = true
        let mutable edgesChecked = 0
        for n in range do
            for (u, v) in DAG.fromNat n do
                edgesChecked <- edgesChecked + 1
                if not (u < v) then ok <- false
        { Name = "DAG strict ordering (u < v)"
          Category = "Structural Invariant"
          Passed = ok
          TestedCount = edgesChecked
          Detail = sprintf "All %d edges across n ∈ [0..%d] satisfy u < v (guaranteed acyclic)" edgesChecked maxN }

    // Check borrowed associativity: List.(@) borrowed onto Nat
    let appendNat = (Encoders.withE Encoders.funE Encoders.nat).Borrow2 (@)
    let small = [ 0I .. 7I ]
    let mutable assocOk = true
    let mutable assocCount = 0
    for a in small do
        for b in small do
            for c in small do
                assocCount <- assocCount + 1
                if appendNat (appendNat a b) c <> appendNat a (appendNat b c) then
                    assocOk <- false
    let appendAssocCheck =
        { Name = "Borrowed List.(@) on Nat is associative"
          Category = "Transferred Law"
          Passed = assocOk
          TestedCount = assocCount
          Detail = sprintf "Checked (a ⊕ b) ⊕ c = a ⊕ (b ⊕ c) on %d triples (identity = 0)" assocCount }

    // Check borrowed commutativity & idempotence: Set.union borrowed onto HFFun
    let unionHff = (Encoders.withE Encoders.setE HFFun.hff).Borrow2 Set.union
    let mutable commOk = true
    let mutable commCount = 0
    for a in [ 0I .. 15I ] do
        let ta = HFFun.toTree a
        if unionHff ta ta <> ta then commOk <- false
        for b in [ 0I .. 15I ] do
            let tb = HFFun.toTree b
            commCount <- commCount + 1
            if unionHff ta tb <> unionHff tb ta then commOk <- false
    let unionHffCheck =
        { Name = "Borrowed Set.union on HFFun is commutative & idempotent"
          Category = "Transferred Law"
          Passed = commOk
          TestedCount = commCount
          Detail = sprintf "Checked t₁ ∪ t₂ = t₂ ∪ t₁ and t ∪ t = t on %d tree pairs" commCount }

    // Check borrowed involution: Pair.swap on Digraph is self-inverse (swap (swap g) = g)
    let swapDigraph = (Encoders.withE Pairing.pairE Digraph.digraph).Borrow (fun (a, b) -> (b, a))
    let mutable swapOk = true
    for n in range do
        let g = Digraph.fromNat n
        if swapDigraph (swapDigraph g) <> g then swapOk <- false
    let swapDigraphCheck =
        { Name = "Borrowed Pair.swap on Digraph is an involution"
          Category = "Transferred Law"
          Passed = swapOk
          TestedCount = maxN + 1
          Detail = sprintf "swap(swap(g)) = g for all n ∈ [0..%d] (order-2 symmetry transferred from Nat * Nat)" maxN }

    roundTrips @ [ dagAcyclic; appendAssocCheck; unionHffCheck; swapDigraphCheck ]
