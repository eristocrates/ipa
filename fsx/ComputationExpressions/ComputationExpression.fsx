// https://fsharpforfunandprofit.com/posts/computation-expressions-intro/
open System
// https://fsharpforfunandprofit.com/posts/computation-expressions-intro/#computation-expressions-in-practice

let log p = printfn "expression is %A" p
(*
let loggedWorkflow =
    let x = 42
    log x
    let y = 43
    log y
    let z = x + y
    log z
    //return
    z

*)


type LoggingBuilder() =

    let logValue (value: 'ValueType) : unit = printfn "expression is %A" value

    member _.Bind(value: 'ValueType, processValue: 'ValueType -> 'OutputType) : 'OutputType =

        logValue value
        processValue value

    member _.Return(value: 'ValueType) : 'ValueType = value
    member _.ReturnFrom(value: 'ValueType) = sprintf "expression is %A" value


let logger = new LoggingBuilder()
let loggedWorkflow =
    logger {
        let! x = 42
        let! y = 43
        let! z = x + y
        return! z
    }

let divideBy bottom top =
    if bottom = 0 then None else Some(top / bottom)
(*
let divideByWorkflow init x y z =
    let a = init |> divideBy x
    match a with
    | None -> None  // give up
    | Some a' ->    // keep going
        let b = a' |> divideBy y
        match b with
        | None -> None  // give up
        | Some b' ->    // keep going
            let c = b' |> divideBy z
            match c with
            | None -> None  // give up
            | Some c' ->    // keep going
                //return
                Some c'
*)


type MaybeBuilder() =

    member this.Bind(maybeValue: 'ValueType option, processValue: 'ValueType -> 'OutputType option) =
        match maybeValue with
        | None -> None
        | Some value -> processValue value

    member this.Return(value: 'ValueType) = Some value

let maybe = new MaybeBuilder()
let divideByWorkflow dividend firstDivisor secondDivisor thirdDivisor =
    maybe {
        let! firstQuotient = dividend |> divideBy firstDivisor
        let! secondQuotient = firstQuotient |> divideBy secondDivisor
        let! thirdQuotient = secondQuotient |> divideBy thirdDivisor
        return thirdQuotient
    }
let good = divideByWorkflow 12 3 2 1
let bad = divideByWorkflow 12 3 0 1


let map1 = [ ("1", "One"); ("2", "Two") ] |> Map.ofList
let map2 = [ ("A", "Alice"); ("B", "Bob") ] |> Map.ofList
let map3 = [ ("CA", "California"); ("NY", "New York") ] |> Map.ofList
(*
let multiLookup key =
    match map1.TryFind key with
    | Some result1 -> Some result1   // success
    | None ->   // failure
        match map2.TryFind key with
        | Some result2 -> Some result2 // success
        | None ->   // failure
            match map3.TryFind key with
            | Some result3 -> Some result3  // success
            | None -> None // failure

*)




type OrElseBuilder() =
    member this.ReturnFrom(value: 'ValueType) = value
    member this.Combine(maybeValue: 'ValueType option, maybeAlternativeValue: 'ValueType option) =
        match maybeValue with
        | Some _ -> maybeValue // a succeeds -- use it
        | None -> maybeAlternativeValue // a fails -- use b instead
    member this.Delay(unitValue: unit -> 'ValueType) = unitValue ()

let orElse = new OrElseBuilder()

let multiLookup key =
    orElse {
        return! map1.TryFind key
        return! map2.TryFind key
        return! map3.TryFind key
    }
multiLookup "A" |> printfn "Result for A is %A"
multiLookup "CA" |> printfn "Result for CA is %A"
multiLookup "X" |> printfn "Result for X is %A"
