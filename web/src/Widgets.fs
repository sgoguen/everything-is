module EverythingIs.Widgets

// Small interactive pieces embedded in the article prose.
// The article marks where each goes with <!-- widget: name -->.

open Feliz
open EverythingIs.Iso

let private width = 8
let private maxValue = (1 <<< width) - 1

let private formatSet (s: Set<Nat>) =
    if Set.isEmpty s then "{ }"
    else s |> Seq.map string |> String.concat ", " |> sprintf "{%s}"

let private clamp (n: int) = max 0 (min maxValue n)

let private positions = [ width - 1 .. -1 .. 0 ]

let private bitOf (n: int) (position: int) = (n >>> position) &&& 1 = 1

let private numberInput (label: string) (value: int) (onChange: int -> unit) =
    Html.label [
        prop.className "widget-number"
        prop.children [
            Html.span [ prop.text label ]
            Html.input [
                prop.type' "number"
                prop.min 0
                prop.max maxValue
                prop.value value
                prop.onChange (fun (text: string) ->
                    match System.Int32.TryParse text with
                    | true, v -> onChange (clamp v)
                    | _ -> ())
            ]
        ]
    ]

/// One row of bit cells. If onToggle is given, cells are clickable.
let private bitRow (label: string) (n: int) (highlight: string) (onToggle: (int -> unit) option) =
    Html.div [
        prop.className "bit-row"
        prop.children [
            Html.span [ prop.className "bit-row-label"; prop.text label ]
            for p in positions do
                let on = bitOf n p
                let cls = "bit-cell" + (if on then " on " + highlight else "")
                match onToggle with
                | Some toggle ->
                    Html.button [
                        prop.className (cls + " clickable")
                        prop.title (sprintf "Position %d (worth %d)" p (1 <<< p))
                        prop.onClick (fun _ -> toggle p)
                        prop.text (if on then "1" else "0")
                    ]
                | None -> Html.span [ prop.className cls; prop.text (if on then "1" else "0") ]
            Html.span [ prop.className "bit-row-set"; prop.text (formatSet (NatToSet.natToSet (bigint n))) ]
        ]
    ]

let private positionHeader () =
    Html.div [
        prop.className "bit-row bit-header"
        prop.children [
            Html.span [ prop.className "bit-row-label"; prop.text "position" ]
            for p in positions do
                Html.span [ prop.className "bit-cell header"; prop.text (string p) ]
            Html.span [ prop.className "bit-row-set header"; prop.text "as a set" ]
        ]
    ]

[<ReactComponent>]
let BitsAsSet () =
    let (n, setN) = React.useState 42
    let set = NatToSet.natToSet (bigint n)
    let sum =
        if Set.isEmpty set then "nothing, so 0"
        else
            set
            |> Seq.rev
            |> Seq.map (fun p -> string (1 <<< int p))
            |> String.concat " + "
            |> fun s -> sprintf "%s = %d" s n
    Html.figure [
        prop.className "widget"
        prop.children [
            numberInput "Number" n setN
            Html.div [
                prop.className "wbit-grid"
                prop.children [
                    positionHeader ()
                    bitRow "bits" n "accent" (Some(fun p -> setN (n ^^^ (1 <<< p))))
                ]
            ]
            Html.figcaption [
                Html.div [
                    Html.strong (string n)
                    Html.text " becomes the set "
                    Html.strong (formatSet set)
                ]
                Html.div [ prop.className "widget-muted"; prop.text ("Back again: " + sum) ]
                Html.div [ prop.className "widget-muted"; prop.text "Type a number from 0 to 255, or click a bit to flip it." ]
            ]
        ]
    ]

[<ReactComponent>]
let UnionOfNumbers () =
    let (a, setA) = React.useState 42
    let (b, setB) = React.useState 12
    let (useUnion, setUseUnion) = React.useState true
    let natSet = NatToSet.nat_set
    let op = if useUnion then Set.union else Set.intersect
    let result = int (natSet.Lend2 op (bigint a) (bigint b))
    let opName = if useUnion then "union" else "intersection"
    let symbol = if useUnion then "∪" else "∩"
    Html.figure [
        prop.className "widget"
        prop.children [
            Html.div [
                prop.className "widget-controls"
                prop.children [
                    numberInput "a" a setA
                    numberInput "b" b setB
                    Html.div [
                        prop.className "widget-toggle"
                        prop.children [
                            Html.button [
                                prop.className (if useUnion then "active" else "")
                                prop.onClick (fun _ -> setUseUnion true)
                                prop.text "union ∪"
                            ]
                            Html.button [
                                prop.className (if useUnion then "" else "active")
                                prop.onClick (fun _ -> setUseUnion false)
                                prop.text "intersection ∩"
                            ]
                        ]
                    ]
                ]
            ]
            Html.div [
                prop.className "wbit-grid"
                prop.children [
                    positionHeader ()
                    bitRow (string a) a "cobalt" None
                    bitRow (string b) b "teal" None
                    Html.hr []
                    bitRow (string result) result "accent" None
                ]
            ]
            Html.figcaption [
                Html.div [
                    Html.text (sprintf "%s %s %s = %s, so the %s of " (formatSet (NatToSet.natToSet (bigint a))) symbol (formatSet (NatToSet.natToSet (bigint b))) (formatSet (NatToSet.natToSet (bigint result))) opName)
                    Html.strong (string a)
                    Html.text " and "
                    Html.strong (string b)
                    Html.text " is "
                    Html.strong (string result)
                    Html.text "."
                ]
                Html.div [ prop.className "widget-muted"; prop.text (sprintf "For comparison, %d + %d = %d." a b (a + b)) ]
                Html.div [ prop.className "widget-muted"; prop.text "Each row is one number in binary (0 to 255). The bottom row is the answer." ]
            ]
        ]
    ]

let render (name: string) : ReactElement =
    match name with
    | "bits" -> BitsAsSet()
    | "union" -> UnionOfNumbers()
    | other -> Html.div [ prop.className "widget widget-missing"; prop.text (sprintf "Unknown widget: %s" other) ]
