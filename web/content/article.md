# Shapeshifting Data Types in F#

[![Paul Tarau](https://ptarau.github.io/image001.jpg)](https://ptarau.github.io/)
*Photograph from [Paul’s homepage](https://ptarau.github.io/).*

**I want to dedicate today’s post to the late Paul Tarau.**

I came across Paul’s work while following along with Tomas Petricek’s class on programming systems. Tomas had his students build a handful of small programming languages, and Prolog was one of them. When I went looking for Prolog implementations, I kept running into Paul. He had written them in Java, in Python, and in more languages than I could keep track of.

Paul was also interested in giving every program its own number. Not just any numbering, either. He wanted one where every program gets exactly one number and every number is exactly one program. No gaps, no repeats. I had been playing with that idea myself, using tiny toy languages. Then I found Paul’s paper, [“Everything Is Everything” Revisited](https://wpmedia.wolfram.com/sites/13/2019/03/18-4-6.pdf), which promised “shapeshifting data types.” I wanted to understand what that meant.

Here’s the idea in one sentence: **if you can turn one kind of data into another and back again without losing anything, then the operations of one kind work on the other for free.** By the end of this post, we’ll use that to do something that sounds like nonsense: take the *union* of two numbers.

Paul wrote his code in Haskell. We’ll use F#.

<a id="iso"></a>

## A way there and a way back

As programmers, we convert data back and forth all the time. We turn an object into JSON and back. We turn an `int` into a `string` with `string 42`, and back with `int "42"`. Let’s give “a way there and a way back” a name. Here’s an ordinary F# interface with two members, each of which is a function:

```fsharp
[<Interface>]
type Iso<'A, 'B> =
    abstract To: ('A -> 'B)
    abstract From: ('B -> 'A)
```

`To` turns an `'A` into a `'B`. `From` turns a `'B` back into an `'A`. That’s the whole interface. We’ll also want a shortcut for building one out of two functions:

```fsharp
let makeIso (convertTo: 'A -> 'B) (convertFrom: 'B -> 'A) =
    { new Iso<'A, 'B> with
        member _.To = convertTo
        member _.From = convertFrom }
```

(The `{ new ... with ... }` part is an *object expression*. It lets us implement an interface on the spot, without declaring a class.)

Now, here’s the catch. Just because something implements this interface doesn’t mean it’s any good. Say both types are `bool`, and I make `To` and `From` both always return `false`. The compiler is perfectly happy. But `To true` gives `false`, and `From false` gives `false`. We started with `true`, and there’s no way to get it back.

That one is obviously silly, so let’s try one that sounds reasonable. Say I want to turn a number into a set of numbers. Easy: use its digits. 42 becomes the set {2, 4}.

Now go back. Was {2, 4} the number 42? Or 24? Or 4,422? There’s no way to tell. Different numbers went in and came out looking identical, and once that happens, nothing can sort them out again.

So having the right types isn’t enough. The two functions have to *undo each other exactly*. Here are the two rules every good `Iso` has to follow. They aren’t code we run; they’re promises about the code. For an `Iso` called `i`, any `'A` value `a`, and any `'B` value `b`:

```fsharp
i.From (i.To a) = a     // go there and come back: you get a again
i.To (i.From b) = b     // come back and go there: you get b again
```

The first rule says nothing gets lost on the way over. If two different values went in and came out the same, like 42 and 24 did, `From` couldn’t possibly return both of them. The second rule says nothing on the other side gets skipped. Every `'B` value is what you get from `To` of some `'A`.

Follow both rules, and every `'A` value is paired with exactly one `'B` value, and every `'B` with exactly one `'A`. Mathematicians call a pair of functions like this an *isomorphism*, which is where the name `Iso` comes from. (The perfect one-to-one pairing is called a *bijection*. That’s the “no gaps, no repeats” numbering Paul was after.)

F# checks the types for us. It does **not** check these two rules. When we implement `Iso`, we’re making a promise.

> ### What if the compiler held us to it?
>
> Lean is a programming language that can also check mathematical proofs. In Lean, we can put the promise right into the type:
>
> ```lean
> structure ISO (α β : Type) where
>   toFun : α → β
>   invFun : β → α
>   left_inv : ∀ a : α, invFun (toFun a) = a
>   right_inv : ∀ b : β, toFun (invFun b) = b
> ```
>
> The first two fields are our `To` and `From`. The last two are our two rules (∀ means “for every”). But they aren’t functions. They’re *proofs*, and you can’t build an `ISO` without giving Lean a proof it accepts. I love this. Describing a type by its operations *and* the rules those operations must follow is the idea that drew me to Joseph Goguen’s work on algebraic specification. Lean’s math library has this same structure under the name [`Equiv`](https://leanprover-community.github.io/mathlib4_docs/Mathlib/Logic/Equiv/Defs.html#Equiv). Back in F#, we’ll just have to keep the promise ourselves.

<a id="sets"></a>

## Numbers are sets in disguise

My digits idea failed because different numbers can share the same digits. We need a way to break a number into pieces where that *can’t* happen.

Binary does it. Every number has exactly one binary form. Let’s write 42 in binary and number the positions from the right, starting at zero:

| position | 5 | 4 | 3 | 2 | 1 | 0 |
| --- | --- | --- | --- | --- | --- | --- |
| bit | 1 | 0 | 1 | 0 | 1 | 0 |

The 1s are at positions 1, 3, and 5. So we’ll say 42 becomes the set **{1, 3, 5}**.

Going back is just as easy. Position 0 is worth 1, position 1 is worth 2, position 2 is worth 4, and each position after that is worth double the one before. So {1, 3, 5} is 2 + 8 + 32 = 42. Try it yourself. Type a number, or click the bits to flip them:

<!-- widget: bits -->

Notice that nothing can go wrong here. Every number has only one binary form, so two different numbers never turn into the same set. That’s the first rule. And any set of positions you can write down, like {0, 7} or {2}, describes some number. That’s the second rule.

Here it is in F#. `Nat` is short for *natural number*, meaning 0, 1, 2, 3, and so on. We use `bigint` so the numbers can be as large as we like, and the `I` at the end of `0I` or `2I` just marks a `bigint` literal.

```fsharp
type Nat = bigint

// Peel off the last bit with % 2, shift the rest over with / 2, repeat.
// Whenever the bit is 1, remember which position we were at.
let natToSet (n: Nat) : Set<Nat> =
    let rec loop n position =
        if n = 0I then Set.empty
        elif n % 2I = 1I then Set.add position (loop (n / 2I) (position + 1I))
        else loop (n / 2I) (position + 1I)
    loop n 0I

// Add up 2 to the power of each position.
let setToNat (s: Set<Nat>) : Nat =
    s |> Seq.sumBy (fun position -> pown 2I (int position))

let natSet : Iso<Nat, Set<Nat>> = makeIso natToSet setToNat
```

So `natSet.To 42` gives `set [1; 3; 5]`, and `natSet.From (set [1; 3; 5])` gives `42`. Every number really *is* a set in disguise. And that lets us ask a strange question.

<a id="union"></a>

## What’s the union of two numbers?

The union of two sets is everything that’s in either one: {1, 3} ∪ {3, 4} = {1, 3, 4}. But numbers? “The union of 42 and 12” sounds like nonsense.

Except now we have a way across. Turn each number into a set, take the union of the sets, and turn the answer back into a number:

```fsharp
let union (a: Nat) (b: Nat) : Nat =
    natSet.From (Set.union (natSet.To a) (natSet.To b))
```

Let’s do one by hand. 42 is {1, 3, 5}. 12 is {2, 3}. Their union is {1, 2, 3, 5}, and that’s 2 + 4 + 8 + 32 = **46**.

So the union of 42 and 12 is 46. Is that something we already know? It isn’t addition, because 42 + 12 is 54. Try a few pairs below. The rows are lined up so each column is one position. Watch what happens in each column:

<!-- widget: union -->

Each column works on its own. If *either* number has a 1 in a column, the answer has a 1 there. You might recognize that: it’s **bitwise OR**, which F# writes as `42 ||| 12`. Switch to intersection, and the answer only has a 1 where *both* numbers do. That’s **bitwise AND**, or `42 &&& 12`.

We never wrote any code that touches bits. All we wrote was a way to turn numbers into sets and back. OR and AND came along for free, because sets already know how to do union and intersection. The numbers *borrowed* those operations from sets.

That trick is the heart of Paul’s paper: convert over, do the work on the other side, convert back. Since we’ll use it again, let’s write it once for any `Iso` and any operation that takes two inputs:

```fsharp
// Use an operation that works on 'B values as if it worked on 'A values:
// convert both inputs to 'B, run the operation, convert the answer back.
let lend2 (iso: Iso<'A, 'B>) (op: 'B -> 'B -> 'B) : 'A -> 'A -> 'A =
    fun a1 a2 -> iso.From (op (iso.To a1) (iso.To a2))

let union     = lend2 natSet Set.union       // bitwise OR
let intersect = lend2 natSet Set.intersect   // bitwise AND
```

Paul calls it `lend` because the `'B` side lends its operation to the `'A` side. The `2` just means the operation takes two inputs. He also has a `borrow`, which goes the other direction, and we’re about to need it.


<a id="borrow"></a>

## Going the other way: what’s 1 + a set?

So far, numbers have been borrowing from sets. It works in the other direction too. Numbers know how to add 1, and sets don’t. So let’s have sets borrow it: turn the set into a number, add 1, and turn the answer back into a set.

```fsharp
// Use an operation that works on 'A values as if it worked on 'B values.
let borrow (iso: Iso<'A, 'B>) (op: 'A -> 'A) : 'B -> 'B =
    fun b -> iso.To (op (iso.From b))

let nextSet = borrow natSet (fun n -> n + 1I)
```

`lend2` took an operation from the right side of the `Iso` (sets) to the left side (numbers). `borrow` takes one from the left side to the right side. The direction is the only difference.

So what does “add 1” look like on a set? Start with {1, 2, 3}, which is the number 14. Add 1, and we get 15, which is {0, 1, 2, 3}. So far, it just added a 0. Now add 1 again: 16 is **{4}**. All four elements vanished, and a new one appeared.

That’s binary carrying, the same thing that happens when 999 rolls over to 1000. We didn’t have to write that rule for sets. It came along for free.

<a id="lists"></a>

## A second disguise: lists

Let’s find another way to dress up a number. How about a list of numbers?

Our first guess might be to take the set {1, 3, 5} and write it as the list [1; 3; 5]. But that breaks the second rule. A set’s elements are always different and always in order, so we’d never get a list like [3; 1] or [2; 2]. Lots of lists would be skipped.

Paul uses a better trick: instead of the elements, write down **how many numbers you skip** to reach each one. Start just before 0 and walk upward:

- To reach 1, we skip one number (0). Write down 1.
- To reach 3, we skip one number (2). Write down 1.
- To reach 5, we skip one number (4). Write down 1.

So {1, 3, 5} becomes [1; 1; 1]. Another example: {1, 3, 4, 7} becomes [1; 1; 0; 2], because getting from 3 to 4 skips nothing, and getting from 4 to 7 skips 5 and 6.

Now every list works. Any list of skip counts, like [3; 1] or [2; 2], tells you exactly how to walk up and which numbers to land on. Different sets give different lists, and every list comes from some set. Both rules hold. In the code, this one is called `set_list`, and it’s an `Iso<Set<Nat>, Nat list>`.

Here’s the nice part. We already have numbers ↔ sets, and now we have sets ↔ lists. Chain them together, and we get numbers ↔ lists:

```fsharp
// Compose: go through the first Iso, then the second. Coming back, undo them in reverse order.
let compose (first: Iso<'A, 'B>) (second: Iso<'B, 'C>) : Iso<'A, 'C> =
    makeIso (first.To >> second.To) (second.From >> first.From)

let natList = compose natSet set_list
```

42 → {1, 3, 5} → [1; 1; 1]. And since both pieces follow the two rules, the chain does too.

Now numbers can borrow anything lists can do. Take `List.rev`. The number 2008 is the list [3; 0; 1; 0; 0; 0; 0]. Reverse it to get [0; 0; 0; 0; 1; 0; 3], turn that back into a number, and we get **1135**. That’s “2008 reversed.” It’s a strange operation, but it’s a real one, and reversing twice always gets you back to where you started, because that’s true for lists.

Or take `@`, which sticks two lists together. 42 is [1; 1; 1], so 42 appended to 42 is [1; 1; 1; 1; 1; 1], which is the number 2730. Is this just addition in disguise? No. 1 is [0] and 2 is [1]. So 1 appended to 2 is [0; 1], which is 5, but 2 appended to 1 is [1; 0], which is 6. Order matters, just like it does for lists. And appending 0, the empty list, changes nothing, just like appending `[]`.

That’s a pattern worth noticing. **When you borrow an operation, its rules come with it.** Union doesn’t care about order, so neither does borrowed union. Append does care about order, so borrowed append does too.

<a id="views"></a>

## One number, nine outfits

Paul doesn’t stop at sets and lists. Using the same tricks, every number can also be a pair of numbers, a tree, or a graph. Here’s one number shown nine ways. Change it anywhere, by typing a new number, clicking a bit, or nudging a skip count, and all nine views change together. They’re all the same value, just dressed differently.

<!-- widget: nine-views -->

You already know the first three. A few of the others are worth a closer look:

- **Pair of numbers.** Take the bits at even positions (0, 2, 4, …) and squeeze them together into one number. Do the same with the odd positions, and you have a second number. 42 is 101010 in binary, and all of its 1s happen to be at odd positions, so it becomes the pair (0, 7). It works in reverse too: interleave the bits of any two numbers, and you get one number back. So every number is a pair, and every pair is a number.
- **Graph with arrows.** Take the set, and turn each element into a pair using the trick above. Each pair (u, v) is an arrow from node u to node v. So every number is a graph, and every graph (as a set of arrows) is a number.
- **Graph with no loops.** Same as above, but each arrow (x, y) is nudged to (x, x + y + 1). Now every arrow points to a bigger node, so you can never follow arrows back to where you started.
- **The two “all the way down” trees.** We’ll get to these in a minute. They’re the most surprising ones.

<a id="hub"></a>

## Converting anything into anything

With nine kinds of values, there are 9 × 8 = 72 directions to convert between them. Writing 72 conversions by hand sounds awful.

Paul’s trick is to pick one kind to sit in the middle. He uses the list of skip counts, and calls it the *Root*. Then each kind only needs one `Iso` of its own: a way into the list and a way back out. Paul calls an `Iso` into the middle an **encoder**. Nine kinds, nine encoders.

To go from any kind A to any kind B, go into the middle with A’s encoder, then come out of the middle with B’s encoder run backwards. Running an `Iso` backwards just means swapping `To` and `From`:

```fsharp
type Encoder<'a> = Iso<'a, Nat list>

// Swap the directions: To becomes From, and From becomes To.
let invert (iso: Iso<'A, 'B>) : Iso<'B, 'A> = makeIso iso.From iso.To

// From A, into the middle, and out to B.
let withE (a: Encoder<'a>) (b: Encoder<'b>) : Iso<'a, 'b> =
    compose a (invert b)
```

`withE` (“A *with* B”) is the only new idea here, and it’s just `compose` and `invert`. Each encoder has a short name in the code, like `nat` for numbers, `setE` for sets, and `HFSet.hfs` for sets of sets. Pick a starting kind and an ending kind below, and watch the value travel through the middle:

<!-- widget: hub -->

<a id="workbench"></a>

## Borrowing anything from anywhere

Now put the pieces together. With `withE`, any kind of value can convert to any other kind, so any kind can borrow any operation from any other kind. Graphs can borrow union from sets. Trees can borrow “add 1” from numbers. Numbers can borrow append from lists.

Here’s a workbench for trying it. Pick what kind of values you’re working with and an operation to borrow. To keep things simple, you pick each input by its number. The steps show the input converted over, the operation applied, and the answer converted back. Some good ones are under “Try these.”

<!-- widget: workbench -->

Look at “What carries over” as you try different operations. That’s the rules coming along with the operation. Union two graphs, and you get every arrow from both. Union a graph with itself, and nothing changes, because x ∪ x = x for sets.

<a id="trees"></a>

## Turning numbers into trees

Here’s the strangest outfit. We turned 42 into the set {1, 3, 5}. But 1, 3, and 5 are numbers too, so we can turn *them* into sets:

- 1 is {0}
- 3 is {0, 1}
- 5 is {0, 2}

So 42 is {{0}, {0, 1}, {0, 2}}. And we can keep going. 0 is the empty set, which we write ∅. And 1 is {0}, which is {∅}. Keep replacing numbers with sets until there are no numbers left, only sets inside sets, with empty sets at the bottom. What’s left is a tree.

<!-- widget: trees -->

The left side does this with sets. The right side does the same thing with skip-count lists, so order matters there. Notice that the list version is much smaller for most numbers. Lists can say more with less, because the order of the items carries information too.

The set version has a history. Wilhelm Ackermann worked out this exact numbering of “sets made only of sets” back in 1937. Paul didn’t have to set out to rebuild it. It fell out of `natSet` once he applied it over and over.

Turning a number into a tree, one level at a time, is called an *unfold*. Turning the tree back into a number, from the leaves up, is called a *fold*. You’ve used fold before with `List.fold`. An unfold followed by a fold has a fancy name: a **hylomorphism**. That’s the second word in Paul’s title. In F#, the whole thing is a few lines:

```fsharp
// A tree is a node holding a set of smaller trees. A leaf is a node with an empty set.
type T = H of Set<T>

// Unfold: turn n into a set of numbers, then unfold each of those.
let rec unrank (f: Nat -> Set<Nat>) (n: Nat) : T =
    H (f n |> Set.map (unrank f))

// Fold: turn each child back into a number, then combine them into one number.
let rec rank (g: Set<Nat> -> Nat) (H children) : Nat =
    children |> Set.map (rank g) |> g

let treeOf42 = unrank natSet.To 42I          // a tree of sets
let backTo42 = rank natSet.From treeOf42     // 42
```

The unfold always finishes, because each number’s positions are smaller than the number itself, so the numbers keep getting smaller until they hit 0.

<a id="checking"></a>

## Did we keep our promise?

Back at the start, I said F# doesn’t check our two rules. We’ve been trusting every conversion on this page to follow them. Let’s check.

A test can’t check *every* number, but it can check a lot of them. The button below takes every number from 0 up to a limit, sends it through each conversion, and makes sure both round trips land back where they started. It also checks a few of the rules that are supposed to come along when we borrow an operation.

<!-- widget: laws -->

All green means we didn’t find a mistake. It doesn’t *prove* there isn’t one. That’s the gap Lean closes, back in that aside near the top. But a test like this catches most of the mistakes you’d actually make, and with F# libraries like FsCheck, you can run thousands of random checks just as easily.

<a id="why"></a>

## Why is this interesting?

It’s fun to take the union of two numbers. But here’s what got me excited.

**You can list every value of a type, one by one.** Want the 1,000th graph? Convert 1,000 into a graph. Want all of them? Count 0, 1, 2, 3, … and convert each one. Every graph shows up exactly once, with no repeats and none missing. The same goes for trees, sets, and everything else on this page.

**You get random test data for free.** Pick a random number, convert it into a tree, and you have a random tree. That’s exactly what property-based testing tools like FsCheck need.

**Operations come for free, and so do their rules.** We didn’t write OR, AND, binary carrying, or reverse-a-number. We borrowed them, and they came with guarantees we didn’t have to re-check by hand.

**Some disguises are smaller than others.** The “list of lists” tree is usually far smaller than the “set of sets” tree for the same number. Choosing the right outfit can be a way to store data more compactly.

And this brings me back to where I started, giving every program its own number. If you can find an `Iso` between programs and numbers, then every number *is* a program. You can count through all of them, generate random ones, and borrow operations between them. Every bit counts.

<a id="all-code"></a>

## All the code

Everything on this page is computed by F# code running in your browser, compiled to JavaScript with Fable. Here are the main pieces, with the names we’ve met along the way:

<!-- widget: code -->

Paul had a way of finding these playful, surprising connections between things that look nothing alike, and then writing them down so clearly that you could run them yourself. I’m grateful I got to learn from his work. Thank you, Paul.
