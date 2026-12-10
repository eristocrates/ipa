#load "repl.fsx"


open Doxa.Aletheia
open Authoring.Markdown
open Authoring.Literate
open Extensions.Text
open Extensions.Markdown
open Extensions.Ast
open Extensions.Xml


open Fabulous.AST
open Fantomas.Core
open Fantomas.Core.SyntaxOak
open FSharp.Compiler.CodeAnalysis
open FSharp.Compiler.Symbols
open FSharp.Compiler.Syntax
open FSharp.Compiler.Text
open FSharp.Formatting.CodeFormat
open FSharp.Formatting.Literate
open FSharp.Formatting.Literate.Evaluation
open FSharp.Formatting.Markdown
open Humanizer
open System
open System.IO
open System.Runtime.CompilerServices
open System.Runtime.InteropServices

let sourceFilePath = Path.Combine(__SOURCE_DIRECTORY__, __SOURCE_FILE__)

let docsFilePath =
    Path.Combine(Path.GetDirectoryName sourceFilePath, "docs", __SOURCE_FILE__)

let checkedFile = FSharpChecker.CheckFile sourceFilePath
let cref: Map<string, string> = checkedFile.MapCodeReferences()
let oak = Oak.source sourceFilePath

let implicitConstructor =
    oak.findSuccedent<ImplicitConstructorNode> () |> Option.get

module md = markdown
md.document { md.h1 { "Doxa.Aletheia.UnitsOfMeasure" } }
// |> oak.MarkdownComment
// TODO change commenting to address antecedent vs succedent, and source code constructs like succedent module or antecedent memebr

module Unsafe =

    let inline cast<'From, 'To> (value: 'From) : 'To =
#if !FABLE_COMPILER
        (# "" value : 'To #)
#else
        unbox<'To> value
#endif

[<MeasureAnnotatedAbbreviation>]
type string<[<Measure>] 'Measure> = string

[<MeasureAnnotatedAbbreviation>]
type bytearray<[<Measure>] 'Measure> = byte array

type UMX =
    static member inline tag<[<Measure>] 'Measure>(value: string) : string<'Measure> = Unsafe.cast value
    static member inline untag<[<Measure>] 'Measure>(value: string<'Measure>) : string = Unsafe.cast value

    static member inline cast<[<Measure>] 'From, [<Measure>] 'To>(literal: string<'From>) : string<'To> =
        Unsafe.cast literal



    static member inline untag<[<Measure>] 'Measure>(value: bytearray<'Measure>) : byte[] = Unsafe.cast value

    static member inline untag<[<Measure>] 'Measure>(value: uint64<'Measure>) : uint64 = Unsafe.cast value


    static member inline cast<[<Measure>] 'From, [<Measure>] 'To>(value: uint64<'From>) : uint64<'To> =
        Unsafe.cast value

File.WriteAllText(docsFilePath, oak.fantomasText)
