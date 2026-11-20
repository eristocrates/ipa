#load "repl.fsx"

open Doxa.Aletheia.Authoring.Markdown
open Doxa.Aletheia.Clipboard

open System
open System.IO
open FSharp.Formatting.Literate
open FSharp.Formatting.Markdown
open FSharp.Formatting.Literate.Evaluation
open FSharp.Compiler.Syntax

let markdownExperiment =
    markdown {
        h1 {
            "An Experiment in "
            strong { "Literate F#" }
        }

        paragraph {
            "This document is simultaneously: "
            emphasis { "F# computation expressions" }
            "."
        }

        h2 { "References" }

        paragraph {
            "Consult the "
            link "https://spec.commonmark.org/0.31.2/" { "CommonMark specification" }
            "."
        }

        h2 { "Examples" }

        bulletList {
            paragraph {
                "Inline code: "
                codeSpan "let result = 42"
            }

            "An example containing a nested list."

            numberedList {
                "First nested item"
                "Second nested item"
            }
        }


        quote { paragraph { "This paragraph belongs to a block quotation." } }

        fencedCode
            "fsharp"
            """
let numbers = [ 1 .. 10 ]
let total = List.sum numbers
"""

        thematicBreak ()

        paragraph {
            "The final paragraph begins here."
            hardBreak ()
            "This text follows a hard line break."
        }
    }




module comment =
    let multiLine (text: string) =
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

let clipMarkdown (text: string) =
    text |> comment.multiLine |> String.Clipboard.clip

module condition =
    let value (value: string) =
        comment.singleLine.keyValue "condition" value

    let prepare = value "prepare"
    let ipynb = value "ipynb"
    let tex = value "tex"
    let html = value "html"


markdown {
    h1 { "First-level heading" }

    paragraph {
        "Some more documentation using "
        codeSpan "Markdown"
        "."
    }
}
|> _.asString
|> comment.multiLine
|> String.Clipboard.clip


(**
# First-level heading

Some more documentation using `Markdown`.
*)
let helloWorld () = printfn "Hello world!"

markdown {
    h2 { "Second-level heading" }
    paragraph { "With some more documentation" }
}
|> _.asString
|> comment.multiLine
|> String.Clipboard.clip

(**
## Second-level heading

With some more documentation
*)
let numbers = [ 0..99 ]
(*** include-value: numbers ***)
// comment.include_value.numbers.clip
List.sum numbers
(*** include-it ***)
// comment.include_it.clip

let fsxPath =
    "D:\https\com\github\eristocrates\ipa\slnx\Doxa\Aletheia\Experiment.fsx"

let htmlPath = Path.ChangeExtension(fsxPath, ".html")
let mdPath = Path.ChangeExtension(fsxPath, ".md")


let literateDocument =
    Literate.ParseAndCheckScriptFile(fsxPath, onError = eprintfn "%s")

do
    use evaluator = new FsiEvaluator()
    Literate.ConvertScriptFile(fsxPath, output = mdPath, outputKind = OutputKind.Markdown, fsiEvaluator = evaluator)

File.WriteAllText(htmlPath, Literate.ToHtml(literateDocument))

#r @"C:\Program Files\dotnet\sdk\10.0.201\FSharp\FSharp.Compiler.Service.dll"

open System.IO
open FSharp.Compiler.CodeAnalysis
open FSharp.Compiler.Syntax
open FSharp.Compiler.Text

let sourcePath = Path.Combine(__SOURCE_DIRECTORY__, "Example.fsx")

let sourceText = File.ReadAllText(sourcePath) |> SourceText.ofString

let checker = FSharpChecker.Create()

let projectOptions, _ =
    checker.GetProjectOptionsFromScript(sourcePath, sourceText)
    |> Async.RunSynchronously

let parsingOptions, _ = checker.GetParsingOptionsFromProjectOptions(projectOptions)

let parseResult =
    checker.ParseFile(sourcePath, sourceText, parsingOptions)
    |> Async.RunSynchronously

let (ParsedInput.ImplFile syntaxTree) = parseResult.ParseTree
let (SynModuleOrNamespace (decls = declarations)) = syntaxTree.Contents[0]
let (SynModuleDecl.Let (bindings = letBindings)) = declarations[0]
let (SynBinding (headPat = letPattern)) = letBindings[0]
let (SynPat.Named (ident = letIdent)) = letPattern
let (SynIdent (letIdentifier, _)) = letIdent
letIdentifier.idText

let (SynBinding (valData = bindingData)) = letBindings[0]
bindingData
sourceText.GetSubTextFromRange  declarations[0].Range
