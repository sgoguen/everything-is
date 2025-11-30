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