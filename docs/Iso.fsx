#nowarn "3535"


[<AutoOpen>]
module Iso = 
    [<Interface>]
    type Iso<'A, 'B> =
        abstract To: ('A -> 'B)
        abstract From: ('B -> 'A)

    let (|As|) (iso: Iso<'A, 'B>) (value: 'A) =
        iso.To value


    let makeIso (convertTo: 'A -> 'B) (convertFrom: 'B -> 'A) =
        { new Iso<'A, 'B> with
            member _.To = convertTo
            member _.From = convertFrom }

    let functionIso
        (input: Iso<'A, 'B>)
        (output: Iso<'C, 'D>)
        // : Iso<('A -> 'C), ('B -> 'D)> =
        =

        let convertTo f = input.From >> f >> output.To
        let convertFrom g = input.To >> g >> output.From

        makeIso convertTo convertFrom

    let pairIso
        (left: Iso<'A, 'B>)
        (right: Iso<'C, 'D>) =

        makeIso
            (fun (a, c) -> left.To a, right.To c)
            (fun (b, d) -> left.From b, right.From d)

    let listIso (iso: Iso<'A, 'B>) =
        makeIso
            (List.map iso.To)
            (List.map iso.From)

    let invert (iso: Iso<'A, 'B>) =
        makeIso iso.From iso.To

    let compose (f: Iso<'A, 'B>) (g: Iso<'B, 'C>) =
        makeIso
            (f.To >> g.To)
            (g.From >> f.From)

    let borrow (iso: Iso<'A, 'B>) f =
        iso.From >> f >> iso.To

    let borrow2 (iso: Iso<'A, 'B>) f =
        fun x y ->
            f (iso.From x) (iso.From y)
            |> iso.To

    let lend iso f =
        borrow (invert iso) f

    let lend2 iso f =
        borrow2 (invert iso) f

    let identity<'A> () : Iso<'A, 'A> =
        makeIso id id            

type Iso<'A, 'B> with
    member this.Compose<'C>(other: Iso<'B, 'C>) =
        let convertTo a = other.To(this.To a)
        let convertFrom c = this.From(other.From c)
        makeIso convertTo convertFrom

    member this.Function<'C, 'D>(other: Iso<'C, 'D>) =
        Iso.functionIso this other
    member this.Pair<'C, 'D>(other: Iso<'C, 'D>) =
        Iso.pairIso this other

    member this.List() =
        Iso.listIso this

    member this.Invert() = makeIso this.From this.To

    member this.Borrow(f: 'A -> 'A) : 'B -> 'B = fun b -> this.From b |> f |> this.To

    member this.Borrow2(f: 'A -> 'A -> 'A) : 'B -> 'B -> 'B =
        fun b1 b2 -> this.From b1 |> fun a1 -> this.From b2 |> fun a2 -> f a1 a2 |> this.To

    member this.BorrowN(f: 'A list -> 'A) : 'B list -> 'B =
        fun bs -> bs |> List.map this.From |> f |> this.To

    member this.Lend(f: 'B -> 'B) : 'A -> 'A = fun a -> this.To a |> f |> this.From

    member this.Lend2(f: 'B -> 'B -> 'B) : 'A -> 'A -> 'A =
        fun a1 a2 -> this.To a1 |> fun b1 -> this.To a2 |> fun b2 -> f b1 b2 |> this.From

    member this.LendN(f: 'B list -> 'B) : 'A list -> 'A =
        fun as_ -> as_ |> List.map this.To |> f |> this.From

    member this.Fit(f: 'B -> 'C) : 'A -> 'C = this.To >> f

    member this.Retrofit(f: 'A -> 'C) : 'B -> 'C = this.From >> f

type Nat = bigint

type IsoBuilder() =
    member _.YieldFrom(iso: Iso<'A, 'B>) =
        iso

    member _.Combine(
        first: Iso<'A, 'B>,
        rest: unit -> Iso<'B, 'C>) =
        first.Compose(rest())

    member _.Delay(f) = f
    member _.Run(f) = f()

let iso = IsoBuilder()


[<AutoOpen>]
module SetToListModule =
    let private isSet (ns: Nat list) = ns |> List.distinct = ns

    let private setToList (is: Nat Set) =
        let ns = is |> Set.toList
        let l = List.length ns
        let next n = if n >= 0I then n + 1I else n
        let xs = List.map next ns

        let ys =
            List.zip (List.append xs [ 0I ]) (0I :: xs) |> List.map (fun (x, y) -> x - y)

        List.map (fun x -> x - 1I) (List.take l ys)

    let private listToSet (ns: Nat list) =
        let next n = if n >= 0I then n + 1I else n
        let xs = List.map next ns
        List.map (fun x -> x - 1I) (List.tail (List.scan (+) 0I xs)) |> Set.ofList

    let set_list = makeIso setToList listToSet
    let (|Set|) list = listToSet list
    let (|List|) set = setToList set

[<AutoOpen>]
module NatToSet =

    let private natToSet (n: Nat) : Set<Nat> =
        let rec nat2exps n x =
            if n = 0I then
                []
            else
                let xs = nat2exps (n / 2I) (x + 1I)
                if n % 2I = 0I then xs else x :: xs

        (if n >= 0I then nat2exps n 0I else []) |> Set.ofList

    let private setToNat (ns: Nat Set) : Nat = Seq.sumBy (fun n -> 2I ** int (n)) ns

    let nat_set = makeIso natToSet setToNat
    let (|Nat|) set = setToNat set
    let (|Set|) n = natToSet n


[<AutoOpen>]
module Encoders =
    type Root = Nat list
    type Encoder<'a> = Iso<'a, Root>

    let withE (this: Encoder<'a>) (that: Encoder<'b>) : Iso<'a, 'b> =
        this.Compose(that.Invert())

    let asE (this: Encoder<'a>) (that: Encoder<'b>) : 'b -> 'a =
        (withE this that).From


    let funE : Encoder<Root> = makeIso id id
    let nat : Encoder<Nat> = nat_set.Compose set_list

    open System.Numerics

    // type Encoder<'a> with
    //     member this.With(that: Encoder<'b>) : Iso<'a, 'b> =
    //         withE this that


module HFSet =
    open Encoders

    type T = H of Ts
    and Ts = T Set

    let rec unrank f n =
        H(f n |> Set.map (unrank f))

    let rec rank g (H ts) =
        ts |> Set.map (rank g) |> g

    let tsize = rank (fun xs -> 1I + Seq.sum xs)

    let private hylo (iso: Iso<Nat, Nat Set>) : Iso<T, Nat> =
        makeIso (rank iso.From) (unrank iso.To)

    let private hylos (iso: Iso<Nat, Nat Set>) : Iso<Ts, Nat Set> =
        makeIso (Set.map (rank iso.From)) (Set.map (unrank iso.To))

    let hfs: Encoder<T> = (hylo nat_set).Compose nat

    let succ (x: Nat) = x + 1I
    let pred (x: Nat) = x - 1I

    let union =
        (withE set_list hfs).Borrow2 Set.union

    let successor = (withE nat hfs).Borrow succ
    let predecessor = (withE nat hfs).Borrow pred

    let ackermann = asE nat hfs
    let inverseAckermann = asE hfs nat
    let hfs_union = union
    let hfs_succ = successor
    let hfs_pred = predecessor
    let inverse_ackermann = inverseAckermann


module HFFun =
    open Encoders

    type T = H of Ts
    and Ts = T list

    let rec unrank f n =
        H(f n |> List.map (unrank f))

    let rec rank g (H ts) =
        ts |> List.map (rank g) |> g

    let tsize = rank (fun xs -> 1 + List.sum xs)

    let private hylo (iso: Iso<Nat, Nat list>) : Iso<T, Nat> =
        makeIso (rank iso.From) (unrank iso.To)

    let private hylos (iso: Iso<Nat, Nat list>) : Iso<Ts, Nat list> =
        makeIso (List.map (rank iso.From)) (List.map (unrank iso.To))

    let hff: Encoder<T> = (hylo nat).Compose nat

    let toTree = asE hff nat
    let toNat = asE nat hff


module Examples = 

    let nat_list =
        iso {
            yield! nat_set
            yield! set_list
        }

    let natToHfs =
        iso {
            yield! nat
            yield! HFSet.hfs.Invert()
        }