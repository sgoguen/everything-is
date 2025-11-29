module EverythingIsFS.AutoConstructor

     

open GodelianTooklit

    
open MetaFSharp
    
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



module Example1 = 
    
    type Term = 
        | Var of int
        | Lambda of Term
        | App of Term * Term


    let naiveConstructor: bigint -> Term =
        combineChoices
            [ fun _ n -> Var(int(n))
              fun enc (Pair(_, body)) -> Lambda(enc body)
              fun enc (Pair(l, r)) -> App(enc l, enc r) ]
              
    //for i in 0I..10I do
    //   printfn "%A - %A" i (naiveConstructor i)

//  We get this output
//0 - Var 0
//1 - Lambda (Var 0)
//2 - App (Var 0, Var 0)
//3 - Var 1
//4 - Lambda (Lambda (Var 0))
//5 - App (Var 0, Lambda (Var 0))
//6 - Var 2
//7 - Lambda (Lambda (Var 0))
//8 - App (Lambda (Var 0), Lambda (Var 0))
//9 - Var 3
//10 - Lambda (Var 0)

module Example2 = 

    //  Consider this language
    type Term = 
        | Value of bigint
        | Add of Term * Term
        | Mul of Term * Term
    with
        override this.ToString() = 
            match this with
            | Value b -> sprintf "%A" b
            | Add (t1, t2) -> sprintf "(%O + %O)" t1 t2
            | Mul (t1, t2) -> sprintf "(%O * %O)" t1 t2
    

    //  Now, let's see what we can do to implement it for this...
    let pick = createGodelianConstructorFor<Term>()

    //  When we sample our terms, we see we end up creating a lot of expressions
    //  that evaluate to zero while we count numbers

    for i in 0I..100I do
       printfn "//  %A - %s" i ((pick i).ToString())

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
    
    
    



module Example3 = 
    open System

    type expression =
      | Variable of int (* a variable *)
      | Numeral of int (* integer constant *)
      | Plus of expression * expression  (* addition [e1 + e2] *)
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


    let rec printCommand (p: Printer.Printer) (c:command) : unit = 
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
        
    and printExpression (e: expression) (p: Printer.Printer): unit =
        match e with
        | Variable v -> p.Print(sprintf "x%d" v)
        | Numeral n -> p.Print(sprintf "%d" n)
        | Plus(e1, e2) ->
            printExpression e1 p
            p.Print(" + ")
            printExpression e2 p

    and printBoolean (b: boolean) (p: Printer.Printer): unit =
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
    let pick = createGodelianConstructorFor<command>()

    type ConsoleWriter() = 
        interface Printer.Writer with
            member _.Write(s: string) = Console.Write(s)
        interface IDisposable with
            member _.Dispose() = ()
    
    let testFSharp(n: bigint) = 
        use writer = new ConsoleWriter()
        use printer = new Printer.PrinterImpl(writer)  // :> Printer.Printer

        pick n |> printCommand printer
        
        printer.Flush()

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