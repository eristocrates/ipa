(*
#r "fsproj: ../SharedKernel/SharedKernel.fsproj"
fsi.PrintLength <- 10
fsi.PrintSize <- 2000
fsi.ShowDeclarationValues <- true
*)
module Doxa.Aletheia.Clipboard

open System

type TextCopy.Clipboard with
    member this.clip(text: string) = this.SetText text

    member this.clip(lines: #seq<string>) =
        lines |> String.concat "\n" |> this.SetText

type String with
    static member Clipboard = new TextCopy.Clipboard()
    member this.clip = String.Clipboard.clip this
