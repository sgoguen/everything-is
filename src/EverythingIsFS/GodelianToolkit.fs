namespace EverythingIsFS

module GodelianTooklit =

    open Nat

    let memoizeRec f =
        let cache = System.Collections.Concurrent.ConcurrentDictionary()
        let rec recF x =
            cache.GetOrAdd(x, lazy f recF x).Value
        recF    


    // A constructor for an infinite domain
    type InfCtor<'T> = bigint -> 'T

    type FinCtor<'T> = FindCtor of size: bigint * ctor: (bigint -> 'T)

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

    let encodePair (z: bigint) : bigint * bigint = MonoPairing.unpair z

    let (|Pair|) = encodePair

    let decodePair (a: bigint, b: bigint) : bigint = MonoPairing.pair a b


    let combineChoices (functionList: (InfCtor<'a> -> InfCtor<'a>) list) (n: bigint): 'a =
        let length = bigint (List.length functionList)

        let rec chooseFunction n =
            let d, r = bigint.DivRem(n, length)
            let f = functionList[int r]
            f chooseFunction d

        chooseFunction n


    let combineChoicesWithContext (getOptions: 'a -> (('a -> InfCtor<'b>) -> InfCtor<'b>) list) (initialContext: 'a): InfCtor<'b> =

        //  We add a parameter that now includes context
        let rec chooseFunction context n =
            let functionList = getOptions context
            let length = bigint (List.length functionList)
            let d, r = bigint.DivRem(n, length)
            let f = functionList[int r]
            f chooseFunction d

        chooseFunction initialContext


    let tryFiniteFirst (numberOfFiniteOptions: int) (finiteConstuctor: int -> 'b) (infiniteConstructors: ('a -> InfCtor<'b>) list) =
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