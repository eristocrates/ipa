#load @"D:\https\com\github\eristocrates\ipa\slnx\Doxa\Aletheia\repl.fsx"

open Doxa.Aletheia
open Doxa.Aletheia.Provided
open Persistence.RocksDB
open Persistence.RocksID
open Extensions.Task
open Extensions.Text
open ResourceDescriptionFramework.Terms
open ResourceDescriptionFramework.Terms.VocabularyNamespace


open System
open System.Reflection
open FSharp.Quotations
open FSharp.Reflection
open System
open System.Collections
open System.IO
open System.Linq
open System.Reflection
open System.Runtime
open System.Runtime.CompilerServices
open System.Runtime.InteropServices
open System.Text
open System.Text.RegularExpressions
open System.Threading
open Microsoft.FSharp.Linq.RuntimeHelpers
open Microsoft.FSharp.Quotations

open System.Threading.Tasks
open System.ComponentModel
open System.ComponentModel.Design.Serialization
open System.Xml


open ShapeSifter
open TypeShape
open TypeEquality
open TypeShape.Core
open CaseConverter
open Fabulous
open Fantomas
open Fantomas.Core
open FSharp
open FSharp.Compiler.CodeAnalysis
open FSharp.Compiler.Symbols
open FSharp.Compiler.Syntax
open FSharp.Compiler.SyntaxTrivia
open FSharp.Compiler.Xml
open FSharp.Formatting.CodeFormat
open FSharp.Formatting.Literate
open FSharp.Formatting.Literate.Evaluation
open FSharp.Formatting.Markdown
open FSharp.ViewEngine
open Humanizer
open Ionide.ProjInfo
open LitXml
open Markdig.Helpers
open Markdig.Parsers
open Markdig.Renderers.Normalize
open Markdig.Syntax
open Markdig.Syntax.Inlines
open Mono.Reflection
open Spectre.Console
open VDS.RDF
open VDS.RDF.Nodes
open VDS.RDF.Parsing
open VDS.RDF.Parsing.Handlers
open FSharp.HashCollections
open Blake3
open Microsoft.FSharp.Quotations

module FSharpLiteral = FSharp.Literals.Literal
module TType = ShapeSifter.Patterns
(*
*)
#r @"D:\https\com\github\eristocrates\ipa\slnx\Doxa\TypeProvider\bin\Release\net10.0\TypeProvider.dll"
open Doxa.Aletheia.Provided

Probe.Value
Probe.Greeting

let connection = Connection("hello")
connection.connectionString

let ten = Type10("ten")
ten.data
ten.InstanceProperty
ten.InstanceMethod(1)
Type10.StaticProperty
Type10.NestedType.Message

type PhoneNumberRegex = RegexTyped<typeName = "PhoneNumber", pattern = """(?:\(?(?<area>\d{3})\)?[-.\s]?)(?<prefix>\d{3})[-.\s]?(?<line>\d{4})$""">
let phoneNumber = PhoneNumberRegex.Match "555-867-5309"
phoneNumber.prefix


module info = 
    let csv = FileInfo @"D:\https\com\github\eristocrates\ipa\slnx\Doxa\Aletheia\info.csv"
info.csv

type CsvFile(filename) =
    // Cache the sequence of all data lines (all lines but the first)
    let header = File.ReadAllLines(filename) |> Seq.item 0 |> _.Split(',')
    let data =
        seq {
            for line in File.ReadAllLines(filename) |> Seq.skip 1 ->
                line.Split(',') |> Array.map float
        }
        |> Seq.cache
    member _.Header = header
    member _.Data = data
let RowDefinition = TypeDefinition.erasedType<float array> "Doxa.Aletheia.Provided" "Row"
let MiniCsvDefinition = TypeDefinition.erasedType<obj> "Doxa.Aletheia.Provided" "MiniCsv"
(*

[<ReflectedDefinition(true)>]
let MiniCsvParameters (filePath: string) =
*)
// TODO  figure out how to make the parameters for MiniCsv from the tutorial
// TODO figure out how to create erased type measures

module commonplace =
    let _namespace = VocabularyNamespace.personal "commonplace"
// let quotedNamespace = CodeQuotation.lift commonplace._namespace
module dbug =
    let _namespace = VocabularyNamespace.personal "dbug"
    let Alice = _namespace.prefix "Alice" |> NamedIndividualIri
    let knows = _namespace.prefix "knows" |> IriPredicate
    let Bob = _namespace.prefix "Bob" |> NamedIndividualIri

let blank = 
    AnonymousIndividualBNode {
        BNode.Mint("dbug") with localIdentifier = Some "blank"
    }
let trueBool = "true" ^^ xsd.boolean
let trueString = "true" ^^ xsd.string

let exampleGraph = 
    {
        context = Some dbug._namespace.namespaceIri
        normativeTriples = 
            seq {
                dbug.Alice --/dbug.knows/-> dbug.Bob
                blank --/dbug.knows/-> dbug.Alice
            } |> HashSet.ofSeq
    }

let ntriples = NTriples.ntriplesDoc exampleGraph
let path = Path.GetTempFileName()
File.WriteAllLines(path, ntriples)

let rdfGraph =  RDFSharp.Model.RDFGraph.FromFile (RDFSharp.Model.RDFModelEnums.RDFFormats.NTriples, path)
File.Delete(path)

rdfGraph.ToTurtle "D:\https\com\github\eristocrates\ipa\slnx\Doxa\Aletheia\scratch.ttl"
