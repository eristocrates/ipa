module Doxa.Aletheia.Extensions.Path

open Doxa.Aletheia
open Doxa.Aletheia.UnitsOfMeasure


open System
open System.IO
open System.Text
open System.Collections


open AngleSharp.Html

type FileInfo with
    member this.stem = Path.GetFileNameWithoutExtension this.Name
    member this.stemPath = Path.Combine(this.DirectoryName, this.stem)

type DriveInfo with
    static member byLetter =
        DriveInfo.GetDrives()
        |> Array.map (fun hardDrive -> hardDrive.Name[0], hardDrive)
        |> Map.ofArray

    static member preferredDrive =
        match DriveInfo.byLetter.TryFind 'D' with
        | Some drive -> drive
        | None -> DriveInfo.byLetter['C']

module FileName =

    let private invalidCharacters =
        Generic.HashSet<char>(Path.GetInvalidFileNameChars())

    let private encodeRune (rune: Rune) =
        let name = HtmlEntityProvider.ReverseResolver.GetName(rune.ToString())

        if isNull name then
            sprintf "U+%04X" rune.Value
        else
            "&" + name

    let encode (value: string) =
        let result = StringBuilder()

        for rune in value.EnumerateRunes() do
            let mustEncode =
                rune.Value = int '&'
                || rune.Value = int '+'
                || (rune.IsBmp && invalidCharacters.Contains(char rune.Value))

            if mustEncode then
                result.Append(encodeRune rune) |> ignore
            else
                result.Append(rune.ToString()) |> ignore

        result.ToString()
(*
module Path =

    let private parse (absolute: bool) (extensioned: bool) (value: string) =

        if String.IsNullOrWhiteSpace value then
            invalidArg (nameof value) "Path cannot be empty."

        let result =
            if absolute then
                if not (System.IO.Path.IsPathFullyQualified value) then
                    invalidArg (nameof value) "Expected an absolute path."

                System.IO.Path.GetFullPath value
            else
                if System.IO.Path.IsPathRooted value then
                    invalidArg (nameof value) "Expected a relative path."

                System.IO.Path.GetFullPath(value, Environment.CurrentDirectory) |> ignore

                value

        if System.IO.Path.HasExtension result <> extensioned then
            invalidArg
                (nameof value)
                (if extensioned then
                     "Expected an extensioned path."
                 else
                     "Expected an extensionless path.")

        result

    module Absolute =

        [<Measure>]
        type extensioned =
            static member parse(value: string) : string<extensioned> = parse true true value |> Unsafe.cast

        [<Measure>]
        type extensionless =
            static member parse(value: string) : string<extensionless> = parse true false value |> Unsafe.cast

    module Relative =

        [<Measure>]
        type extensioned =
            static member parse(value: string) : string<extensioned> = parse false true value |> Unsafe.cast

        [<Measure>]
        type extensionless =
            static member parse(value: string) : string<extensionless> = parse false false value |> Unsafe.cast

type Uri with
    static member ofPath(path: string<Path.Absolute.extensioned>) = Uri(UMX.untag path)
*)
