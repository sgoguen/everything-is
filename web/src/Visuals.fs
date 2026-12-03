module EverythingIs.Visuals

open System
open Feliz
open EverythingIs.Iso

// Small Feliz 3 SVG attribute helpers
let private svgFontMono = svg.custom ("fontFamily", "JetBrains Mono, monospace")
let private svgFontWeight (w: int) = svg.custom ("fontWeight", w)
let private svgRefX (v: int) = svg.custom ("refX", v)
let private svgRefY (v: int) = svg.custom ("refY", v)
let private svgOrient (v: string) = svg.custom ("orient", v)

// =============================================================================
// Generic Tidy Tree Layout for HFSet & HFFun
// =============================================================================

type private VisualTree =
    { Label: string
      SubLabel: string
      Children: VisualTree list }

type private LayoutNode =
    { X: float
      Y: float
      Label: string
      SubLabel: string
      IsLeaf: bool
      Children: (int * LayoutNode) list }

let rec private countLeaves (t: VisualTree) : float =
    match t.Children with
    | [] -> 1.0
    | cs -> cs |> List.sumBy countLeaves

let rec private treeDepth (t: VisualTree) : int =
    match t.Children with
    | [] -> 0
    | cs -> 1 + (cs |> List.map treeDepth |> List.max)

let private layoutTree (width: float) (height: float) (root: VisualTree) : LayoutNode =
    let padX = 24.0
    let padY = 26.0
    let usableW = max 40.0 (width - 2.0 * padX)
    let depth = max 1 (treeDepth root)
    let levelH = (height - 2.0 * padY) / float depth

    let rec place (left: float) (span: float) (d: int) (t: VisualTree) : LayoutNode =
        let y = if treeDepth root = 0 then height / 2.0 else padY + float d * levelH
        match t.Children with
        | [] ->
            { X = left + span / 2.0
              Y = y
              Label = t.Label
              SubLabel = t.SubLabel
              IsLeaf = true
              Children = [] }
        | cs ->
            let totalLeaves = cs |> List.sumBy countLeaves
            let mutable cursor = left
            let placedChildren =
                cs
                |> List.mapi (fun idx c ->
                    let cLeaves = countLeaves c
                    let cSpan = span * (cLeaves / totalLeaves)
                    let node = place cursor cSpan (d + 1) c
                    cursor <- cursor + cSpan
                    (idx, node))
            let firstX = (snd placedChildren.Head).X
            let lastX = (snd (List.last placedChildren)).X
            let cx = (firstX + lastX) / 2.0
            { X = cx
              Y = y
              Label = t.Label
              SubLabel = t.SubLabel
              IsLeaf = false
              Children = placedChildren }

    place padX usableW 0 root

let private renderTreeSvg
    (width: float)
    (height: float)
    (accent: string)
    (leafFill: string)
    (showOrderBadges: bool)
    (tree: VisualTree) =
    let laidOut = layoutTree width height tree

    let edges = ResizeArray<ReactElement>()
    let nodes = ResizeArray<ReactElement>()
    let mutable keyCounter = 0

    let rec collect (node: LayoutNode) =
        for (idx, child) in node.Children do
            keyCounter <- keyCounter + 1
            let midY = (node.Y + child.Y) / 2.0
            let d =
                sprintf
                    "M %.1f %.1f C %.1f %.1f, %.1f %.1f, %.1f %.1f"
                    node.X node.Y node.X midY child.X midY child.X child.Y
            edges.Add(
                Svg.path [
                    svg.key (sprintf "e-%d" keyCounter)
                    svg.d d
                    svg.fill "none"
                    svg.stroke accent
                    svg.strokeOpacity 0.45
                    svg.strokeWidth 1.75
                ]
            )
            if showOrderBadges && node.Children.Length > 1 then
                let bx = node.X * 0.35 + child.X * 0.65
                let by = node.Y * 0.35 + child.Y * 0.65
                edges.Add(
                    Svg.text [
                        svg.key (sprintf "b-%d" keyCounter)
                        svg.x (bx + 4.0)
                        svg.y (by - 2.0)
                        svg.fontSize 9
                        svg.fill accent
                        svgFontMono
                        svg.text (string idx)
                    ]
                )
            collect child

        keyCounter <- keyCounter + 1
        let r = if node.IsLeaf then 6.0 else 7.5
        nodes.Add(
            Svg.g [
                svg.key (sprintf "n-%d" keyCounter)
                svg.children [
                    Svg.circle [
                        svg.cx node.X
                        svg.cy node.Y
                        svg.r r
                        svg.fill (if node.IsLeaf then leafFill else accent)
                        svg.stroke "#ffffff"
                        svg.strokeWidth 1.8
                    ]
                    if node.SubLabel <> "" then
                        Svg.title [ svg.text node.SubLabel ]
                    if node.Label <> "" then
                        Svg.text [
                            svg.x node.X
                            svg.y (node.Y + (if node.IsLeaf then 16.0 else -11.0))
                            svg.textAnchor.middle
                            svg.fontSize 9.5
                            svg.fill "#57534e"
                            svgFontMono
                            svg.text node.Label
                        ]
                ]
            ]
        )

    collect laidOut

    Svg.svg [
        svg.viewBox (0, 0, int width, int height)
        svg.className "viz-svg"
        svg.children [
            yield! edges
            yield! nodes
        ]
    ]

// =============================================================================
// HFSet Tree Renderer
// =============================================================================

let rec private hfsToVisual (t: HFSet.T) : VisualTree =
    let (HFSet.H ts) = t
    let n = HFSet.ackermann t
    let children =
        ts
        |> Set.toList
        |> List.sortBy HFSet.ackermann
        |> List.map hfsToVisual
    { Label = if children.IsEmpty then "∅" else string n
      SubLabel = sprintf "Ackermann = %s  |  %s" (string n) (HFSet.format t)
      Children = children }

let renderHFSetSvg (n: Nat) (compact: bool) : ReactElement =
    let tree = HFSet.inverseAckermann (clampNat n)
    let sz = HFSet.tsize tree
    if sz > 120 then
        Html.div [
            prop.className "viz-overflow"
            prop.text (sprintf "Tree has %d nodes — try a smaller value to inspect every leaf." sz)
        ]
    else
        let w = if compact then 240.0 else 320.0
        let h = if compact then 130.0 else 175.0
        renderTreeSvg w h "#c2410c" "#fed7aa" false (hfsToVisual tree)

// =============================================================================
// HFFun Ordered Rose Tree Renderer
// =============================================================================

let rec private hffToVisual (t: HFFun.T) : VisualTree =
    let (HFFun.H ts) = t
    let n = HFFun.toNat t
    { Label = if ts.IsEmpty then "[]" else string n
      SubLabel = sprintf "Nat = %s  |  %s" (string n) (HFFun.format t)
      Children = ts |> List.map hffToVisual }

let renderHFFunSvg (n: Nat) (compact: bool) : ReactElement =
    let tree = HFFun.toTree (clampNat n)
    let sz = HFFun.tsize tree
    if sz > 120 then
        Html.div [
            prop.className "viz-overflow"
            prop.text (sprintf "Ordered tree has %d nodes — try a smaller value to inspect every branch." sz)
        ]
    else
        let w = if compact then 240.0 else 320.0
        let h = if compact then 130.0 else 175.0
        renderTreeSvg w h "#15803d" "#bbf7d0" true (hffToVisual tree)

// =============================================================================
// Digraph SVG Renderer (with curved bidirectional edges & self-loops)
// =============================================================================

let renderDigraphSvg (n: Nat) (compact: bool) : ReactElement =
    let edges = Digraph.fromNat (clampNat n)
    let w = if compact then 240.0 else 320.0
    let h = if compact then 135.0 else 180.0
    if Set.isEmpty edges then
        Svg.svg [
            svg.viewBox (0, 0, int w, int h)
            svg.className "viz-svg"
            svg.children [
                Svg.text [
                    svg.x (w / 2.0)
                    svg.y (h / 2.0 + 4.0)
                    svg.textAnchor.middle
                    svg.fontSize 12
                    svg.fill "#a8a29e"
                    svgFontMono
                    svg.text "∅  (no edges)"
                ]
            ]
        ]
    else
        let vertices =
            edges
            |> Seq.collect (fun (u, v) -> [ u; v ])
            |> Set.ofSeq
            |> Set.toList
        let count = vertices.Length
        let cx, cy = w / 2.0, h / 2.0
        let radius = if count = 1 then 0.0 else min (w * 0.34) (h * 0.34)
        let nodeR = if compact then 11.0 else 13.0

        let posMap =
            vertices
            |> List.mapi (fun i v ->
                let angle = -Math.PI / 2.0 + (2.0 * Math.PI * float i / float count)
                let x = if count = 1 then cx else cx + radius * cos angle
                let y = if count = 1 then cy + 10.0 else cy + radius * sin angle
                (v, (x, y, angle)))
            |> Map.ofList

        let markerId = if compact then "arrow-digraph-sm" else "arrow-digraph"

        Svg.svg [
            svg.viewBox (0, 0, int w, int h)
            svg.className "viz-svg"
            svg.children [
                Svg.defs [
                    Svg.marker [
                        svg.id markerId
                        svg.viewBox (0, 0, 10, 10)
                        svgRefX 8
                        svgRefY 5
                        svg.markerWidth 6
                        svg.markerHeight 6
                        svgOrient "auto-start-reverse"
                        svg.children [
                            Svg.path [
                                svg.d "M 0 1 L 10 5 L 0 9 z"
                                svg.fill "#4338ca"
                            ]
                        ]
                    ]
                ]
                for (u, v) in edges do
                    let (ux, uy, uAng) = posMap.[u]
                    let (vx, vy, _) = posMap.[v]
                    if u = v then
                        let loopAng = if count = 1 then -Math.PI / 2.0 else uAng
                        let dx = cos loopAng
                        let dy = sin loopAng
                        let px = -dy
                        let py = dx
                        let sx = ux + dx * nodeR + px * 4.0
                        let sy = uy + dy * nodeR + py * 4.0
                        let ex = ux + dx * (nodeR + 2.0) - px * 4.0
                        let ey = uy + dy * (nodeR + 2.0) - py * 4.0
                        let c1x = ux + dx * (nodeR + 30.0) + px * 20.0
                        let c1y = uy + dy * (nodeR + 30.0) + py * 20.0
                        let c2x = ux + dx * (nodeR + 30.0) - px * 20.0
                        let c2y = uy + dy * (nodeR + 30.0) - py * 20.0
                        Svg.path [
                            svg.key (sprintf "self-%s" (string u))
                            svg.d (sprintf "M %.1f %.1f C %.1f %.1f, %.1f %.1f, %.1f %.1f" sx sy c1x c1y c2x c2y ex ey)
                            svg.fill "none"
                            svg.stroke "#4338ca"
                            svg.strokeWidth 1.75
                            svg.custom ("markerEnd", sprintf "url(#%s)" markerId)
                        ]
                    else
                        let dx = vx - ux
                        let dy = vy - uy
                        let dist = max 1.0 (sqrt (dx * dx + dy * dy))
                        let nx = -dy / dist
                        let ny = dx / dist
                        let hasReverse = Set.contains (v, u) edges
                        let curve = if hasReverse then 18.0 else 8.0
                        let mx = (ux + vx) / 2.0 + nx * curve
                        let my = (uy + vy) / 2.0 + ny * curve
                        let sdx = mx - ux
                        let sdy = my - uy
                        let sLen = max 1.0 (sqrt (sdx * sdx + sdy * sdy))
                        let sx = ux + (sdx / sLen) * nodeR
                        let sy = uy + (sdy / sLen) * nodeR
                        let edx = vx - mx
                        let edy = vy - my
                        let eLen = max 1.0 (sqrt (edx * edx + edy * edy))
                        let ex = vx - (edx / eLen) * (nodeR + 2.5)
                        let ey = vy - (edy / eLen) * (nodeR + 2.5)
                        Svg.path [
                            svg.key (sprintf "edge-%s-%s" (string u) (string v))
                            svg.d (sprintf "M %.1f %.1f Q %.1f %.1f %.1f %.1f" sx sy mx my ex ey)
                            svg.fill "none"
                            svg.stroke "#4338ca"
                            svg.strokeWidth 1.75
                            svg.strokeOpacity 0.8
                            svg.custom ("markerEnd", sprintf "url(#%s)" markerId)
                        ]
                for v in vertices do
                    let (vx, vy, _) = posMap.[v]
                    Svg.g [
                        svg.key (sprintf "v-%s" (string v))
                        svg.children [
                            Svg.circle [
                                svg.cx vx
                                svg.cy vy
                                svg.r nodeR
                                svg.fill "#eef2ff"
                                svg.stroke "#4338ca"
                                svg.strokeWidth 1.8
                            ]
                            Svg.text [
                                svg.x vx
                                svg.y (vy + 4.0)
                                svg.textAnchor.middle
                                svg.fontSize (if compact then 10 else 11)
                                svgFontWeight 600
                                svg.fill "#312e81"
                                svgFontMono
                                svg.text (string v)
                            ]
                        ]
                    ]
            ]
        ]

// =============================================================================
// DAG SVG Renderer (Strict Left-to-Right Topological Arc Diagram)
// =============================================================================

let renderDagSvg (n: Nat) (compact: bool) : ReactElement =
    let edges = DAG.fromNat (clampNat n)
    let w = if compact then 240.0 else 320.0
    let h = if compact then 135.0 else 180.0
    if Set.isEmpty edges then
        Svg.svg [
            svg.viewBox (0, 0, int w, int h)
            svg.className "viz-svg"
            svg.children [
                Svg.text [
                    svg.x (w / 2.0)
                    svg.y (h / 2.0 + 4.0)
                    svg.textAnchor.middle
                    svg.fontSize 12
                    svg.fill "#a8a29e"
                    svgFontMono
                    svg.text "∅  (empty DAG)"
                ]
            ]
        ]
    else
        let vertices =
            edges
            |> Seq.collect (fun (u, v) -> [ u; v ])
            |> Set.ofSeq
            |> Set.toList
            |> List.sort
        let count = vertices.Length
        let padX = 28.0
        let baselineY = h * 0.68
        let nodeR = if compact then 10.5 else 12.5
        let stepX =
            if count <= 1 then 0.0
            else (w - 2.0 * padX) / float (count - 1)

        let posMap =
            vertices
            |> List.mapi (fun i v -> (v, (i, padX + float i * stepX, baselineY)))
            |> Map.ofList

        let markerId = if compact then "arrow-dag-sm" else "arrow-dag"

        Svg.svg [
            svg.viewBox (0, 0, int w, int h)
            svg.className "viz-svg"
            svg.children [
                Svg.defs [
                    Svg.marker [
                        svg.id markerId
                        svg.viewBox (0, 0, 10, 10)
                        svgRefX 8
                        svgRefY 5
                        svg.markerWidth 6
                        svg.markerHeight 6
                        svgOrient "auto-start-reverse"
                        svg.children [
                            Svg.path [
                                svg.d "M 0 1 L 10 5 L 0 9 z"
                                svg.fill "#0369a1"
                            ]
                        ]
                    ]
                ]
                Svg.line [
                    svg.x1 (padX - 10.0)
                    svg.y1 baselineY
                    svg.x2 (w - padX + 10.0)
                    svg.y2 baselineY
                    svg.stroke "#e0f2fe"
                    svg.strokeWidth 1.5
                    svg.strokeDasharray [| 3; 3 |]
                ]
                for (u, v) in edges do
                    let (ui, ux, uy) = posMap.[u]
                    let (vi, vx, vy) = posMap.[v]
                    let span = float (max 1 (vi - ui))
                    let maxArc = baselineY - 18.0
                    let arcHeight = min maxArc (22.0 + span * (if compact then 18.0 else 24.0))
                    let mx = (ux + vx) / 2.0
                    let my = uy - arcHeight
                    let sdx = mx - ux
                    let sdy = my - uy
                    let sLen = max 1.0 (sqrt (sdx * sdx + sdy * sdy))
                    let sx = ux + (sdx / sLen) * nodeR
                    let sy = uy + (sdy / sLen) * nodeR
                    let edx = vx - mx
                    let edy = vy - my
                    let eLen = max 1.0 (sqrt (edx * edx + edy * edy))
                    let ex = vx - (edx / eLen) * (nodeR + 2.5)
                    let ey = vy - (edy / eLen) * (nodeR + 2.5)
                    Svg.path [
                        svg.key (sprintf "dag-%s-%s" (string u) (string v))
                        svg.d (sprintf "M %.1f %.1f Q %.1f %.1f %.1f %.1f" sx sy mx my ex ey)
                        svg.fill "none"
                        svg.stroke "#0369a1"
                        svg.strokeWidth 1.8
                        svg.strokeOpacity 0.85
                        svg.custom ("markerEnd", sprintf "url(#%s)" markerId)
                    ]
                for v in vertices do
                    let (_, vx, vy) = posMap.[v]
                    Svg.g [
                        svg.key (sprintf "dagv-%s" (string v))
                        svg.children [
                            Svg.circle [
                                svg.cx vx
                                svg.cy vy
                                svg.r nodeR
                                svg.fill "#f0f9ff"
                                svg.stroke "#0369a1"
                                svg.strokeWidth 1.8
                            ]
                            Svg.text [
                                svg.x vx
                                svg.y (vy + 4.0)
                                svg.textAnchor.middle
                                svg.fontSize (if compact then 10 else 11)
                                svgFontWeight 600
                                svg.fill "#0c4a6e"
                                svgFontMono
                                svg.text (string v)
                            ]
                        ]
                    ]
            ]
        ]

// =============================================================================
// Hypergraph SVG Renderer (Colored Translucent Envelopes)
// =============================================================================

let private hyperColors =
    [| "#be185d"; "#0f766e"; "#b45309"; "#4338ca"; "#15803d"; "#7e22ce"; "#c2410c" |]

let renderHypergraphSvg (n: Nat) (compact: bool) : ReactElement =
    let hyperedges = Hypergraph.fromNat (clampNat n) |> Set.toList |> List.sortBy NatToSet.setToNat
    let w = if compact then 240.0 else 320.0
    let h = if compact then 135.0 else 180.0
    if hyperedges.IsEmpty then
        Svg.svg [
            svg.viewBox (0, 0, int w, int h)
            svg.className "viz-svg"
            svg.children [
                Svg.text [
                    svg.x (w / 2.0)
                    svg.y (h / 2.0 + 4.0)
                    svg.textAnchor.middle
                    svg.fontSize 12
                    svg.fill "#a8a29e"
                    svgFontMono
                    svg.text "∅  (no hyperedges)"
                ]
            ]
        ]
    else
        let vertices =
            hyperedges
            |> Seq.collect id
            |> Set.ofSeq
            |> Set.toList
            |> List.sort
        let count = vertices.Length
        let cx, cy = w / 2.0, h / 2.0
        let radius = if count = 1 then 0.0 else min (w * 0.34) (h * 0.34)
        let nodeR = if compact then 10.5 else 12.0

        let posMap =
            vertices
            |> List.mapi (fun i v ->
                let angle = -Math.PI / 2.0 + (2.0 * Math.PI * float i / float count)
                let x = if count = 1 then cx else cx + radius * cos angle
                let y = if count = 1 then cy else cy + radius * sin angle
                (v, (x, y)))
            |> Map.ofList

        Svg.svg [
            svg.viewBox (0, 0, int w, int h)
            svg.className "viz-svg"
            svg.children [
                for idx, edge in List.indexed hyperedges do
                    let color = hyperColors.[idx % hyperColors.Length]
                    let pts = edge |> Set.toList |> List.map (fun v -> posMap.[v])
                    match pts with
                    | [ (x, y) ] ->
                        Svg.circle [
                            svg.key (sprintf "he-%d" idx)
                            svg.cx x
                            svg.cy y
                            svg.r (nodeR + 9.0 + float (idx % 3) * 3.0)
                            svg.fill color
                            svg.fillOpacity 0.14
                            svg.stroke color
                            svg.strokeWidth 1.6
                            svg.strokeDasharray [| 4; 2 |]
                        ]
                    | [ (x1, y1); (x2, y2) ] ->
                        Svg.g [
                            svg.key (sprintf "he-%d" idx)
                            svg.children [
                                Svg.line [
                                    svg.x1 x1
                                    svg.y1 y1
                                    svg.x2 x2
                                    svg.y2 y2
                                    svg.stroke color
                                    svg.strokeWidth (if compact then 24.0 else 28.0)
                                    svg.custom ("strokeLinecap", "round")
                                    svg.strokeOpacity 0.18
                                ]
                                Svg.line [
                                    svg.x1 x1
                                    svg.y1 y1
                                    svg.x2 x2
                                    svg.y2 y2
                                    svg.stroke color
                                    svg.strokeWidth 1.6
                                    svg.strokeOpacity 0.7
                                ]
                            ]
                        ]
                    | many ->
                        let mx = (many |> List.averageBy fst)
                        let my = (many |> List.averageBy snd)
                        let ordered =
                            many |> List.sortBy (fun (x, y) -> Math.Atan2(y - my, x - mx))
                        let ptsStr =
                            ordered
                            |> List.map (fun (x, y) -> sprintf "%.1f,%.1f" x y)
                            |> String.concat " "
                        Svg.g [
                            svg.key (sprintf "he-%d" idx)
                            svg.children [
                                Svg.polygon [
                                    svg.points ptsStr
                                    svg.fill color
                                    svg.fillOpacity 0.16
                                    svg.stroke color
                                    svg.strokeWidth (if compact then 18.0 else 22.0)
                                    svg.custom ("strokeLinejoin", "round")
                                    svg.strokeOpacity 0.16
                                ]
                                Svg.polygon [
                                    svg.points ptsStr
                                    svg.fill "none"
                                    svg.stroke color
                                    svg.strokeWidth 1.5
                                    svg.custom ("strokeLinejoin", "round")
                                    svg.strokeOpacity 0.65
                                ]
                            ]
                        ]
                for v in vertices do
                    let (vx, vy) = posMap.[v]
                    Svg.g [
                        svg.key (sprintf "hv-%s" (string v))
                        svg.children [
                            Svg.circle [
                                svg.cx vx
                                svg.cy vy
                                svg.r nodeR
                                svg.fill "#ffffff"
                                svg.stroke "#831843"
                                svg.strokeWidth 1.8
                            ]
                            Svg.text [
                                svg.x vx
                                svg.y (vy + 4.0)
                                svg.textAnchor.middle
                                svg.fontSize (if compact then 10 else 11)
                                svgFontWeight 600
                                svg.fill "#831843"
                                svgFontMono
                                svg.text (string v)
                            ]
                        ]
                    ]
            ]
        ]

// =============================================================================
// Compact Preview Dispatcher (for Borrowing Workbench)
// =============================================================================

let renderWorldPreview (world: WorldId) (n: Nat) : ReactElement =
    let n = clampNat n
    match world with
    | WHFSet -> renderHFSetSvg n true
    | WHFFun -> renderHFFunSvg n true
    | WDigraph -> renderDigraphSvg n true
    | WDAG -> renderDagSvg n true
    | WHypergraph -> renderHypergraphSvg n true
    | WNat ->
        Html.div [
            prop.className "preview-text-box"
            prop.children [
                Html.div [ prop.className "preview-big-num"; prop.text (string n) ]
                Html.div [ prop.className "preview-sub"; prop.text ("0b" + toBinaryString n) ]
            ]
        ]
    | WSet ->
        Html.div [
            prop.className "preview-text-box"
            prop.children [
                Html.div [ prop.className "preview-mono"; prop.text (formatNatSet (NatToSet.natToSet n)) ]
                Html.div [ prop.className "preview-sub"; prop.text "Set<Nat> of bit positions" ]
            ]
        ]
    | WList ->
        Html.div [
            prop.className "preview-text-box"
            prop.children [
                Html.div [ prop.className "preview-mono"; prop.text (formatNatList (Encoders.nat.To n)) ]
                Html.div [ prop.className "preview-sub"; prop.text "Root = Nat list (gap encoding)" ]
            ]
        ]
    | WPair ->
        let (a, b) = Pairing.bitUnpair n
        Html.div [
            prop.className "preview-text-box"
            prop.children [
                Html.div [ prop.className "preview-mono"; prop.text (sprintf "(%s, %s)" (string a) (string b)) ]
                Html.div [ prop.className "preview-sub"; prop.text "Even/odd bit-interleaved pair" ]
            ]
        ]

// =============================================================================
// Interactive Groupoid Hub-and-Spoke Diagram
// =============================================================================

let renderGroupoidHub
    (source: WorldId)
    (target: WorldId)
    (onSelectNode: WorldId -> unit) : ReactElement =
    let w, h = 580.0, 350.0
    let cx, cy = w / 2.0, h / 2.0
    let rx, ry = 215.0, 128.0

    let spokes =
        allWorlds
        |> List.filter (fun wm -> wm.Id <> WList)

    let spokePositions =
        spokes
        |> List.mapi (fun i wm ->
            let ang = -Math.PI / 2.0 + (2.0 * Math.PI * float i / float spokes.Length)
            let x = cx + rx * cos ang
            let y = cy + ry * sin ang
            (wm, x, y))

    Svg.svg [
        svg.viewBox (0, 0, int w, int h)
        svg.className "groupoid-svg"
        svg.children [
            Svg.defs [
                Svg.marker [
                    svg.id "hub-arrow-src"
                    svg.viewBox (0, 0, 10, 10)
                    svgRefX 8
                    svgRefY 5
                    svg.markerWidth 6
                    svg.markerHeight 6
                    svgOrient "auto"
                    svg.children [ Svg.path [ svg.d "M 0 1 L 10 5 L 0 9 z"; svg.fill "#c2410c" ] ]
                ]
                Svg.marker [
                    svg.id "hub-arrow-dst"
                    svg.viewBox (0, 0, 10, 10)
                    svgRefX 8
                    svgRefY 5
                    svg.markerWidth 6
                    svg.markerHeight 6
                    svgOrient "auto"
                    svg.children [ Svg.path [ svg.d "M 0 1 L 10 5 L 0 9 z"; svg.fill "#1d4ed8" ] ]
                ]
            ]
            for (wm, sx, sy) in spokePositions do
                let isSrc = wm.Id = source
                let isDst = wm.Id = target
                let dx = cx - sx
                let dy = cy - sy
                let len = max 1.0 (sqrt (dx * dx + dy * dy))
                let ux = dx / len
                let uy = dy / len
                let x1 = sx + ux * 54.0
                let y1 = sy + uy * 24.0
                let x2 = cx - ux * 62.0
                let y2 = cy - uy * 30.0

                Svg.line [
                    svg.key (sprintf "spoke-%A" wm.Id)
                    svg.x1 (if isDst && not isSrc then x2 else x1)
                    svg.y1 (if isDst && not isSrc then y2 else y1)
                    svg.x2 (if isDst && not isSrc then x1 else x2)
                    svg.y2 (if isDst && not isSrc then y1 else y2)
                    svg.stroke (
                        if isSrc then "#c2410c"
                        elif isDst then "#1d4ed8"
                        else "#d6d3d1"
                    )
                    svg.strokeWidth (if isSrc || isDst then 2.8 else 1.4)
                    if not (isSrc || isDst) then
                        svg.strokeDasharray [| 4; 4 |]
                    if isSrc then svg.custom ("markerEnd", "url(#hub-arrow-src)")
                    elif isDst then svg.custom ("markerEnd", "url(#hub-arrow-dst)")
                ]
            let hubIsSrc = source = WList
            let hubIsDst = target = WList
            Svg.g [
                svg.className "hub-node"
                svg.onClick (fun _ -> onSelectNode WList)
                svg.children [
                    Svg.rect [
                        svg.x (cx - 60.0)
                        svg.y (cy - 28.0)
                        svg.width 120
                        svg.height 56
                        svg.rx 14
                        svg.fill (if hubIsSrc then "#fff7ed" elif hubIsDst then "#eff6ff" else "#1c1917")
                        svg.stroke (if hubIsSrc then "#c2410c" elif hubIsDst then "#1d4ed8" else "#1c1917")
                        svg.strokeWidth 2.5
                    ]
                    Svg.text [
                        svg.x cx
                        svg.y (cy - 4.0)
                        svg.textAnchor.middle
                        svg.fontSize 13
                        svgFontWeight 700
                        svg.fill (if hubIsSrc || hubIsDst then "#1c1917" else "#fafaf9")
                        svgFontMono
                        svg.text "Root"
                    ]
                    Svg.text [
                        svg.x cx
                        svg.y (cy + 14.0)
                        svg.textAnchor.middle
                        svg.fontSize 10.5
                        svg.fill (if hubIsSrc || hubIsDst then "#57534e" else "#d6d3d1")
                        svgFontMono
                        svg.text "Nat list"
                    ]
                ]
            ]
            for (wm, sx, sy) in spokePositions do
                let isSrc = wm.Id = source
                let isDst = wm.Id = target
                let bg =
                    if isSrc then "#fff7ed"
                    elif isDst then "#eff6ff"
                    else "#ffffff"
                let border =
                    if isSrc then "#c2410c"
                    elif isDst then "#1d4ed8"
                    else "#d6d3d1"
                Svg.g [
                    svg.key (sprintf "hubnode-%A" wm.Id)
                    svg.className "hub-node"
                    svg.onClick (fun _ -> onSelectNode wm.Id)
                    svg.children [
                        Svg.rect [
                            svg.x (sx - 56.0)
                            svg.y (sy - 21.0)
                            svg.width 112
                            svg.height 42
                            svg.rx 10
                            svg.fill bg
                            svg.stroke border
                            svg.strokeWidth (if isSrc || isDst then 2.4 else 1.4)
                        ]
                        Svg.text [
                            svg.x sx
                            svg.y (sy - 2.0)
                            svg.textAnchor.middle
                            svg.fontSize 11.5
                            svgFontWeight 600
                            svg.fill "#1c1917"
                            svg.text wm.ShortName
                        ]
                        Svg.text [
                            svg.x sx
                            svg.y (sy + 13.0)
                            svg.textAnchor.middle
                            svg.fontSize 9.5
                            svg.fill (if isSrc then "#c2410c" elif isDst then "#1d4ed8" else "#78716c")
                            svgFontMono
                            svg.text (
                                if isSrc && isDst then "source = target"
                                elif isSrc then "FROM (source)"
                                elif isDst then "TO (target)"
                                else wm.EncoderExpr
                            )
                        ]
                    ]
                ]
        ]
    ]
