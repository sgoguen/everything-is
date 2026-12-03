module EverythingIs.App

open System
open Fable.Core
open Feliz
open EverythingIs.Iso
open EverythingIs.Visuals

// =============================================================================
// Curated Presets & Code Snippets
// =============================================================================

// Vite bundles the repository-owned Markdown as text and watches it in dev mode.
[<ImportDefault("../content/article.md?raw")>]
let private articleMarkdown: string = jsNative

[<Import("renderMarkdown", "./markdown.js")>]
let private markdownToHtml (markdown: string) : string = jsNative

[<Import("highlightFSharp", "./markdown.js")>]
let private highlightFSharp (code: string) : string = jsNative

let private fsharpBlock (code: string) =
    Html.pre [
        prop.className "code-block"
        prop.children [
            Html.code [ prop.className "language-fsharp"; prop.innerHtml (highlightFSharp code) ]
        ]
    ]

// The article marks widget spots with <!-- widget: name -->. Split there, so
// each Markdown chunk renders as HTML and each marker becomes a live component.
// Regex.Split with a capture group alternates: text, name, text, name, ...
let private articleParts =
    System.Text.RegularExpressions.Regex.Split(articleMarkdown, @"<!--\s*widget:\s*([\w-]+)\s*-->")
    |> Array.mapi (fun i part -> if i % 2 = 0 then Choice1Of2(markdownToHtml part) else Choice2Of2 part)

let private storyIntro () =
    Html.article [
        prop.className "story"
        prop.children [
            for i, part in Array.indexed articleParts do
                match part with
                // Trusted author content only; Markdown can include HTML for anchors.
                | Choice1Of2 html -> Html.div [ prop.key i; prop.className "story-chunk"; prop.innerHtml html ]
                | Choice2Of2 name -> Html.div [ prop.key i; prop.children [ EverythingIs.Widgets.render name ] ]
        ]
    ]

let private presets: (string * bigint) list =
    [ ("0 · ∅", 0I)
      ("1 · {∅}", 1I)
      ("5 · {0,2}", 5I)
      ("10 · (0,3)", 10I)
      ("21 · alt bits", 21I)
      ("42 · classic", 42I)
      ("73 · rich DAG", 73I)
      ("137 · fine", 137I)
      ("255 · full byte", 255I) ]

let private safeParseNat (text: string) : bigint option =
    let trimmed = text.Trim()
    if String.IsNullOrWhiteSpace trimmed then
        Some 0I
    else
        match bigint.TryParse trimmed with
        | true, v when v >= 0I && v <= 1000000I -> Some v
        | true, v when v > 1000000I -> Some 1000000I
        | _ -> None

type private CodeTab =
    | TabCore
    | TabBase
    | TabHylo
    | TabGraphs

let private codeSnippet (tab: CodeTab) : string =
    match tab with
    | TabCore ->
        """[<Interface>]
type Iso<'A, 'B> =
    abstract To: ('A -> 'B)
    abstract From: ('B -> 'A)

let makeIso toFn fromFn =
    { new Iso<'A, 'B> with
        member _.To = toFn
        member _.From = fromFn }

// Groupoid operations: identity, inversion, composition, borrowing
type Iso<'A, 'B> with
    member this.Invert() = makeIso this.From this.To
    member this.Compose(other: Iso<'B, 'C>) =
        makeIso (this.To >> other.To) (other.From >> this.From)

    member this.Borrow(f: 'A -> 'A) : 'B -> 'B =
        this.From >> f >> this.To

    member this.Borrow2(f: 'A -> 'A -> 'A) : 'B -> 'B -> 'B =
        fun b1 b2 -> f (this.From b1) (this.From b2) |> this.To

// Computation expression for composing chains of isomorphisms
type IsoBuilder() =
    member _.YieldFrom(i: Iso<'A, 'B>) = i
    member _.Combine(first: Iso<'A, 'B>, rest: unit -> Iso<'B, 'C>) =
        first.Compose(rest())
    member _.Delay(f) = f
    member _.Run(f) = f()

let iso = IsoBuilder()"""
    | TabBase ->
        """type Nat = bigint
type Root = Nat list
type Encoder<'a> = Iso<'a, Root>

// Any two encoders form a direct isomorphism through Root!
let withE (a: Encoder<'a>) (b: Encoder<'b>) : Iso<'a, 'b> =
    a.Compose(b.Invert())

let asE (a: Encoder<'a>) (b: Encoder<'b>) : 'b -> 'a =
    (withE a b).From

// Nat <-> Set<Nat>: binary bit positions (Ackermann's base step)
// 42 = 2^1 + 2^3 + 2^5  <->  {1, 3, 5}
let nat_set : Iso<Nat, Set<Nat>> = makeIso natToSet setToNat

// Set<Nat> <-> Nat list: gap encoding
// {1, 3, 5}  <->  [1; 1; 1]
let set_list : Iso<Set<Nat>, Nat list> = makeIso setToList listToSet

// Hub encoders
let funE : Encoder<Root> = makeIso id id
let setE : Encoder<Set<Nat>> = set_list
let nat  : Encoder<Nat> = iso { yield! nat_set; yield! set_list }"""
    | TabHylo ->
        """// Hereditarily Finite Sets (Ackermann's bijection)
module HFSet =
    type T = H of Set<T>

    let rec unrank f n = H (f n |> Set.map (unrank f))
    let rec rank g (H ts) = ts |> Set.map (rank g) |> g

    let private hylo (baseIso: Iso<Nat, Set<Nat>>) : Iso<T, Nat> =
        makeIso (rank baseIso.From) (unrank baseIso.To)

    let hfs : Encoder<T> = (hylo nat_set).Compose nat

    // Borrow operations from Set<Nat> and Nat directly onto HFSet!
    let union     = (withE setE hfs).Borrow2 Set.union
    let successor = (withE nat hfs).Borrow (fun x -> x + 1I)

// Hereditarily Finite Functions (Ordered Rose Trees)
module HFFun =
    type T = H of T list

    let rec unrank f n = H (f n |> List.map (unrank f))
    let rec rank g (H ts) = ts |> List.map (rank g) |> g

    let hff : Encoder<T> =
        (makeIso (rank nat.From) (unrank nat.To)).Compose nat"""
    | TabGraphs ->
        """// Bit-interleaving pairing: Nat <-> Nat * Nat
let bitPair (i, j) =
    let evens = natToSet i |> Set.map (fun x -> 2I * x)
    let odds  = natToSet j |> Set.map (fun x -> 2I * x + 1I)
    setToNat (Set.union evens odds)

// Directed Graphs: each element of Set<Nat> unpairs into (u, v)
let digraph : Encoder<Set<Nat * Nat>> =
    (makeIso (Set.map bitPair) (Set.map bitUnpair)).Compose setE

// DAGs: shift (x, y) <-> (x, y + x + 1) so every edge has x < y!
let dag : Encoder<Set<Nat * Nat>> =
    let dagToDigraph = Set.map (fun (x, y) -> (x, y - x - 1I))
    let digraphToDag = Set.map (fun (x, y) -> (x, y + x + 1I))
    (makeIso dagToDigraph digraphToDag).Compose digraph

// Hypergraphs: each n in Set<Nat> becomes non-empty edge natToSet(n + 1)
let hypergraph : Encoder<Set<Set<Nat>>> =
    let hToSet = Set.map (fun e -> setToNat e - 1I)
    let setToH = Set.map (fun n -> natToSet (n + 1I))
    (makeIso hToSet setToH).Compose setE"""

// =============================================================================
// World Option Helpers
// =============================================================================

let private worldFromKey (k: string) : WorldId =
    match k with
    | "WNat" -> WNat
    | "WSet" -> WSet
    | "WList" -> WList
    | "WPair" -> WPair
    | "WHFSet" -> WHFSet
    | "WHFFun" -> WHFFun
    | "WDigraph" -> WDigraph
    | "WDAG" -> WDAG
    | "WHypergraph" -> WHypergraph
    | _ -> WHFSet

let private worldToKey (w: WorldId) : string =
    match w with
    | WNat -> "WNat"
    | WSet -> "WSet"
    | WList -> "WList"
    | WPair -> "WPair"
    | WHFSet -> "WHFSet"
    | WHFFun -> "WHFFun"
    | WDigraph -> "WDigraph"
    | WDAG -> "WDAG"
    | WHypergraph -> "WHypergraph"

let private opFromKey (k: string) : BorrowOpId =
    match k with
    | "OpSucc" -> OpSucc
    | "OpPred" -> OpPred
    | "OpAdd" -> OpAdd
    | "OpSetUnion" -> OpSetUnion
    | "OpSetIntersect" -> OpSetIntersect
    | "OpSetSymDiff" -> OpSetSymDiff
    | "OpListAppend" -> OpListAppend
    | "OpListRev" -> OpListRev
    | "OpPairSwap" -> OpPairSwap
    | _ -> OpSetUnion

let private opToKey (op: BorrowOpId) : string =
    match op with
    | OpSucc -> "OpSucc"
    | OpPred -> "OpPred"
    | OpAdd -> "OpAdd"
    | OpSetUnion -> "OpSetUnion"
    | OpSetIntersect -> "OpSetIntersect"
    | OpSetSymDiff -> "OpSetSymDiff"
    | OpListAppend -> "OpListAppend"
    | OpListRev -> "OpListRev"
    | OpPairSwap -> "OpPairSwap"

// =============================================================================
// Main Application Component
// =============================================================================

[<ReactComponent>]
let App () =
    let (activeNat, setActiveNat) = React.useState 42I
    let (natInput, setNatInput) = React.useState "42"

    // Groupoid explorer state
    let (srcWorld, setSrcWorld) = React.useState WNat
    let (dstWorld, setDstWorld) = React.useState WDAG
    let (pickSourceNext, setPickSourceNext) = React.useState true

    // Borrowing workbench state
    let (homeWorld, setHomeWorld) = React.useState WHFFun
    let (borrowOp, setBorrowOp) = React.useState OpSucc
    let (opX, setOpX) = React.useState 10I
    let (opY, setOpY) = React.useState 5I

    // Law verifier state
    let (lawLimit, setLawLimit) = React.useState 255
    let (lawResults, setLawResults) = React.useState<LawCheckResult list option> None

    // Code tab state
    let (codeTab, setCodeTab) = React.useState TabCore

    let updateNat (n: bigint) =
        let clamped = max 0I (min 1000000I n)
        setActiveNat clamped
        setNatInput (string clamped)

    let currentSet = NatToSet.natToSet activeNat
    let currentList = Encoders.nat.To activeNat
    let (pairA, pairB) = Pairing.bitUnpair activeNat
    let hfsVal = HFSet.inverseAckermann activeNat
    let hffVal = HFFun.toTree activeNat

    let bitTerms =
        if Set.isEmpty currentSet then
            "0 (empty sum)"
        else
            currentSet
            |> Set.toList
            |> List.map (fun k -> sprintf "2^%s" (string k))
            |> String.concat " + "

    let toggleBit (bitPos: int) =
        let k = bigint bitPos
        let nextSet =
            if Set.contains k currentSet then Set.remove k currentSet
            else Set.add k currentSet
        updateNat (NatToSet.setToNat nextSet)

    let updateListAt (idx: int) (delta: bigint) =
        let nextList =
            currentList
            |> List.mapi (fun i v -> if i = idx then max 0I (v + delta) else v)
        let candidate = Encoders.nat.From nextList
        if candidate <= 1000000I then updateNat candidate

    let removeListAt (idx: int) =
        let nextList =
            currentList
            |> List.indexed
            |> List.filter (fun (i, _) -> i <> idx)
            |> List.map snd
        updateNat (Encoders.nat.From nextList)

    let appendGapZero () =
        let nextList = currentList @ [ 0I ]
        let candidate = Encoders.nat.From nextList
        if candidate <= 1000000I then updateNat candidate

    let updatePair (a: bigint) (b: bigint) =
        let a' = max 0I a
        let b' = max 0I b
        let candidate = Pairing.bitPair (a', b')
        if candidate <= 1000000I then updateNat candidate

    let handleHubClick (w: WorldId) =
        if pickSourceNext then
            setSrcWorld w
            setPickSourceNext false
        else
            setDstWorld w
            setPickSourceNext true

    // Borrowing calculation
    let opMeta = borrowOpMeta borrowOp
    let homeMeta = worldMeta homeWorld
    let donorMeta = worldMeta opMeta.DonorWorld
    let (borrowedResNat, donorXStr, donorYOpt, donorResStr) = runBorrowedOp borrowOp opX opY

    let borrowFSharpExpr =
        if opMeta.IsBinary then
            sprintf "(withE %s %s).Borrow2 %s" donorMeta.EncoderExpr homeMeta.EncoderExpr opMeta.FSharpOp
        else
            sprintf "(withE %s %s).Borrow %s" donorMeta.EncoderExpr homeMeta.EncoderExpr opMeta.FSharpOp

    Html.div [
        // Sticky Navigation Bar
        Html.header [
            prop.className "topbar"
            prop.children [
                Html.div [
                    prop.className "topbar-inner"
                    prop.children [
                        Html.div [
                            prop.className "brand"
                            prop.children [
                                Html.span [ prop.className "brand-title"; prop.text "Everything Is Everything" ]
                                Html.span [ prop.className "brand-tag"; prop.text "F# · Fable" ]
                            ]
                        ]
                        Html.nav [
                            prop.className "nav-links"
                            prop.children [
                                Html.a [ prop.href "#story"; prop.text "The story" ]
                                Html.a [ prop.href "#iso"; prop.text "Iso" ]
                                Html.a [ prop.href "#shapeshifter"; prop.text "Shapeshifter" ]
                                Html.a [ prop.href "#groupoid"; prop.text "Groupoid" ]
                                Html.a [ prop.href "#borrowing"; prop.text "Borrowing" ]
                                Html.a [ prop.href "#hylomorphisms"; prop.text "Hylomorphisms" ]
                                Html.a [ prop.href "#laws"; prop.text "Laws" ]
                                Html.a [ prop.href "#code"; prop.text "F# Code" ]
                                Html.span [ prop.className "nav-pill"; prop.text (sprintf "n = %s" (string activeNat)) ]
                            ]
                        ]
                    ]
                ]
            ]
        ]

        Html.main [
            prop.className "container"
            prop.children [
                // =============================================================
                // HERO & TRIBUTE
                // =============================================================
                Html.section [
                    prop.id "story"
                    prop.className "hero"
                    prop.children [
                        Html.div [
                            prop.className "tribute-kicker"
                            prop.children [
                                Html.span [ prop.className "tribute-dot" ]
                                Html.span [
                                    prop.text "In memory of Paul Tarau · Based on “Everything Is Everything” Revisited (Complex Systems, 2010)"
                                ]
                            ]
                        ]
                        storyIntro ()

                        // Main Interactive Scrubber
                        Html.div [
                            prop.className "control-bar"
                            prop.children [
                                Html.div [
                                    prop.className "control-row"
                                    prop.children [
                                        Html.div [
                                            prop.className "num-stepper"
                                            prop.children [
                                                Html.span [ prop.className "num-label"; prop.text "n =" ]
                                                Html.button [
                                                    prop.className "btn btn-icon"
                                                    prop.title "Decrement"
                                                    prop.onClick (fun _ -> updateNat (activeNat - 1I))
                                                    prop.text "−"
                                                ]
                                                Html.input [
                                                    prop.className "num-input"
                                                    prop.type' "text"
                                                    prop.value natInput
                                                    prop.onChange (fun (v: string) ->
                                                        setNatInput v
                                                        match safeParseNat v with
                                                        | Some parsed -> setActiveNat parsed
                                                        | None -> ())
                                                ]
                                                Html.button [
                                                    prop.className "btn btn-icon"
                                                    prop.title "Increment"
                                                    prop.onClick (fun _ -> updateNat (activeNat + 1I))
                                                    prop.text "+"
                                                ]
                                                Html.button [
                                                    prop.className "btn"
                                                    prop.onClick (fun _ ->
                                                        let r = Random().Next(1, 256)
                                                        updateNat (bigint r))
                                                    prop.text "Random"
                                                ]
                                            ]
                                        ]
                                        Html.div [
                                            prop.style [ style.fontFamily "JetBrains Mono, monospace"; style.fontSize 13; style.color "#57534e" ]
                                            prop.text (sprintf "Root = %s   ·   0b%s" (formatNatList currentList) (toBinaryString activeNat))
                                        ]
                                    ]
                                ]
                                Html.div [
                                    prop.className "preset-strip"
                                    prop.children [
                                        Html.span [ prop.className "preset-label"; prop.text "Try:" ]
                                        for (label, v) in presets do
                                            Html.button [
                                                prop.key label
                                                prop.className (if activeNat = v then "chip chip-active" else "chip")
                                                prop.onClick (fun _ -> updateNat v)
                                                prop.text label
                                            ]
                                    ]
                                ]
                            ]
                        ]
                    ]
                ]

                // =============================================================
                // SECTION 1: THE LIVE SHAPESHIFTER (9 ISOMORPHIC WORLDS)
                // =============================================================
                Html.section [
                    prop.id "shapeshifter"
                    prop.className "section"
                    prop.children [
                        Html.div [
                            prop.className "section-header"
                            prop.children [
                                Html.div [ prop.className "section-eyebrow"; prop.text "01 · Nine Views of One Value" ]
                                Html.h2 [ prop.text "The Live Shapeshifter" ]
                                Html.p [
                                    prop.className "section-desc"
                                    prop.text "Every card below displays the exact same object—transformed through bijective F# encoders in Iso.fs. Edit the number, toggle bits in Set<Nat>, tweak gaps in Root, or adjust (a, b): all nine worlds stay in lockstep."
                                ]
                            ]
                        ]

                        Html.div [
                            prop.className "world-grid"
                            prop.children [
                                // 1. Natural Number
                                Html.article [
                                    prop.className "world-card"
                                    prop.children [
                                        Html.div [
                                            prop.className "card-head"
                                            prop.children [
                                                Html.div [
                                                    prop.className "card-title"
                                                    prop.children [
                                                        Html.span [ prop.className "accent-dot"; prop.style [ style.backgroundColor "#c2410c" ] ]
                                                        Html.text "Natural Number"
                                                    ]
                                                ]
                                                Html.span [ prop.className "type-badge"; prop.text "Nat (bigint)" ]
                                            ]
                                        ]
                                        Html.p [ prop.className "card-desc"; prop.text "Every non-negative integer is a canonical sum of distinct powers of two." ]
                                        Html.div [
                                            prop.className "value-display"
                                            prop.children [
                                                Html.div [ prop.className "big-nat-value"; prop.text (string activeNat) ]
                                                Html.div [ prop.className "binary-decomp"; prop.text (sprintf "= %s" bitTerms) ]
                                                Html.div [ prop.className "binary-decomp"; prop.text (sprintf "binary: 0b%s" (toBinaryString activeNat)) ]
                                            ]
                                        ]
                                    ]
                                ]

                                // 2. Finite Set of Naturals (Interactive Bit Toggles)
                                Html.article [
                                    prop.className "world-card"
                                    prop.children [
                                        Html.div [
                                            prop.className "card-head"
                                            prop.children [
                                                Html.div [
                                                    prop.className "card-title"
                                                    prop.children [
                                                        Html.span [ prop.className "accent-dot"; prop.style [ style.backgroundColor "#0f766e" ] ]
                                                        Html.text "Finite Set (Click Bits)"
                                                    ]
                                                ]
                                                Html.span [ prop.className "type-badge"; prop.text "Set<Nat>" ]
                                            ]
                                        ]
                                        Html.p [ prop.className "card-desc"; prop.text "nat_set maps a number to the set of its 1-bit positions. Click any bit to toggle membership." ]
                                        Html.div [
                                            prop.className "bit-grid"
                                            prop.children [
                                                for bit in 0 .. 11 do
                                                    let isOn = Set.contains (bigint bit) currentSet
                                                    Html.button [
                                                        prop.key (sprintf "bit-%d" bit)
                                                        prop.className (if isOn then "bit-btn bit-btn-on" else "bit-btn")
                                                        prop.onClick (fun _ -> toggleBit bit)
                                                        prop.title (sprintf "Toggle %d (2^%d)" bit bit)
                                                        prop.children [
                                                            Html.span [ prop.className "bit-exp"; prop.text (sprintf "2^%d" bit) ]
                                                            Html.span [ prop.className "bit-val"; prop.text (string bit) ]
                                                        ]
                                                    ]
                                            ]
                                        ]
                                        Html.div [ prop.className "value-display"; prop.text (formatNatSet currentSet) ]
                                    ]
                                ]

                                // 3. Root Sequence (Interactive Gap List)
                                Html.article [
                                    prop.className "world-card"
                                    prop.children [
                                        Html.div [
                                            prop.className "card-head"
                                            prop.children [
                                                Html.div [
                                                    prop.className "card-title"
                                                    prop.children [
                                                        Html.span [ prop.className "accent-dot"; prop.style [ style.backgroundColor "#1d4ed8" ] ]
                                                        Html.text "Sequence (Root Hub)"
                                                    ]
                                                ]
                                                Html.span [ prop.className "type-badge"; prop.text "Root = Nat list" ]
                                            ]
                                        ]
                                        Html.p [ prop.className "card-desc"; prop.text "set_list encodes sorted sets as non-negative gaps between elements. Every encoder connects here." ]
                                        Html.div [
                                            prop.className "gap-editor"
                                            prop.children [
                                                for idx, v in List.indexed currentList do
                                                    Html.div [
                                                        prop.key (sprintf "gap-%d" idx)
                                                        prop.className "gap-pill"
                                                        prop.children [
                                                            Html.button [
                                                                prop.onClick (fun _ -> updateListAt idx -1I)
                                                                prop.title "Decrease gap"
                                                                prop.text "−"
                                                            ]
                                                            Html.span [ prop.text (string v) ]
                                                            Html.button [
                                                                prop.onClick (fun _ -> updateListAt idx 1I)
                                                                prop.title "Increase gap"
                                                                prop.text "+"
                                                            ]
                                                            Html.button [
                                                                prop.onClick (fun _ -> removeListAt idx)
                                                                prop.title "Remove element"
                                                                prop.text "×"
                                                            ]
                                                        ]
                                                    ]
                                                Html.button [
                                                    prop.className "chip"
                                                    prop.onClick (fun _ -> appendGapZero ())
                                                    prop.text "+ push 0"
                                                ]
                                            ]
                                        ]
                                        Html.div [ prop.className "value-display"; prop.text (formatNatList currentList) ]
                                    ]
                                ]

                                // 4. Bit-Interleaved Pair
                                Html.article [
                                    prop.className "world-card"
                                    prop.children [
                                        Html.div [
                                            prop.className "card-head"
                                            prop.children [
                                                Html.div [
                                                    prop.className "card-title"
                                                    prop.children [
                                                        Html.span [ prop.className "accent-dot"; prop.style [ style.backgroundColor "#b45309" ] ]
                                                        Html.text "Natural Pair (Bit-Interleaved)"
                                                    ]
                                                ]
                                                Html.span [ prop.className "type-badge"; prop.text "Nat * Nat" ]
                                            ]
                                        ]
                                        Html.p [ prop.className "card-desc"; prop.text "Splits even-indexed and odd-indexed bits into two independent naturals (a, b)." ]
                                        Html.div [
                                            prop.className "pair-editor"
                                            prop.children [
                                                Html.div [
                                                    prop.className "pair-field"
                                                    prop.children [
                                                        Html.span [ prop.text "even a =" ]
                                                        Html.button [ prop.className "btn btn-icon btn-icon-sm"; prop.onClick (fun _ -> updatePair (pairA - 1I) pairB); prop.text "−" ]
                                                        Html.strong [ prop.text (string pairA) ]
                                                        Html.button [ prop.className "btn btn-icon btn-icon-sm"; prop.onClick (fun _ -> updatePair (pairA + 1I) pairB); prop.text "+" ]
                                                    ]
                                                ]
                                                Html.div [
                                                    prop.className "pair-field"
                                                    prop.children [
                                                        Html.span [ prop.text "odd b =" ]
                                                        Html.button [ prop.className "btn btn-icon btn-icon-sm"; prop.onClick (fun _ -> updatePair pairA (pairB - 1I)); prop.text "−" ]
                                                        Html.strong [ prop.text (string pairB) ]
                                                        Html.button [ prop.className "btn btn-icon btn-icon-sm"; prop.onClick (fun _ -> updatePair pairA (pairB + 1I)); prop.text "+" ]
                                                    ]
                                                ]
                                            ]
                                        ]
                                        Html.div [
                                            prop.className "value-display"
                                            prop.text (sprintf "bitUnpair %s = (%s, %s)" (string activeNat) (string pairA) (string pairB))
                                        ]
                                    ]
                                ]

                                // 5. Hereditarily Finite Set (Ackermann)
                                Html.article [
                                    prop.className "world-card"
                                    prop.children [
                                        Html.div [
                                            prop.className "card-head"
                                            prop.children [
                                                Html.div [
                                                    prop.className "card-title"
                                                    prop.children [
                                                        Html.span [ prop.className "accent-dot"; prop.style [ style.backgroundColor "#7c2d12" ] ]
                                                        Html.text "Hereditarily Finite Set"
                                                    ]
                                                ]
                                                Html.span [ prop.className "type-badge"; prop.text "HFSet.T" ]
                                            ]
                                        ]
                                        Html.p [
                                            prop.className "card-desc"
                                            prop.text (sprintf "Ackermann hylomorphism (unordered tree). %d nodes, depth %d." (HFSet.tsize hfsVal) (HFSet.depth hfsVal))
                                        ]
                                        Html.div [ prop.className "viz-box"; prop.children [ renderHFSetSvg activeNat false ] ]
                                        Html.div [ prop.className "value-display"; prop.text (HFSet.format hfsVal) ]
                                    ]
                                ]

                                // 6. Hereditarily Finite Function (Ordered Rose Tree)
                                Html.article [
                                    prop.className "world-card"
                                    prop.children [
                                        Html.div [
                                            prop.className "card-head"
                                            prop.children [
                                                Html.div [
                                                    prop.className "card-title"
                                                    prop.children [
                                                        Html.span [ prop.className "accent-dot"; prop.style [ style.backgroundColor "#15803d" ] ]
                                                        Html.text "Ordered Rose Tree"
                                                    ]
                                                ]
                                                Html.span [ prop.className "type-badge"; prop.text "HFFun.T" ]
                                            ]
                                        ]
                                        Html.p [
                                            prop.className "card-desc"
                                            prop.text (sprintf "Recursively unfolds gap lists; child order (0, 1, …) is significant. %d nodes, depth %d." (HFFun.tsize hffVal) (HFFun.depth hffVal))
                                        ]
                                        Html.div [ prop.className "viz-box"; prop.children [ renderHFFunSvg activeNat false ] ]
                                        Html.div [ prop.className "value-display"; prop.text (HFFun.format hffVal) ]
                                    ]
                                ]

                                // 7. Directed Graph
                                Html.article [
                                    prop.className "world-card"
                                    prop.children [
                                        Html.div [
                                            prop.className "card-head"
                                            prop.children [
                                                Html.div [
                                                    prop.className "card-title"
                                                    prop.children [
                                                        Html.span [ prop.className "accent-dot"; prop.style [ style.backgroundColor "#4338ca" ] ]
                                                        Html.text "Directed Graph"
                                                    ]
                                                ]
                                                Html.span [ prop.className "type-badge"; prop.text "Digraph.T" ]
                                            ]
                                        ]
                                        Html.p [ prop.className "card-desc"; prop.text "Each element of Set<Nat> unpairs into a directed edge (u → v), allowing cycles and self-loops." ]
                                        Html.div [ prop.className "viz-box"; prop.children [ renderDigraphSvg activeNat false ] ]
                                        Html.div [ prop.className "value-display"; prop.text (Digraph.format (Digraph.fromNat activeNat)) ]
                                    ]
                                ]

                                // 8. Directed Acyclic Graph (DAG)
                                Html.article [
                                    prop.className "world-card"
                                    prop.children [
                                        Html.div [
                                            prop.className "card-head"
                                            prop.children [
                                                Html.div [
                                                    prop.className "card-title"
                                                    prop.children [
                                                        Html.span [ prop.className "accent-dot"; prop.style [ style.backgroundColor "#0369a1" ] ]
                                                        Html.text "Directed Acyclic Graph"
                                                    ]
                                                ]
                                                Html.span [ prop.className "type-badge"; prop.text "DAG.T" ]
                                            ]
                                        ]
                                        Html.p [ prop.className "card-desc"; prop.text "Shifts (x, y) to (x, y + x + 1) so every arrow flows strictly left-to-right (u < v): acyclic by construction." ]
                                        Html.div [ prop.className "viz-box"; prop.children [ renderDagSvg activeNat false ] ]
                                        Html.div [ prop.className "value-display"; prop.text (DAG.format (DAG.fromNat activeNat)) ]
                                    ]
                                ]

                                // 9. Hypergraph
                                Html.article [
                                    prop.className "world-card"
                                    prop.children [
                                        Html.div [
                                            prop.className "card-head"
                                            prop.children [
                                                Html.div [
                                                    prop.className "card-title"
                                                    prop.children [
                                                        Html.span [ prop.className "accent-dot"; prop.style [ style.backgroundColor "#9d174d" ] ]
                                                        Html.text "Hypergraph"
                                                    ]
                                                ]
                                                Html.span [ prop.className "type-badge"; prop.text "Hypergraph.T" ]
                                            ]
                                        ]
                                        Html.p [ prop.className "card-desc"; prop.text "Each n ∈ Set<Nat> maps to a non-empty hyperedge natToSet(n + 1), drawn as a colored envelope." ]
                                        Html.div [ prop.className "viz-box"; prop.children [ renderHypergraphSvg activeNat false ] ]
                                        Html.div [ prop.className "value-display"; prop.text (Hypergraph.format (Hypergraph.fromNat activeNat)) ]
                                    ]
                                ]
                            ]
                        ]
                    ]
                ]

                // =============================================================
                // SECTION 2: THE ISOMORPHISM GROUPOID HUB
                // =============================================================
                Html.section [
                    prop.id "groupoid"
                    prop.className "section"
                    prop.children [
                        Html.div [
                            prop.className "section-header"
                            prop.children [
                                Html.div [ prop.className "section-eyebrow"; prop.text "02 · O(n) Encoders, O(n²) Bijections" ]
                                Html.h2 [ prop.text "The Isomorphism Groupoid" ]
                                Html.p [
                                    prop.className "section-desc"
                                    prop.text "Instead of writing 9 × 8 = 72 bespoke converters, Tarau picks a single hub type (Root = Nat list) and defines one Encoder<'a> = Iso<'a, Root> per structure. Because isomorphisms compose and invert, any two worlds connect automatically via withE."
                                ]
                            ]
                        ]

                        Html.div [
                            prop.className "two-col"
                            prop.children [
                                Html.div [
                                    prop.className "panel"
                                    prop.children [
                                        Html.div [
                                            prop.style [ style.fontSize 13; style.color "#78716c"; style.marginBottom 8 ]
                                            prop.text (
                                                if pickSourceNext then
                                                    "Click a node to choose the SOURCE world (orange), or use the selectors on the right."
                                                else
                                                    "Now click a node to choose the TARGET world (blue)."
                                            )
                                        ]
                                        renderGroupoidHub srcWorld dstWorld handleHubClick
                                    ]
                                ]

                                Html.div [
                                    prop.className "panel"
                                    prop.children [
                                        Html.div [
                                            prop.className "workbench-controls"
                                            prop.children [
                                                Html.div [
                                                    prop.className "select-group"
                                                    prop.children [
                                                        Html.label [ prop.text "Source World (A)" ]
                                                        Html.select [
                                                            prop.className "select-input"
                                                            prop.value (worldToKey srcWorld)
                                                            prop.onChange (fun v -> setSrcWorld (worldFromKey v))
                                                            prop.children [
                                                                for w in allWorlds do
                                                                    Html.option [ prop.key (worldToKey w.Id); prop.value (worldToKey w.Id); prop.text w.Name ]
                                                            ]
                                                        ]
                                                    ]
                                                ]
                                                Html.div [
                                                    prop.className "select-group"
                                                    prop.children [
                                                        Html.label [ prop.text "Target World (B)" ]
                                                        Html.select [
                                                            prop.className "select-input"
                                                            prop.value (worldToKey dstWorld)
                                                            prop.onChange (fun v -> setDstWorld (worldFromKey v))
                                                            prop.children [
                                                                for w in allWorlds do
                                                                    Html.option [ prop.key (worldToKey w.Id); prop.value (worldToKey w.Id); prop.text w.Name ]
                                                            ]
                                                        ]
                                                    ]
                                                ]
                                            ]
                                        ]

                                        let srcM = worldMeta srcWorld
                                        let dstM = worldMeta dstWorld
                                        Html.div [
                                            prop.className "route-step"
                                            prop.children [
                                                Html.span [ prop.className "stage-title"; prop.style [ style.color "#c2410c" ]; prop.text (sprintf "1. Start in %s (%s)" srcM.Name srcM.FSharpType) ]
                                                Html.div [ prop.className "preview-mono"; prop.text (formatInWorld srcWorld activeNat) ]
                                            ]
                                        ]
                                        Html.div [ prop.className "route-arrow"; prop.text (sprintf "↓  %s.To" srcM.EncoderExpr) ]
                                        Html.div [
                                            prop.className "route-step"
                                            prop.children [
                                                Html.span [ prop.className "stage-title"; prop.text "2. Pass through Root (Nat list)" ]
                                                Html.div [ prop.className "preview-mono"; prop.text (formatNatList currentList) ]
                                            ]
                                        ]
                                        Html.div [ prop.className "route-arrow"; prop.text (sprintf "↓  %s.From" dstM.EncoderExpr) ]
                                        Html.div [
                                            prop.className "route-step"
                                            prop.children [
                                                Html.span [ prop.className "stage-title"; prop.style [ style.color "#1d4ed8" ]; prop.text (sprintf "3. Arrive in %s (%s)" dstM.Name dstM.FSharpType) ]
                                                Html.div [ prop.className "preview-mono"; prop.text (formatInWorld dstWorld activeNat) ]
                                            ]
                                        ]

                                        Html.div [
                                            prop.style [ style.marginTop 14 ]
                                            prop.children [
                                                fsharpBlock (
                                                        sprintf
                                                            "let converter =\n    iso {\n        yield! %s\n        yield! %s.Invert()\n    }\n// Equivalent: withE %s %s"
                                                            srcM.EncoderExpr
                                                            dstM.EncoderExpr
                                                            srcM.EncoderExpr
                                                            dstM.EncoderExpr
                                                )
                                            ]
                                        ]
                                    ]
                                ]
                            ]
                        ]
                    ]
                ]

                // =============================================================
                // SECTION 3: BORROWING OPERATIONS ACROSS WORLDS
                // =============================================================
                Html.section [
                    prop.id "borrowing"
                    prop.className "section"
                    prop.children [
                        Html.div [
                            prop.className "section-header"
                            prop.children [
                                Html.div [ prop.className "section-eyebrow"; prop.text "03 · Transporting Structure" ]
                                Html.h2 [ prop.text "Borrowing Operations Across Worlds" ]
                                Html.p [
                                    prop.className "section-desc"
                                    prop.text "An isomorphism doesn’t just translate data—it transports entire algebras. Given iso: Iso<'A, 'B> and an operation f on 'A, iso.Borrow f runs f on 'B by converting out (From), computing in the donor world, and converting back (To). Every algebraic law transfers automatically."
                                ]
                            ]
                        ]

                        Html.div [
                            prop.className "panel"
                            prop.children [
                                // Quick surprising combo buttons
                                Html.div [
                                    prop.className "preset-strip"
                                    prop.style [ style.marginBottom 16 ]
                                    prop.children [
                                        Html.span [ prop.className "preset-label"; prop.text "Surprising Combos:" ]
                                        Html.button [
                                            prop.className "chip"
                                            prop.onClick (fun _ ->
                                                setHomeWorld WHFFun; setBorrowOp OpSucc; setOpX 10I)
                                            prop.text "Increment a Rose Tree"
                                        ]
                                        Html.button [
                                            prop.className "chip"
                                            prop.onClick (fun _ ->
                                                setHomeWorld WDigraph; setBorrowOp OpSetUnion; setOpX 10I; setOpY 34I)
                                            prop.text "Union two Digraphs"
                                        ]
                                        Html.button [
                                            prop.className "chip"
                                            prop.onClick (fun _ ->
                                                setHomeWorld WNat; setBorrowOp OpListAppend; setOpX 5I; setOpY 6I)
                                            prop.text "List-append two Numbers!"
                                        ]
                                        Html.button [
                                            prop.className "chip"
                                            prop.onClick (fun _ ->
                                                setHomeWorld WHFSet; setBorrowOp OpListRev; setOpX 42I)
                                            prop.text "Reverse an HFSet"
                                        ]
                                        Html.button [
                                            prop.className "chip"
                                            prop.onClick (fun _ ->
                                                setHomeWorld WDAG; setBorrowOp OpSetSymDiff; setOpX 26I; setOpY 42I)
                                            prop.text "XOR two DAGs"
                                        ]
                                    ]
                                ]

                                Html.div [
                                    prop.className "workbench-controls"
                                    prop.children [
                                        Html.div [
                                            prop.className "select-group"
                                            prop.children [
                                                Html.label [ prop.text "Home World (Target)" ]
                                                Html.select [
                                                    prop.className "select-input"
                                                    prop.value (worldToKey homeWorld)
                                                    prop.onChange (fun v -> setHomeWorld (worldFromKey v))
                                                    prop.children [
                                                        for w in allWorlds do
                                                            Html.option [ prop.key (worldToKey w.Id); prop.value (worldToKey w.Id); prop.text w.Name ]
                                                    ]
                                                ]
                                            ]
                                        ]
                                        Html.div [
                                            prop.className "select-group"
                                            prop.children [
                                                Html.label [ prop.text "Borrowed Operation" ]
                                                Html.select [
                                                    prop.className "select-input"
                                                    prop.value (opToKey borrowOp)
                                                    prop.onChange (fun v -> setBorrowOp (opFromKey v))
                                                    prop.children [
                                                        for op in allBorrowOps do
                                                            let d = worldMeta op.DonorWorld
                                                            Html.option [
                                                                prop.key (opToKey op.Id)
                                                                prop.value (opToKey op.Id)
                                                                prop.text (sprintf "%s  (from %s)" op.Name d.ShortName)
                                                            ]
                                                    ]
                                                ]
                                            ]
                                        ]
                                        Html.div [
                                            prop.className "select-group"
                                            prop.children [
                                                Html.label [ prop.text "Input x (Nat id)" ]
                                                Html.div [
                                                    prop.className "num-stepper"
                                                    prop.children [
                                                        Html.button [ prop.className "btn btn-icon btn-icon-sm"; prop.onClick (fun _ -> setOpX (max 0I (opX - 1I))); prop.text "−" ]
                                                        Html.input [
                                                            prop.className "num-input num-input-sm"
                                                            prop.value (string opX)
                                                            prop.onChange (fun v ->
                                                                match safeParseNat v with
                                                                | Some p -> setOpX p
                                                                | None -> ())
                                                        ]
                                                        Html.button [ prop.className "btn btn-icon btn-icon-sm"; prop.onClick (fun _ -> setOpX (min 10000I (opX + 1I))); prop.text "+" ]
                                                    ]
                                                ]
                                            ]
                                        ]
                                        if opMeta.IsBinary then
                                            Html.div [
                                                prop.className "select-group"
                                                prop.children [
                                                    Html.label [ prop.text "Input y (Nat id)" ]
                                                    Html.div [
                                                        prop.className "num-stepper"
                                                        prop.children [
                                                            Html.button [ prop.className "btn btn-icon btn-icon-sm"; prop.onClick (fun _ -> setOpY (max 0I (opY - 1I))); prop.text "−" ]
                                                            Html.input [
                                                                prop.className "num-input num-input-sm"
                                                                prop.value (string opY)
                                                                prop.onChange (fun v ->
                                                                    match safeParseNat v with
                                                                    | Some p -> setOpY p
                                                                    | None -> ())
                                                            ]
                                                            Html.button [ prop.className "btn btn-icon btn-icon-sm"; prop.onClick (fun _ -> setOpY (min 10000I (opY + 1I))); prop.text "+" ]
                                                        ]
                                                    ]
                                                ]
                                            ]
                                    ]
                                ]

                                // 3-stage transport pipeline
                                Html.div [
                                    prop.className "pipeline-grid"
                                    prop.children [
                                        // Stage 1: Home inputs
                                        Html.div [
                                            prop.className "pipeline-stage"
                                            prop.children [
                                                Html.div [ prop.className "stage-title"; prop.text (sprintf "1. Home: %s" homeMeta.Name) ]
                                                Html.div [
                                                    prop.children [
                                                        Html.div [ prop.style [ style.fontSize 12; style.color "#78716c"; style.marginBottom 4 ]; prop.text (sprintf "x  (n = %s)" (string opX)) ]
                                                        renderWorldPreview homeWorld opX
                                                    ]
                                                ]
                                                if opMeta.IsBinary then
                                                    Html.div [
                                                        prop.children [
                                                            Html.div [ prop.style [ style.fontSize 12; style.color "#78716c"; style.marginBottom 4 ]; prop.text (sprintf "y  (n = %s)" (string opY)) ]
                                                            renderWorldPreview homeWorld opY
                                                        ]
                                                    ]
                                            ]
                                        ]

                                        // Arrow 1: From
                                        Html.div [
                                            prop.className "pipeline-arrow"
                                            prop.children [
                                                Html.span [ prop.text "iso.From" ]
                                                Html.span [ prop.style [ style.fontSize 18 ]; prop.text "→" ]
                                            ]
                                        ]

                                        // Stage 2: Donor World
                                        Html.div [
                                            prop.className "pipeline-stage pipeline-stage-donor"
                                            prop.children [
                                                Html.div [ prop.className "stage-title"; prop.style [ style.color "#1d4ed8" ]; prop.text (sprintf "2. Donor World: %s" donorMeta.Name) ]
                                                Html.div [
                                                    prop.className "preview-text-box"
                                                    prop.children [
                                                        match donorYOpt with
                                                        | Some donorYStr ->
                                                            Html.div [ prop.className "preview-mono"; prop.text (sprintf "%s  %s  %s" donorXStr opMeta.Symbol donorYStr) ]
                                                        | None ->
                                                            Html.div [ prop.className "preview-mono"; prop.text (sprintf "%s (%s)" opMeta.Symbol donorXStr) ]
                                                        Html.div [ prop.style [ style.margin (8, 0); style.color "#1d4ed8"; style.fontFamily "JetBrains Mono, monospace"; style.fontSize 13 ]; prop.text "↓ evaluate in donor" ]
                                                        Html.div [ prop.className "preview-mono"; prop.style [ style.color "#1d4ed8" ]; prop.text donorResStr ]
                                                    ]
                                                ]
                                                Html.p [
                                                    prop.style [ style.fontSize 13; style.color "#1e3a8a"; style.margin 0 ]
                                                    prop.text opMeta.Explanation
                                                ]
                                            ]
                                        ]

                                        // Arrow 2: To
                                        Html.div [
                                            prop.className "pipeline-arrow"
                                            prop.children [
                                                Html.span [ prop.text "iso.To" ]
                                                Html.span [ prop.style [ style.fontSize 18 ]; prop.text "→" ]
                                            ]
                                        ]

                                        // Stage 3: Home Result
                                        Html.div [
                                            prop.className "pipeline-stage pipeline-stage-result"
                                            prop.children [
                                                Html.div [ prop.className "stage-title"; prop.style [ style.color "#c2410c" ]; prop.text (sprintf "3. Result in %s (n = %s)" homeMeta.ShortName (string borrowedResNat)) ]
                                                renderWorldPreview homeWorld borrowedResNat
                                                Html.div [
                                                    prop.className "value-display"
                                                    prop.style [ style.fontSize 12 ]
                                                    prop.text (formatInWorld homeWorld borrowedResNat)
                                                ]
                                                if borrowedResNat <> activeNat then
                                                    Html.button [
                                                        prop.className "btn"
                                                        prop.onClick (fun _ -> updateNat borrowedResNat)
                                                        prop.text (sprintf "Inspect n = %s in Shapeshifter ↑" (string borrowedResNat))
                                                    ]
                                            ]
                                        ]
                                    ]
                                ]

                                Html.div [
                                    prop.className "law-banner"
                                    prop.children [
                                        Html.div [
                                            prop.children [
                                                Html.strong [ prop.text "F# one-liner: " ]
                                                Html.code [ prop.className "borrowed-code"; prop.innerHtml (highlightFSharp borrowFSharpExpr) ]
                                            ]
                                        ]
                                        Html.div [
                                            prop.children [
                                                Html.strong [ prop.text "Transferred algebraic property: " ]
                                                Html.span [ prop.text opMeta.AlgebraicNote ]
                                            ]
                                        ]
                                    ]
                                ]
                            ]
                        ]
                    ]
                ]

                // =============================================================
                // SECTION 4: HYLOMORPHISMS (UNRANK & RANK TRACE)
                // =============================================================
                Html.section [
                    prop.id "hylomorphisms"
                    prop.className "section"
                    prop.children [
                        Html.div [
                            prop.className "section-header"
                            prop.children [
                                Html.div [ prop.className "section-eyebrow"; prop.text "04 · Recursive Bijections" ]
                                Html.h2 [ prop.text "How Hylomorphisms Turn Numbers into Trees" ]
                                Html.p [
                                    prop.className "section-desc"
                                    prop.text "A single base bijection f: Nat ↔ F<Nat> lifts recursively into a bijection between Nat and the fixed-point tree Fix F. Unfolding (unrank) is an anamorphism; folding back (rank) is a catamorphism. Watch both unfold for your active number:"
                                ]
                            ]
                        ]

                        Html.div [
                            prop.className "hylo-grid"
                            prop.children [
                                // HFSet trace
                                Html.div [
                                    prop.className "panel"
                                    prop.children [
                                        Html.div [
                                            prop.className "card-head"
                                            prop.children [
                                                Html.div [ prop.className "card-title"; prop.text (sprintf "Ackermann Unfold: hylo nat_set (%s)" (string activeNat)) ]
                                                Html.span [ prop.className "type-badge"; prop.text "HFSet" ]
                                            ]
                                        ]
                                        Html.p [ prop.className "card-desc"; prop.text "Each natural expands into its set of 1-bit exponents until every leaf hits 0 = ∅." ]
                                        Html.div [
                                            prop.className "trace-list"
                                            prop.children [
                                                for step in traceHfsUnfold activeNat do
                                                    Html.div [
                                                        prop.key (sprintf "hfs-%d" step.Depth)
                                                        prop.className "trace-item"
                                                        prop.children [
                                                            Html.div [ prop.className "trace-label"; prop.text step.Label ]
                                                            Html.div [ prop.className "trace-expr"; prop.text step.Expression ]
                                                        ]
                                                    ]
                                            ]
                                        ]
                                    ]
                                ]

                                // HFFun trace
                                Html.div [
                                    prop.className "panel"
                                    prop.children [
                                        Html.div [
                                            prop.className "card-head"
                                            prop.children [
                                                Html.div [ prop.className "card-title"; prop.text (sprintf "Gap-List Unfold: hylo nat (%s)" (string activeNat)) ]
                                                Html.span [ prop.className "type-badge"; prop.text "HFFun" ]
                                            ]
                                        ]
                                        Html.p [ prop.className "card-desc"; prop.text "Each natural expands into its ordered gap list until every leaf hits 0 = []. Notice how much shallower and ordered it is!" ]
                                        Html.div [
                                            prop.className "trace-list"
                                            prop.children [
                                                for step in traceHffUnfold activeNat do
                                                    Html.div [
                                                        prop.key (sprintf "hff-%d" step.Depth)
                                                        prop.className "trace-item"
                                                        prop.children [
                                                            Html.div [ prop.className "trace-label"; prop.text step.Label ]
                                                            Html.div [ prop.className "trace-expr"; prop.text step.Expression ]
                                                        ]
                                                    ]
                                            ]
                                        ]
                                    ]
                                ]
                            ]
                        ]
                    ]
                ]

                // =============================================================
                // SECTION 5: EXECUTABLE LAW VERIFIER
                // =============================================================
                Html.section [
                    prop.id "laws"
                    prop.className "section"
                    prop.children [
                        Html.div [
                            prop.className "section-header"
                            prop.children [
                                Html.div [ prop.className "section-eyebrow"; prop.text "05 · Executable Laws" ]
                                Html.h2 [ prop.text "Live Bijection & Algebraic Law Checker" ]
                                Html.p [
                                    prop.className "section-desc"
                                    prop.text "F#’s type system lets us package To and From in Iso<'A, 'B>, but checking the inverse laws requires testing (or a proof assistant like Lean). Run the live verifier below directly in your browser against the compiled F# encoders:"
                                ]
                            ]
                        ]

                        Html.div [
                            prop.className "panel"
                            prop.children [
                                Html.div [
                                    prop.className "control-row"
                                    prop.children [
                                        Html.div [
                                            prop.style [ style.display.flex; style.alignItems.center; style.gap 12; style.flexWrap.wrap ]
                                            prop.children [
                                                Html.button [
                                                    prop.className "btn btn-primary"
                                                    prop.onClick (fun _ -> setLawResults (Some (runLawSuite lawLimit)))
                                                    prop.text (sprintf "Run All Law Checks (n ∈ 0..%d)" lawLimit)
                                                ]
                                                for lim in [ 63; 255; 500 ] do
                                                    Html.button [
                                                        prop.key (sprintf "lim-%d" lim)
                                                        prop.className (if lawLimit = lim then "chip chip-active" else "chip")
                                                        prop.onClick (fun _ ->
                                                            setLawLimit lim
                                                            if lawResults.IsSome then setLawResults (Some (runLawSuite lim)))
                                                        prop.text (sprintf "0..%d" lim)
                                                    ]
                                            ]
                                        ]
                                        match lawResults with
                                        | Some rs ->
                                            let passedCount = rs |> List.filter (fun r -> r.Passed) |> List.length
                                            Html.span [
                                                prop.className (if passedCount = rs.Length then "status-pass" else "status-fail")
                                                prop.text (sprintf "%d / %d laws passed" passedCount rs.Length)
                                            ]
                                        | None ->
                                            Html.span [
                                                prop.style [ style.fontSize 13; style.color "#78716c" ]
                                                prop.text "Click to verify round-trips, DAG acyclicity, and transferred algebraic laws."
                                            ]
                                    ]
                                ]

                                match lawResults with
                                | None -> Html.none
                                | Some results ->
                                    Html.table [
                                        prop.className "law-table"
                                        prop.children [
                                            Html.thead [
                                                Html.tr [
                                                    Html.th [ prop.text "Status" ]
                                                    Html.th [ prop.text "Property" ]
                                                    Html.th [ prop.text "Category" ]
                                                    Html.th [ prop.text "Evidence" ]
                                                ]
                                            ]
                                            Html.tbody [
                                                for r in results do
                                                    Html.tr [
                                                        prop.key r.Name
                                                        prop.children [
                                                            Html.td [
                                                                Html.span [
                                                                    prop.className (if r.Passed then "status-pass" else "status-fail")
                                                                    prop.text (if r.Passed then "PASS" else "FAIL")
                                                                ]
                                                            ]
                                                            Html.td [ Html.strong [ prop.text r.Name ] ]
                                                            Html.td [ Html.span [ prop.className "type-badge"; prop.text r.Category ] ]
                                                            Html.td [ prop.text r.Detail ]
                                                        ]
                                                    ]
                                            ]
                                        ]
                                    ]
                            ]
                        ]
                    ]
                ]

                // =============================================================
                // SECTION 6: F# IMPLEMENTATION
                // =============================================================
                Html.section [
                    prop.id "code"
                    prop.className "section"
                    prop.children [
                        Html.div [
                            prop.className "section-header"
                            prop.children [
                                Html.div [ prop.className "section-eyebrow"; prop.text "06 · Under the Hood" ]
                                Html.h2 [ prop.text "The F# Implementation (Compiled via Fable)" ]
                                Html.p [
                                    prop.className "section-desc"
                                    prop.text "Every diagram, conversion, and borrowed operation on this page runs directly from this F# code, compiled to static JavaScript with Fable."
                                ]
                            ]
                        ]

                        Html.div [
                            prop.className "panel"
                            prop.children [
                                Html.div [
                                    prop.className "tabs"
                                    prop.children [
                                        for (tab, label) in
                                            [ (TabCore, "Iso<'A,'B> & IsoBuilder")
                                              (TabBase, "Root Hub & Base Encoders")
                                              (TabHylo, "HFSet & HFFun Hylos")
                                              (TabGraphs, "Pairing, Digraph, DAG, Hypergraph") ] do
                                            Html.button [
                                                prop.key label
                                                prop.className (if codeTab = tab then "tab-btn tab-btn-active" else "tab-btn")
                                                prop.onClick (fun _ -> setCodeTab tab)
                                                prop.text label
                                            ]
                                    ]
                                ]
                                fsharpBlock (codeSnippet codeTab)
                            ]
                        ]
                    ]
                ]

                // =============================================================
                // FOOTER & TRIBUTE
                // =============================================================
                Html.footer [
                    prop.className "footer"
                    prop.children [
                        Html.div [
                            prop.className "citation-box"
                            prop.children [
                                Html.strong [ prop.text "Reference & Tribute: " ]
                                Html.text "Paul Tarau (2010). "
                                Html.em [ prop.text "“Everything Is Everything” Revisited: Shapeshifting Data Types with Isomorphisms and Hylomorphisms. " ]
                                Html.text "Complex Systems, Volume 18, Issue 4, pp. 475–493. Paul Tarau’s playful, crystalline work on bijective data encodings, logic programming, and combinatorial generation continues to inspire."
                            ]
                        ]
                        Html.div [
                            prop.style [ style.fontSize 13; style.color "#78716c" ]
                            prop.text "Built in F# with Fable, Feliz, and Vite · Compiled to a 100% static client-side bundle."
                        ]
                    ]
                ]
            ]
        ]
    ]
