#time on
fsi.PrintLength <- 10
fsi.ShowDeclarationValues <- true
open System
open System.Collections
open System.Linq
open System.Text
open System.Text.RegularExpressions

#r "nuget: Lumoin.Base, 0.0.12"
#r "nuget: FSharp.Text.RegexProvider"
open FSharp.Text.RegexProvider
#r "nuget: Blake3"
open Blake3

// adapted from https://github.com/fsprojects/FSharp.UMX/blob/master/src/FSharp.UMX.fs
module Unsafe =
    let inline cast<'FromType, 'ToType> (fromValue: 'FromType) : 'ToType =
#if !FABLE_COMPILER
        // virtually undocumented inline MSIL escape hatch that technically allows for declaring arbitrary type conversions to accomodate for typing manual IL operations
        // the (# "il instructions" value : Type #) construct is found all over FSharp.Core, and at least mentioned in some articles like https://dev.to/entomy/cs-generic-math-from-f-31a7
        // but by passing no actual IL code in the quotes, the same input value can be effectively retyped at will
        // the developer is taking manual responsibility for ensuring both types are aliases of one another, to accompilsh conversion without runtime exceptions.
        (# "" fromValue : 'ToType #)
#else
        unbox<'ToType> fromValue
#endif

[<AutoOpen>]
[<MeasureAnnotatedAbbreviation>]
type string<[<Measure>] 'Measure> = string
[<MeasureAnnotatedAbbreviation>]
type bytes<[<Measure>] 'Measure> = byte array

type UMX =
    static member inline untag<[<Measure>] 'Measure>(value: string<'Measure>) : string = Unsafe.cast value
    static member inline untag<[<Measure>] 'Measure>(value: bytes<'Measure>) : byte array = Unsafe.cast value
    static member inline untag<[<Measure>] 'Measure>(value: int64<'Measure>) : int64 = Unsafe.cast value
    static member inline cast<[<Measure>] 'FromMeasure, [<Measure>] 'ToMeasure>(value: string<'FromMeasure>) : string<'ToMeasure> = Unsafe.cast value
    static member inline cast<[<Measure>] 'FromMeasure, [<Measure>] 'ToMeasure>(value: bytes<'FromMeasure>) : bytes<'ToMeasure> = Unsafe.cast value
    static member inline cast<[<Measure>] 'FromMeasure, [<Measure>] 'ToMeasure>(value: int64<'FromMeasure>) : int64<'ToMeasure> = Unsafe.cast value
module Operators =
    let inline private _cast< ^TC, ^xm, ^xn when (^TC or ^xm or ^xn): (static member cast: ^xm -> ^xn)> (x: ^xm) =
        ((^TC or ^xm or ^xn): (static member cast: ^xm -> ^xn) x)
// NB the particular infix operator shadows the rarely used quotation splicing operator
/// Infix operator used for tagging, untagging, or casting units of measure
// let inline (!<>) (x: ^xm) : ^xn = _cast<UMX, ^xm, ^xn> x

[<Measure>]
type terminal =
    static member string(value: string) : string<terminal> = Unsafe.cast value
[<Measure>]
type utf8 =
    static member string(value: string) : bytes<utf8> =
        Encoding.UTF8.GetBytes value |> Unsafe.cast
    static member terminal(value: string<terminal>) : bytes<utf8> =
        UMX.untag value |> Encoding.UTF8.GetBytes |> Unsafe.cast
type Hasher with
    static member Hash(input: bytes<utf8>) = UMX.untag input |> Hasher.Hash
let scheme = terminal.string "http"
let schemeUtf8 = utf8.terminal scheme
let schemeHash = Hasher.Hash schemeUtf8

let nilTerminal: bytes<utf8> = utf8.string String.Empty
let utf8Terminals = ResizeArray<bytes<utf8>>()


[<Measure>]
type terminalID


let terminalIDs = Generic.Dictionary<Hash, int64<terminalID>>()

utf8Terminals.Add nilTerminal

type terminal with

    static member ID(utf8Terminal: bytes<utf8>) : int64<terminalID> =
        let hash = Hasher.Hash utf8Terminal

        match terminalIDs.TryGetValue hash with
        | true, existingId -> existingId

        | false, _ ->
            let newId = int64 utf8Terminals.Count |> Unsafe.cast<int64, int64<terminalID>>

            utf8Terminals.Add utf8Terminal
            terminalIDs.Add(hash, newId)

            newId

let first = utf8.string "http"
let second = utf8.string "https"

let firstId = terminal.ID first
let secondId = terminal.ID second

printfn "%b" (firstId = secondId)
// true
