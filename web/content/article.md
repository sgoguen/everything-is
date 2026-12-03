# Shapeshifting Data Types in F#

[![Paul Tarau](https://ptarau.github.io/image001.jpg)](https://ptarau.github.io/)
_Photograph from [Paul’s homepage](https://ptarau.github.io/)._

**I want to dedicate today’s post to the late Paul Tarau who passed away in March 2026.**

I came across Paul’s work while following along with Tomas Petricek’s class on
programming systems. Tomas had his students build a handful of small programming
languages, and Prolog was one of them. When I went looking for Prolog
implementations, I kept running into Paul. He had written them in Java, in
Python, and in more languages than I could keep track of.

Paul was also interested in bijective Gödel numberings, giving every program its own number. Not just any
numbering, either. He wanted one where every program gets exactly one number and
every number is exactly one program. No gaps, no repeats. I had been playing
with that idea myself, using tiny toy languages. Then I found Paul’s paper,
[“Everything Is Everything” Revisited](https://wpmedia.wolfram.com/sites/13/2019/03/18-4-6.pdf),
which promised “shapeshifting data types.” I wanted to understand what that
meant.

Here’s the idea in one sentence: **if you can turn one kind of data into another
and back again without losing anything, then the operations of one kind work on
the other for free.** By the end of this post, we’ll use that to do something
that sounds like nonsense: take the _union_ of two numbers.

Paul wrote his code in Haskell. We’ll use F#.

<a id="iso"></a>

## A way there and a way back

### An interface for round trips

We convert data back and forth all the time: an object to JSON and back, or an
`int` to a `string` with `string 42` and back with `int "42"`. Let’s give “a way
there and a way back” a name.

We could declare a record like so:

```fsharp
type Iso<'A, 'B> = { 
    To: 'A -> 'B       // Converts from A to B
    From: 'B -> 'A     // Converts from B to A
}
```

I ended up using an interface for reasons I find distracting for this post, but
here it is:

```fsharp
[<Interface>]
type Iso<'A, 'B> =
    abstract To: ('A -> 'B)
    abstract From: ('B -> 'A)
```

And I created a helper function to make an `Iso` from two functions.

```fsharp
let makeIso (convertTo: 'A -> 'B) (convertFrom: 'B -> 'A) =
    { new Iso<'A, 'B> with
        member _.To = convertTo
        member _.From = convertFrom }
```

(The `{ new ... with ... }` part is an _object expression_, which implements an
interface on the spot without declaring a class.)

### The types aren’t enough

The compiler will accept any two functions with the right types. Here’s an
example that type-checks fine but clearly doesn’t round-trip:

```fsharp
let dumbEncode n = if n = 5 then false else true
let dumbDecode b = if b = false then 5 else 0
let badIso = makeIso dumbEncode dumbDecode
```

Send 5 over and back, and you get 5. Send 3 over and you get `true`, and `true`
comes back as 0. Every number except 5 lands on `true`, so there’s no way for
`dumbDecode` to know which one you started with. The information is gone.

What we actually want is a pair of functions that _undo each other_.
Mathematicians call that an _isomorphism_, which is where the name `Iso` comes
from. F# has no way to say that in a type. Some languages do.

> ### What if the compiler held us to it?
>
> Lean is a programming language that can also check mathematical proofs. Our
> record would look something like this in Lean:
>
> ```lean
> structure Iso (A B : Type) where
>   to : A → B
>   from : B → A
> ```
>
> That still doesn’t enforce anything. So we add two more fields that require
> _proofs_ that the functions undo each other (∀ means “for every”):
>
> ```lean
> structure Iso (A B : Type) where
>   to : A → B
>   from : B → A
>   left_inv : ∀ a : A, from (to a) = a
>   right_inv : ∀ b : B, to (from b) = b
> ```
>
> `left_inv` and `right_inv` aren’t functions. They’re proofs, and you can’t
> construct an `Iso` at all without giving Lean proofs it accepts. `badIso`
> would never get past the compiler.
>
> Also, Lean’s math library has this same structure under the name
> [`Equiv`](https://leanprover-community.github.io/mathlib4_docs/Mathlib/Logic/Equiv/Defs.html#Equiv).

### Two rules the compiler won’t check

Back in F#, those two proof fields become two rules we promise to follow. For an
`Iso` called `i`, every `'A` value `a`, and every `'B` value `b`:

```fsharp
i.From (i.To a) = a     // go there and come back: you get a again
i.To (i.From b) = b     // come back and go there: you get b again
```

The first rule means nothing gets lost. `badIso` breaks it: 3 and 4 both land on
`true`, and `From` can’t return both. The second means nothing on the other side
gets skipped: every `'B` comes from some `'A`. Together they pair every `'A`
with exactly one `'B`, and every `'B` with exactly one `'A`. That pairing is
called a _bijection_. It’s also the “no gaps, no repeats” numbering Paul was
after.

### Testing the rules with DenseCheck

F# can’t prove these rules, but we can test them. The usual tool is FsCheck,
which throws random values at a function and checks that a rule holds. Random is
great for finding surprises, but it can’t promise it tried everything up to some
size.

That’s why I wrote a library called
[DenseCheck](https://github.com/sgoguen/DenseCheck/). It does something FsCheck
can’t: it _systematically enumerates_ the values of a type, one after another,
with no gaps. That doesn’t prove two functions form an isomorphism, but it lets
me test large, contiguous ranges of values and know exactly what was covered.

Here’s the basic idea. `DenseCheck.getIndex<T> ()` gives you a function from an
index (a `bigint`) to a value of type `T`. Index 0 is the first value, index 1
the next, and so on, with every value showing up exactly once.

Say we want an `Iso` between sets of integers and lists of integers. The
obvious first try is to just list the elements. DenseCheck can enumerate both
sides, so we can test both rules:

```fsharp
#r "nuget: DenseCheck, 0.1.0"

// First try: a set becomes the list of its elements.
let setList : Iso<Set<int>, int list> = makeIso Set.toList Set.ofList

let getSet = DenseCheck.getIndex<Set<int>> ()
let getList = DenseCheck.getIndex<int list> ()

let sets = [ for i in 0I .. 9999I -> getSet i ]
let lists = [ for i in 0I .. 9999I -> getList i ]

// Rule 1: set -> list -> set gets back the same set.
let rule1 = sets |> List.forall (fun s -> setList.From (setList.To s) = s)

// Nothing gets lost: 10,000 different sets give 10,000 different lists.
let distinct = (sets |> List.map setList.To |> List.distinct |> List.length) = sets.Length

// Rule 2: list -> set -> list gets back the same list.
let rule2 = lists |> List.tryFind (fun l -> setList.To (setList.From l) <> l)
```

The first two checks pass. Since DenseCheck hands us each set exactly once,
getting 10,000 different lists back means no two sets collided. Rule 2 is where
it falls apart. `rule2` finds a list like `[0; 0]` or `[1; 0]`: turn it into a
set, and the repeat or the ordering is gone, so it comes back as `[0]` or
`[0; 1]`. Plenty of lists never come out of a set at all, which breaks the second
rule. We’ll come back to this problem, and Paul’s fix for it, when we get to
lists.

As we’re about to see, enumerating every value of a type turns out to be one of
the things isomorphisms are good for.

<a id="sets"></a>

## Numbers are sets in disguise

### Binary gives each number exactly one set

We need a way to break a number into pieces where no two numbers end up looking
the same, which is exactly what went wrong with `badIso`. Binary does it, since
every number has exactly one binary form. Write 42 in binary, number the
positions from the right starting at 0, and collect the positions holding a 1:

| position | 5 | 4 | 3 | 2 | 1 | 0 |
| -------- | - | - | - | - | - | - |
| bit      | 1 | 0 | 1 | 0 | 1 | 0 |

So 42 becomes **{1, 3, 5}**. Going back, each position is worth 2 to that power,
so {1, 3, 5} is 2 + 8 + 32 = 42. Type a number or click the bits to flip them:

<!-- widget: bits -->

Both rules hold. No two numbers share a binary form, so no two numbers turn into
the same set. And any finite set of positions, like {0, 7} or {2}, spells out
some number.

### The number-set Iso in F#

`Nat` is short for _natural number_ (0, 1, 2, and so on). It’s a `bigint`, so
numbers can be as large as we like, and the `I` in `0I` or `2I` marks a `bigint`
literal.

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

`natSet.To 42` gives `set [1; 3; 5]`, and `natSet.From (set [1; 3; 5])` gives
`42`. Every number is a set in disguise, and that lets us ask a strange
question.

<a id="union"></a>

## What’s the union of two numbers?

### Union through the Iso

The union of two sets is everything that’s in either one: {1, 3} ∪ {3, 4} = {1,
3, 4}. “The union of 42 and 12” sounds like nonsense, but now we have a way
across. Turn each number into a set, take the union, and turn the answer back
into a number:

```fsharp
let union (a: Nat) (b: Nat) : Nat =
    natSet.From (Set.union (natSet.To a) (natSet.To b))
```

By hand: 42 is {1, 3, 5} and 12 is {2, 3}. Their union is {1, 2, 3, 5}, which is
2 + 4 + 8 + 32 = **46**.

### It’s just bitwise OR

So the union of 42 and 12 is 46. It isn’t addition, since 42 + 12 is 54. Try a
few pairs below. The rows are lined up so each column is one position, so watch
the columns:

<!-- widget: union -->

Each column works on its own. If _either_ number has a 1 there, so does the
answer. That’s **bitwise OR**, which F# writes as `42 ||| 12`. Switch to
intersection, and the answer only has a 1 where _both_ numbers do. That’s
**bitwise AND**, or `42 &&& 12`.

We never wrote any code that touches bits. We only wrote a way to turn numbers
into sets and back. OR and AND came for free, because sets already know union
and intersection. The numbers _borrowed_ those operations from sets.

### Writing it once: lend2

That trick is the heart of Paul’s paper: convert over, do the work on the other
side, convert back. Since we’ll keep using it, let’s write it once for any `Iso`
and any two-input operation:

```fsharp
// Use an operation that works on 'B values as if it worked on 'A values:
// convert both inputs to 'B, run the operation, convert the answer back.
let lend2 (iso: Iso<'A, 'B>) (op: 'B -> 'B -> 'B) : 'A -> 'A -> 'A =
    fun a1 a2 -> iso.From (op (iso.To a1) (iso.To a2))

let union     = lend2 natSet Set.union       // bitwise OR
let intersect = lend2 natSet Set.intersect   // bitwise AND
```

Paul calls it `lend` because the `'B` side lends its operation to the `'A` side.
The `2` means the operation takes two inputs. He also has a `borrow`, which goes
the other direction.

<a id="borrow"></a>

## Going the other way: what’s 1 + a set?

### Borrowing in the other direction

So far, numbers have borrowed from sets. It works the other way too. Numbers
know how to add 1, and sets don’t, so sets can borrow it: turn the set into a
number, add 1, and turn the answer back into a set.

```fsharp
// Use an operation that works on 'A values as if it worked on 'B values.
let borrow (iso: Iso<'A, 'B>) (op: 'A -> 'A) : 'B -> 'B =
    fun b -> iso.To (op (iso.From b))

let nextSet = borrow natSet (fun n -> n + 1I)
```

`lend2` takes an operation from the right side of the `Iso` (sets) to the left
(numbers). `borrow` goes from left to right. That’s the only difference.

### Adding 1 is binary carrying

Start with {1, 2, 3}, which is 14. Add 1 to get 15, which is {0, 1, 2, 3}. So
far it just added a 0. Add 1 again: 16 is **{4}**. All four elements vanished
and a new one appeared.

That’s binary carrying, the same thing that happens when 999 rolls over to 1000.
We never wrote that rule for sets. It came for free.

<a id="lists"></a>

## A second disguise: lists

### Why not just list the elements?

Another way to dress up a number is as a list of numbers. The obvious guess is
to write the set {1, 3, 5} as the list [1; 3; 5]. That’s the `setList` we
tested with DenseCheck earlier, and it broke the second rule. A set’s elements
are always different and in order, so we’d never get a list like [3; 1] or
[2; 2]. Lots of lists would be skipped.

### Skip counts

Paul’s trick is to write down **how many numbers you skip** to reach each
element instead. Start just before 0 and walk upward. Reaching 1 skips one
number (0), reaching 3 skips one (2), and reaching 5 skips one (4). So {1, 3, 5}
becomes [1; 1; 1]. Likewise {1, 3, 4, 7} becomes [1; 1; 0; 2], because getting
from 3 to 4 skips nothing and getting from 4 to 7 skips 5 and 6.

Now every list works. Any list of skip counts, like [3; 1] or [2; 2], tells you
exactly which numbers to land on. Different sets give different lists, and every
list comes from some set, so both rules hold. In the code this one is called
`set_list`, an `Iso<Set<Nat>, Nat list>`.

### Chaining Isos with compose

We have numbers ↔ sets and sets ↔ lists. Chain them, and we get numbers ↔ lists:

```fsharp
// Compose: go through the first Iso, then the second. Coming back, undo them in reverse order.
let compose (first: Iso<'A, 'B>) (second: Iso<'B, 'C>) : Iso<'A, 'C> =
    makeIso (first.To >> second.To) (second.From >> first.From)

let natList = compose natSet set_list
```

42 → {1, 3, 5} → [1; 1; 1]. Since both pieces follow the two rules, the chain
does too.

### Reversing and appending numbers

Now numbers can borrow anything lists can do. Take `List.rev`. The number 2008
is the list [3; 0; 1; 0; 0; 0; 0]. Reverse it to get [0; 0; 0; 0; 1; 0; 3], turn
that back into a number, and we get **1135**. That’s “2008 reversed.” It’s a
strange operation, but a real one, and reversing twice always gets you back
where you started, because that’s true for lists.

Or take `@`, which sticks two lists together. 42 is [1; 1; 1], so 42 appended to
42 is [1; 1; 1; 1; 1; 1], which is 2730. Is this addition in disguise? No. 1 is
[0] and 2 is [1], so 1 appended to 2 is [0; 1], which is 5, but 2 appended to 1
is [1; 0], which is 6. Order matters, just like it does for lists. And appending
0, the empty list, changes nothing, just like appending `[]`.

That’s worth noticing. **When you borrow an operation, its rules come with it.**
Union doesn’t care about order, so neither does borrowed union. Append does, so
borrowed append does too.

<a id="views"></a>

## One number, nine outfits

Paul doesn’t stop at sets and lists. With the same tricks, every number can also
be a pair of numbers, a tree, or a graph. Here’s one number shown nine ways.
Change it anywhere, by typing a new number, clicking a bit, or nudging a skip
count, and all nine views change together. They’re all the same value, just
dressed differently.

<!-- widget: nine-views -->

### What the other views mean

You already know the first three. A few of the others are worth a closer look:

- **Pair of numbers.** Take the bits at even positions (0, 2, 4, …) and squeeze
  them together into one number. Do the same with the odd positions, and you
  have a second number. 42 is 101010 in binary, and all of its 1s happen to be
  at odd positions, so it becomes the pair (0, 7). It works in reverse too:
  interleave the bits of any two numbers, and you get one number back. So every
  number is a pair, and every pair is a number.
- **Graph with arrows.** Take the set, and turn each element into a pair using
  the trick above. Each pair (u, v) is an arrow from node u to node v. So every
  number is a graph, and every graph (as a set of arrows) is a number.
- **Graph with no loops.** Same as above, but each arrow (x, y) is nudged to (x,
  x + y + 1). Now every arrow points to a bigger node, so you can never follow
  arrows back to where you started.
- **The two “all the way down” trees.** We’ll get to these in a minute. They’re
  the most surprising ones.

<a id="hub"></a>

## Converting anything into anything

### One type in the middle

With nine kinds of values, there are 9 × 8 = 72 directions to convert between
them. Writing 72 conversions by hand sounds awful.

Paul’s trick is to pick one kind to sit in the middle. He uses the list of skip
counts, and calls it the _Root_. Then each kind only needs one `Iso` of its own:
a way into the list and a way back out. Paul calls an `Iso` into the middle an
**encoder**. Nine kinds, nine encoders.

### Into the middle and back out with withE

To go from any kind A to any kind B, go into the middle with A’s encoder, then
come out of the middle with B’s encoder run backwards. Running an `Iso`
backwards just means swapping `To` and `From`:

```fsharp
type Encoder<'a> = Iso<'a, Nat list>

// Swap the directions: To becomes From, and From becomes To.
let invert (iso: Iso<'A, 'B>) : Iso<'B, 'A> = makeIso iso.From iso.To

// From A, into the middle, and out to B.
let withE (a: Encoder<'a>) (b: Encoder<'b>) : Iso<'a, 'b> =
    compose a (invert b)
```

`withE` (“A _with_ B”) is the only new idea here, and it’s just `compose` and
`invert`. Each encoder has a short name in the code, like `nat` for numbers,
`setE` for sets, and `HFSet.hfs` for sets of sets. Pick a starting kind and an
ending kind below, and watch the value travel through the middle:

<!-- widget: hub -->

<a id="workbench"></a>

## Borrowing anything from anywhere

Now put the pieces together. With `withE`, any kind of value can convert to any
other kind, so any kind can borrow any operation from any other kind. Graphs can
borrow union from sets. Trees can borrow “add 1” from numbers. Numbers can
borrow append from lists.

Here’s a workbench for trying it. Pick what kind of values you’re working with
and an operation to borrow. To keep things simple, you pick each input by its
number. The steps show the input converted over, the operation applied, and the
answer converted back. Some good ones are under “Try these.”

<!-- widget: workbench -->

Look at “What carries over” as you try different operations. That’s the rules
coming along with the operation. Union two graphs, and you get every arrow from
both. Union a graph with itself, and nothing changes, because x ∪ x = x for
sets.

<a id="trees"></a>

## Turning numbers into trees

### Sets all the way down

Here’s the strangest outfit. We turned 42 into the set {1, 3, 5}. But 1, 3, and
5 are numbers too, so we can turn _them_ into sets:

- 1 is {0}
- 3 is {0, 1}
- 5 is {0, 2}

So 42 is {{0}, {0, 1}, {0, 2}}. And we can keep going. 0 is the empty set, which
we write ∅. And 1 is {0}, which is {∅}. Keep replacing numbers with sets until
there are no numbers left, only sets inside sets, with empty sets at the bottom.
What’s left is a tree.

<!-- widget: trees -->

### Sets vs. lists, and Ackermann

The left side does this with sets. The right side does the same thing with
skip-count lists, so order matters there. Notice that the list version is much
smaller for most numbers. Lists can say more with less, because the order of the
items carries information too.

The set version has a history. Wilhelm Ackermann worked out this exact numbering
of “sets made only of sets” back in 1937. Paul didn’t have to set out to rebuild
it. It fell out of `natSet` once he applied it over and over.

### Unfold, fold, and hylomorphism

Turning a number into a tree, one level at a time, is called an _unfold_.
Turning the tree back into a number, from the leaves up, is called a _fold_.
You’ve used fold before with `List.fold`. An unfold followed by a fold has a
fancy name: a **hylomorphism**. That’s the second word in Paul’s title. In F#,
the whole thing is a few lines:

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

The unfold always finishes, because each number’s positions are smaller than the
number itself, so the numbers keep getting smaller until they hit 0.

<a id="checking"></a>

## Did we keep our promise?

Back at the start, I said F# doesn’t check our two rules. We’ve been trusting
every conversion on this page to follow them. Let’s check.

A test can’t check _every_ number, but it can check a lot of them. The button
below takes every number from 0 up to a limit, sends it through each conversion,
and makes sure both round trips land back where they started. It also checks a
few of the rules that are supposed to come along when we borrow an operation.

<!-- widget: laws -->

All green means we didn’t find a mistake. It doesn’t _prove_ there isn’t one.
That’s the gap Lean closes. But a test like this catches most of the mistakes
you’d actually make, and it’s the same kind of systematic, no-gaps check that
DenseCheck runs.

<a id="why"></a>

## Why is this interesting?

It’s fun to take the union of two numbers. But here’s what got me excited.

**You can list every value of a type, one by one.** Want the 1,000th graph?
Convert 1,000 into a graph. Want all of them? Count 0, 1, 2, 3, … and convert
each one. Every graph shows up exactly once, with no repeats and none missing.
The same goes for trees, sets, and everything else on this page.

**You get random test data for free.** Pick a random number, convert it into a
tree, and you have a random tree. That’s exactly what property-based testing
tools like FsCheck need.

**Operations come for free, and so do their rules.** We didn’t write OR, AND,
binary carrying, or reverse-a-number. We borrowed them, and they came with
guarantees we didn’t have to re-check by hand.

**Some disguises are smaller than others.** The “list of lists” tree is usually
far smaller than the “set of sets” tree for the same number. Choosing the right
outfit can be a way to store data more compactly.

And this brings me back to where I started, giving every program its own number.
If you can find an `Iso` between programs and numbers, then every number _is_ a
program. You can count through all of them, generate random ones, and borrow
operations between them. [Every bit counts](https://www.microsoft.com/en-us/research/publication/functional-pearl-every-bit-counts/).

<a id="all-code"></a>

## All the code

Everything on this page is computed by F# code running in your browser, compiled
to JavaScript with Fable. Here are the main pieces, with the names we’ve met
along the way:

<!-- widget: code -->

Paul had a way of finding these playful, surprising connections between things
that look nothing alike, and then writing them down [so clearly that you could
run them yourself](https://github.com/ptarau/papers_with_code). I’m grateful I got to learn from his work. Thank you, Paul!


