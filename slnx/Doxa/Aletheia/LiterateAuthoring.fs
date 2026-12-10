module Doxa.Aletheia.Authoring.Literate

open Doxa.Aletheia
open Extensions.Ast


open Fantomas.Core
open Fantomas.Core.SyntaxOak
open FSharp.Compiler.Syntax
open FSharp.Formatting.CodeFormat
open FSharp.Formatting.Literate
open FSharp.Formatting.Literate.Evaluation
open FSharp.Formatting.Markdown
open Markdig.Helpers
open Markdig.Parsers
open Markdig.Renderers.Normalize
open Markdig.Syntax
open Markdig.Syntax.Inlines
open System
open System.IO
open System.Runtime.CompilerServices
open System.Runtime.InteropServices

// | CommentOnSingleLine of string
// | CommentOnSingleLineWithLeadingNewlines of newlines: int * comment: string
// | LineCommentAfterSourceCode of comment: string
// | BlockComment of comment: string * newlineBefore: bool * newlineAfter: bool

module comment =
    let block (text: string) =
        sprintf "(**\n%s\n*)" (text.TrimEnd([| '\r'; '\n' |]))

    module singleLine =
        let value (text: string) = sprintf "(*** %s ***)" text
        let keyValue (key: string) (value: string) = sprintf "(*** %s: %s ***)" key value

    let hide = singleLine.value "hide"
    let raw = singleLine.value "raw"

    let defineSnippet (snippetName: string) =
        singleLine.keyValue "define" snippetName

    let includeSnippet (snippetName: string) =
        singleLine.keyValue "include" snippetName

    module include_value =
        let value (value: string) =
            singleLine.keyValue "include-value" value

        let numbers = value "numbers"

    let include_it = singleLine.value "include-it"

module condition =
    let value (value: string) =
        comment.singleLine.keyValue "condition" value

    let prepare = value "prepare"
    let ipynb = value "ipynb"
    let tex = value "tex"
    let html = value "html"
