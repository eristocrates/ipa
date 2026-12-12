#load "repl.fsx"



open Doxa.Aletheia
open Persistence.RocksDB
open Persistence.RocksID
open Extensions.Task
open ResourceDescriptionFramework.Terms
open ResourceDescriptionFramework.Terms.VocabularyNamespace

open System
open System.IO
open System.Threading
open System.Threading.Tasks
open Spectre.Console
open VDS.RDF
open VDS.RDF.Parsing
open VDS.RDF
open VDS.RDF.Parsing
open VDS.RDF.Parsing.Handlers
open VDS.RDF.Nodes


rocksdb.catchUpWithPrimary()

let exampleTerm =
    iriref "http://www.w3.org/1999/02/22-rdf-syntax-ns#type"

exampleTerm.lexicalForm
exampleTerm.IriID

rocksdb.tryPrimary() |> Option.isNone
let httpDirectory = DirectoryInfo "D:\http"
let httpsDirectory = DirectoryInfo "D:\https"

let ttlFiles =
    Array.concat
        [| httpDirectory.GetFiles("*.ttl", SearchOption.AllDirectories)
           httpsDirectory.GetFiles("*.ttl", SearchOption.AllDirectories) |]
    |> Array.filter (fun file -> (file.FullName.Contains(@"22-rdf-syntax-ns")))
           (*
    |> Array.filter (fun file -> not (file.FullName.StartsWith(@"D:\https\com\github\eristocrates")))
    |> Array.filter (fun file -> not (file.FullName.Contains(@"\src\test")))
    |> Array.filter (fun file -> not (file.FullName.Contains(@"-test-")))
    |> Array.filter (fun file -> not (file.FullName.Contains(@"\tests")))
    |> Array.filter (fun file -> not (file.FullName.Contains(@"\examples")))
           *)
    |> Array.sortBy (fun file -> file.Length)

ttlFiles
let internErrors = ResizeArray<FileInfo * exn>()
let cancellationSource = new CancellationTokenSource()
rocksdb.enableAuthoring()

let internTurtleFilesTask =

    cancellationSource.Token
    |> TrackedTask.progress (fun progressContext ->
        { taskDescription = "Intern iris from turtle files"
          taskItems = ttlFiles }
        |> TrackedTask.inContext progressContext None (fun filesProgress ttlFile ->

            cancellationSource.Token.ThrowIfCancellationRequested()

            let collector = IriStringCollector()
            collector.BaseUri <- Uri(ttlFile.FullName)

            try
                TurtleParser().Load(collector, ttlFile.FullName)

                let iris =
                    { taskDescription = $"{collector.IriStrings.Length} iris from {ttlFile.FullName}"
                      taskItems = collector.IriStrings }
                    |> TrackedTask.inContext progressContext (Some filesProgress) (fun _ iriString ->
                        cancellationSource.Token.ThrowIfCancellationRequested()
                        iriref iriString)

                collector.NamespaceMap :?> NamespaceMapper, iris

            with err ->
                internErrors.Add(ttlFile, err)
                collector.NamespaceMap :?> NamespaceMapper, Array.singleton VocabularyNamespace.rdf.nil))
rocksdb.closeAuthoring()

(*
internTurtleFilesTask.Status
internTurtleFilesTask.Exception
ttlFiles[6].FullName
cancellationSource.Cancel()
*)



(*
let namespaceMap, iris = internTurtleFilesTask.Result[0]

let lexical (form: string) = Lexical.form.intern form

let schemaIris =
    let schema = lexical "schema"
    iris |> Array.filter (fun iri -> iri.RegistrableLabelID = Some schema)


schemaIris.Length

let errorLines =
    internErrors
    |> Seq.sortBy (fun (file, err) -> err.Message)
    |> Seq.map (fun (file, err) -> $"\n{file.FullName} :\n\t{err.Message}")

File.WriteAllLines("internErrors.txt", errorLines)

*)
