(**
# An Experiment in Literate F#

This document is simultaneously:

- An executable F# script.
- An explanation of the experiment.
- Source material for a rendered document.

## Establishing a value

We begin by defining a sequence.
*)

let numbers = [ 1..10 ]

(**
## Transforming the sequence

The following expression calculates the sum.
*)

let total = numbers |> List.sum

(**
The result can also be embedded directly in the
rendered document, provided evaluation is enabled.
*)

(*** include-value: total ***)
