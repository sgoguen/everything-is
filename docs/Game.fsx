#load "Iso.fsx"

open Iso

// type Bit =
//     | O
//     | I

// type Game<'T> =
//     { Encode: 'T -> Bit list
//       Decode: Bit list -> ('T * Bit list) option
//       Size: bigint }

// let one: Game<unit> =
//     { Encode = fun () -> []
//       Decode = fun bits -> Some((), bits)
//       Size = 1I }

// let sum (a: Game<'A>) (b: Game<'B>) : Game<Choice<'A, 'B>> =

//     { Size = a.Size + b.Size

//       Encode =
//         function
//         | Choice1Of2 x -> O :: a.Encode x
//         | Choice2Of2 y -> I :: b.Encode y

//       Decode =
//         function
//         | O :: rest -> a.Decode rest |> Option.map (fun (x, tail) -> Choice1Of2 x, tail)

//         | I :: rest -> b.Decode rest |> Option.map (fun (y, tail) -> Choice2Of2 y, tail)

//         | [] -> None }

// let product (a: Game<'A>) (b: Game<'B>) : Game<'A * 'B> =
//     { Size = a.Size * b.Size

//       Encode = fun (x, y) -> a.Encode x @ b.Encode y

//       Decode =
//         fun bits ->
//             a.Decode bits
//             |> Option.bind (fun (x, rest) -> b.Decode rest |> Option.map (fun (y, tail) -> (x, y), tail)) }


// type GameBuilder() =
//     member _.YieldFrom(g) = g
//     member _.Combine(a, b) = sum a (b ())
//     member _.Delay(f) = f
//     member _.MergeSources(a, b) = product a b
//     member _.Run(f) = f ()

// let game = GameBuilder()

// let via (iso: Iso<'A, 'B>) (g: Game<'B>) : Game<'A> =
//     { Size = g.Size

//       Encode = iso.To >> g.Encode

//       Decode = fun bits -> g.Decode bits |> Option.map (fun (b, rest) -> iso.From b, rest) }

// module Example1 =

//     type Direction =
//         | North
//         | East
//         | South
//         | West

//     type Command =
//         | Stop
//         | Move of Direction

//     let booleanShape =
//         game {
//             yield! one
//             yield! one
//         }

//     let boolean =
//         booleanShape
//         |> via (
//             makeIso
//                 (function
//                 | false -> Choice1Of2()
//                 | true -> Choice2Of2())
//                 (function
//                  | Choice1Of2() -> false
//                  | Choice2Of2() -> true)
//         )



//     let directionIso =
//         makeIso
//             (function
//             | North -> false, false
//             | East -> false, true
//             | South -> true, false
//             | West -> true, true)
//             (function
//              | false, false -> North
//              | false, true -> East
//              | true, false -> South
//              | true, true -> West)

//     let direction = product boolean boolean |> via directionIso

//     let commandIso =
//         makeIso
//             (function
//             | Stop -> Choice1Of2()
//             | Move d -> Choice2Of2 d)
//             (function
//              | Choice1Of2() -> Stop
//              | Choice2Of2 d -> Move d)

//     let command =
//         game {
//             yield! one
//             yield! direction
//         }
//         |> via commandIso

//     // let movement =
//     //     game {
//     //         let! d = direction
//     //         and! fast = boolean

//     //         return (d, fast)
//     //     }

// let getNum (n: System.Numerics.INumber<'T>) = n

type Bit = O | I

type Game<'T> =
    {
        Size   : bigint
        Rank   : 'T -> bigint
        Unrank : bigint -> 'T option
        Encode : 'T -> Bit list
        Decode : Bit list -> ('T * Bit list) option
    }

let one : Game<unit> =
    {
        Size = 1I
        Rank = fun () -> 0I

        Unrank = function
            | n when n = 0I -> Some ()
            | _ -> None

        Encode = fun () -> []
        Decode = fun bits -> Some ((), bits)
    }

let sum (a: Game<'A>) (b: Game<'B>)
    : Game<Choice<'A, 'B>> =

    {
        Size = a.Size + b.Size

        Rank = function
            | Choice1Of2 x -> a.Rank x
            | Choice2Of2 y -> a.Size + b.Rank y

        Unrank = fun n ->
            if n < a.Size then
                a.Unrank n |> Option.map Choice1Of2
            else
                b.Unrank (n - a.Size)
                |> Option.map Choice2Of2

        Encode = function
            | Choice1Of2 x -> O :: a.Encode x
            | Choice2Of2 y -> I :: b.Encode y

        Decode = function
            | O :: bits ->
                a.Decode bits
                |> Option.map (fun (x, rest) ->
                    Choice1Of2 x, rest)

            | I :: bits ->
                b.Decode bits
                |> Option.map (fun (y, rest) ->
                    Choice2Of2 y, rest)

            | [] -> None
    }

let product (a: Game<'A>) (b: Game<'B>)
    : Game<'A * 'B> =

    {
        Size = a.Size * b.Size

        Rank = fun (x, y) ->
            a.Rank x * b.Size + b.Rank y

        Unrank = fun n ->
            if n < 0I || n >= a.Size * b.Size then
                None
            else
                a.Unrank (n / b.Size)
                |> Option.bind (fun x ->
                    b.Unrank (n % b.Size)
                    |> Option.map (fun y -> x, y))

        Encode = fun (x, y) ->
            a.Encode x @ b.Encode y

        Decode = fun bits ->
            a.Decode bits
            |> Option.bind (fun (x, rest) ->
                b.Decode rest
                |> Option.map (fun (y, tail) ->
                    (x, y), tail))
    }

let via (iso: Iso<'A, 'B>) (g: Game<'B>)
    : Game<'A> =

    {
        Size = g.Size

        Rank = iso.To >> g.Rank
        Unrank = g.Unrank >> Option.map iso.From

        Encode = iso.To >> g.Encode

        Decode = fun bits ->
            g.Decode bits
            |> Option.map (fun (b, rest) ->
                iso.From b, rest)
    }

let between (a: Game<'A>) (b: Game<'B>)
    : Iso<'A, 'B> =

    if a.Size <> b.Size then
        invalidArg "b" "Cardinalities must match"

    makeIso
        (a.Rank >> b.Unrank >> Option.get)
        (b.Rank >> a.Unrank >> Option.get)

module Algebra =

    open Iso

    let (.+.) a b = sum a b
    let (.*.) a b = product a b

    let (>->) f g = Iso.compose f g
    let (<~) iso game = via iso game

    let invert iso = Iso.invert iso

module Laws =

    let sumCommute<'A, 'B> (): Iso<Choice<'A, 'B>, Choice<'B, 'A>> =
        makeIso
            (function
                | Choice1Of2 a -> Choice2Of2 a
                | Choice2Of2 b -> Choice1Of2 b)
            (function
                | Choice1Of2 b -> Choice2Of2 b
                | Choice2Of2 a -> Choice1Of2 a)

    let productCommute<'A, 'B> (): Iso<'A * 'B, 'B * 'A> =
        makeIso
            (fun (a: 'A, b: 'B) -> b, a)
            (fun (b, a) -> a, b)

    let productAssociate<'A, 'B, 'C> (): Iso<('A * 'B) * 'C, 'A * ('B * 'C)> =
        makeIso
            (fun ((a: 'A, b: 'B), c: 'C) -> a, (b, c))
            (fun (a, (b, c)) -> (a, b), c)

    let sumAssociate<'A, 'B, 'C> () :
        Iso<
            Choice<Choice<'A, 'B>, 'C>,
            Choice<'A, Choice<'B, 'C>>
        > =

        makeIso
            (function
                | Choice1Of2 (Choice1Of2 a) ->
                    Choice1Of2 a
                | Choice1Of2 (Choice2Of2 b) ->
                    Choice2Of2 (Choice1Of2 b)
                | Choice2Of2 c ->
                    Choice2Of2 (Choice2Of2 c))

            (function
                | Choice1Of2 a ->
                    Choice1Of2 (Choice1Of2 a)
                | Choice2Of2 (Choice1Of2 b) ->
                    Choice1Of2 (Choice2Of2 b)
                | Choice2Of2 (Choice2Of2 c) ->
                    Choice2Of2 c)

    let distribute<'A, 'B, 'C> () :
        Iso<
            'A * Choice<'B, 'C>,
            Choice<'A * 'B, 'A * 'C>
        > =

        makeIso
            (function
                | a, Choice1Of2 b -> Choice1Of2 (a, b)
                | a, Choice2Of2 c -> Choice2Of2 (a, c))

            (function
                | Choice1Of2 (a, b) -> a, Choice1Of2 b
                | Choice2Of2 (a, c) -> a, Choice2Of2 c)

open Algebra


module Demo1 = 

    type Outcome =
        | Success
        | Retry
        | Failure

    let outcomeIso =
        makeIso
            (function
                | Success -> Choice1Of2 ()
                | Retry   -> Choice2Of2 (Choice1Of2 ())
                | Failure -> Choice2Of2 (Choice2Of2 ()))

            (function
                | Choice1Of2 () -> Success
                | Choice2Of2 (Choice1Of2 ()) -> Retry
                | Choice2Of2 (Choice2Of2 ()) -> Failure)

    let outcome =
        outcomeIso <~ (one .+. (one .+. one))

    let alternativeIso =
        outcomeIso >-> invert (Laws.sumAssociate ())

    let alternative =
        alternativeIso <~ ((one .+. one) .+. one)