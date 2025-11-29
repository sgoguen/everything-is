module Tests

open System
open System.Numerics
open Xunit
open EverythingIsFS.Pairing

[<Fact>]
let ``nat2Set and set2Nat are inverses for small numbers`` () =
    for i in 0..99 do
        let n = BigInteger(i)
        let result = n |> nat2Set |> set2Nat
        Assert.Equal(n, result)

[<Fact>]
let ``nat2Set converts 42 to {1, 3, 5}`` () =
    let result = nat2Set 42I
    let expected = Set.ofList [1I; 3I; 5I]
    Assert.Equal<Set<BigInteger>>(expected, result)

[<Fact>]
let ``nat2Set converts 0 to empty set`` () =
    let result = nat2Set 0I
    Assert.Equal<Set<BigInteger>>(Set.empty, result)

[<Fact>]
let ``set2Nat converts {1, 3, 5} to 42`` () =
    let input = Set.ofList [1I; 3I; 5I]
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
    let testCases = [
        (0I, 0I)
        (1I, 0I)
        (0I, 1I)
        (1I, 1I)
        (5I, 7I)
        (42I, 17I)
        (100I, 200I)
    ]

    for (i, j) in testCases do
        let encoded = bitPair (i, j)
        let (i', j') = bitUnpair encoded
        Assert.Equal(i, i')
        Assert.Equal(j, j')

[<Fact>]
let ``bitPair is injective - different pairs produce different results`` () =
    let pairs = [
        (0I, 1I)
        (1I, 0I)
        (1I, 1I)
        (2I, 3I)
    ]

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