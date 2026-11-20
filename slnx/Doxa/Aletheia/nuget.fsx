#time on
fsi.PrintLength <- 10
fsi.PrintSize <- 100
fsi.ShowDeclarationValues <- true
// For more information see https://aka.ms/fsharp-console-apps
open System
open System.Linq

open System.IO
open System.Threading
open System.Threading.Tasks

#r "nuget: NuGet.Protocol"
#r "nuget: TextCopy"
#r "nuget: FSharp.Control.TaskSeq "

open NuGet
open NuGet.Common
open NuGet.Protocol
open NuGet.Protocol.Core.Types
open NuGet.Packaging.Core
open FSharp.Data
open TextCopy
open NuGet.Protocol.Core.Types
open FSharp.Control

type String with
    static member Clipboard = new Clipboard()

type Clipboard with
    member this.clip(text: string) = this.SetText text

    member this.clip(lines: #seq<string>) =
        lines |> String.concat "\n" |> this.SetText

let cancellationSource = new CancellationTokenSource()

type SourceRepository with
    member this.ResourceTypes =
        Repository.Provider.GetCoreV3()
        |> Seq.map (fun provider -> provider.Value.ResourceType)
        |> Seq.distinct
        |> Seq.choose (fun resourceType ->

            let GetResourceAsync =
                typeof<SourceRepository>.GetMethods()
                |> Array.find (fun methodInfo -> methodInfo.Name = "GetResourceAsync")

            let methodInfo = GetResourceAsync.MakeGenericMethod([| resourceType |])

            let task = methodInfo.Invoke(this, [||]) :?> System.Threading.Tasks.Task

            task.GetAwaiter().GetResult()

            let resource = task.GetType().GetProperty("Result").GetValue(task)

            if isNull resource then None else Some resourceType)
        |> Seq.sortBy (fun resourceType -> resourceType.Name)
        |> Seq.toArray

type PackageQuery =
    { searchTerm: string
      id: string list
      packageid: string list
      version: string list
      title: string list
      tags: string list
      author: string list
      description: string list
      summary: string list
      owner: string list }

    static member term(term: string) =
        { searchTerm = term
          id = []
          packageid = []
          version = []
          title = []
          tags = []
          author = []
          description = []
          summary = []
          owner = [] }

    member this.asString =
        List.concat
            [ this.id |> List.map (fun value -> $"id:{value}")
              this.packageid |> List.map (fun value -> $"packageid:{value}")
              this.version |> List.map (fun value -> $"version:{value}")
              this.title |> List.map (fun value -> $"title:{value}")
              this.tags |> List.map (fun value -> $"tags:{value}")
              this.author |> List.map (fun value -> $"author:{value}")
              this.description |> List.map (fun value -> $"description:{value}")
              this.summary |> List.map (fun value -> $"summary:{value}")
              this.owner |> List.map (fun value -> $"owner:{value}") ]
        |> List.insertAt 0 this.searchTerm
        |> String.concat " "

type PackageSearchResource with
    member this.query(packageSearch: PackageQuery) =

        let pageSize = 1000
        let maxSkip = 3000

        task {
            let! results =
                seq {

                    for skip in 0..pageSize..maxSkip do

                        let search =
                            this.SearchAsync(
                                packageSearch.asString,
                                SearchFilter(includePrerelease = true),
                                skip, // skip
                                pageSize, // take
                                NullLogger.Instance,
                                cancellationSource.Token
                            )

                        search

                }
                |> Task.WhenAll

            return results |> Seq.collect id |> Seq.toArray
        }




let cacheContext = new SourceCacheContext()

type DependencyInfoResource with
    member this.query(package: IPackageSearchMetadata) =

        task {
            let! results =
                this.ResolvePackages(package.Identity.Id, cacheContext, NullLogger.Instance, cancellationSource.Token)

            return results |> Seq.toArray
        }

type IPackageSearchMetadata with
    member this.tryDescription =
        match this.Description with
        | "Package Description" -> None
        | description -> Some description

module nuget =
    let serviceIndex = "https://api.nuget.org/v3/index.json"
    let repository = Repository.Factory.GetCoreV3(serviceIndex)

    module package =
        let search =
            repository.GetResourceAsync<NuGet.Protocol.Core.Types.PackageSearchResource>().Result

        let dependency =
            repository.GetResourceAsync<NuGet.Protocol.Core.Types.DependencyInfoResource>().Result

    let hashDirective (metadata: IPackageSearchMetadata) = $"#r \"nuget: {metadata.Identity.Id}\""

    let description (metadata: IPackageSearchMetadata) =
        $"{metadata.Identity.Id}\n\t\t{metadata.Description}\n\n"

let packageQuery = //PackageSearch.term $"FSharp.Core"

    { PackageQuery.term "FSharp.Core" with
        title = [ "FSharp.Core" ] }

let packageSearch = nuget.package.search.query packageQuery

(*
searchResults |> Array.map nuget.hashDirective |> String.Clipboard.clip
searchResults |> Array.filter (fun result -> result.tryDescription.IsSome) |> Array.map nuget.description |> Array.sort |> String.Clipboard.clip
searchResults |> Array.filter (fun result -> result.tryDescription.IsNone) |> Array.map (fun result -> result.Title) |> Array.sort |> String.Clipboard.clip
*)
printfn "%A" packageSearch.Result[0].Identity
let fsharpCore = packageSearch.Result.[0]
let dependencyInfo = nuget.package.dependency.query fsharpCore

let dependencygroupedInfo =
    dependencyInfo.Result
    |> Array.filter (fun info -> info.DependencyGroups.Count() > 0)

dependencygroupedInfo[0]

let ecsPackages =
    packageSearch
    |> Seq.filter (fun package -> package.Tags.Contains("Sage.fs"))
    |> Seq.toArray

ecsPackages[0]

packageSearch
|> Seq.collect (fun package -> package.Tags.Split(',', StringSplitOptions.TrimEntries))
|> Seq.distinct
|> Seq.sort
|> String.Clipboard.clip
