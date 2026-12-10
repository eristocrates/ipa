module Doxa.Aletheia.Extensions.Span

open Doxa.Aletheia
open Doxa.Aletheia.UnitsOfMeasure
open System
open Blake3

type Hash with
    member this.span: ReadOnlySpan<byte> = this.AsSpan()
