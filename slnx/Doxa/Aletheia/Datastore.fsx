// For more information see https://aka.ms/fsharp-console-apps

open System.Buffers.Binary
open System
open System.Xml
open System.Xml.Linq
open System.Buffers
open System.Collections
open System.Globalization
open System.IO
open System.Linq
open System.Runtime.CompilerServices
open System.Text
open System.Text.RegularExpressions
open System.Threading
open System.Threading.Tasks
open FSharp.NativeInterop
open Microsoft.FSharp.Reflection

#r "nuget: Antlr4.Runtime"
#r "nuget: Apache.Arrow"
#r "nuget: Blake3"
#r "nuget: FSharp.Collections.ParallelSeq"
#r "nuget: FSharp.HashCollections"
#r "nuget: GCore.Antlr.Grammers.Iri"
#r "nuget: LitXml"
#r "nuget: Nerdbank.MessagePack"
#r "nuget: ParquetSharp"
#r "nuget: TextCopy"
#r "nuget: Nager.PublicSuffix"
#r "nuget: dotNetRdf"
#r "nuget: AngleSharp"
#r "nuget: Spectre.Console"
#r "nuget: RocksDB"
#r "nuget: FSharp.Span.Utils"
#r "nuget: Humanizer"
#r "nuget: NLanguageTag"

open Humanizer
open Antlr4.Runtime
open Antlr4.Runtime.Misc
open Apache.Arrow
open Apache.Arrow.Types
open Blake3
open GCore.Antlr.Grammers.Iri
open LitXml
open Nerdbank.MessagePack
open ParquetSharp
open PolyType
open PolyType.ReflectionProvider
open Nager.PublicSuffix
open VDS.RDF
open VDS.RDF.Parsing
open VDS.RDF
open VDS.RDF.Parsing
open VDS.RDF.Parsing.Handlers
open VDS.RDF.Nodes
open AngleSharp.Html
open Spectre.Console
open RocksDbSharp
open VDS.RDF.Query.Algebra
open FSharp.Span.Utils


#r "nuget: Spectre.Console"

open Spectre.Console



let cancellationSource = new CancellationTokenSource()

type TrackedTask<'InputType> =
    { taskDescription: string
      taskItems: 'InputType seq }

module TrackedTask =
    let console =
        let taskDescriptionColumn = TaskDescriptionColumn()
        taskDescriptionColumn.Alignment <- Justify.Left

        AnsiConsole
            .Progress()
            .Columns(
                [|

                   RemainingTimeColumn() :> ProgressColumn
                   ProgressBarColumn() :> ProgressColumn
                   PercentageColumn() :> ProgressColumn
                   ElapsedTimeColumn() :> ProgressColumn
                   taskDescriptionColumn :> ProgressColumn


                   |]
            )

    let inline progress<'OutputType> (progressFunction: ProgressContext -> 'OutputType seq) =

        Task.Run(
            Func<'OutputType seq>(fun () -> console.Start(Func<ProgressContext, 'OutputType seq> progressFunction)),
            cancellationSource.Token
        )


    let inline inContext
        (context: ProgressContext)
        (before: ProgressTask option)
        (operation: ProgressTask -> 'InputType -> 'OutputType)
        (trackedTask: TrackedTask<'InputType>)
        : 'OutputType seq =

        let maxValue = float (max 1 (trackedTask.taskItems.Count()))

        let progress =
            match before with
            | None -> context.AddTask(trackedTask.taskDescription, maxValue = maxValue)
            | Some referenceTask ->
                context.AddTaskBefore(trackedTask.taskDescription, referenceTask, maxValue = maxValue)

        try
            let results =
                trackedTask.taskItems
                |> Seq.map (fun item ->
                    let result = operation progress item
                    progress.Increment(1.0)
                    result)
                |> Seq.toArray

            if trackedTask.taskItems.Count() = 0 then
                progress.Value <- progress.MaxValue

            results
        finally
            progress.StopTask()

let ruleProvider = new RuleProviders.SimpleHttpRuleProvider()

ruleProvider.BuildAsync().GetAwaiter().GetResult()

let domainParser: Nager.PublicSuffix.IDomainParser =
    Nager.PublicSuffix.DomainParser(ruleProvider)

let print (line: string) = Console.WriteLine line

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






type ParserRuleContext with

    member this.CharacterRange = struct (this.Start.StartIndex, this.Stop.StopIndex)

    member this.CharacterInterval = Interval.Of(this.Start.StartIndex, this.Stop.StopIndex)

    member this.LexicalForm =
        if String.IsNullOrEmpty(this.GetText()) then
            String.Empty
        else
            this.Start.InputStream.GetText(this.CharacterInterval)

type IRIParser.IriContext with

    member this.HierarchicalPart = this.ihier_part ()
    member this.Scheme = this.scheme ()

    member this.tryAuthority = this.HierarchicalPart.iauthority () |> Option.ofObj

    member this.tryHost =
        this.tryAuthority |> Option.bind (fun x -> x.ihost () |> Option.ofObj)

    member this.tryRegisteredName =
        this.tryHost |> Option.bind (fun x -> x.ireg_name () |> Option.ofObj)

    member this.tryUserInfo =
        this.tryAuthority |> Option.bind (fun x -> x.iuserinfo () |> Option.ofObj)

    member this.tryPort =
        this.tryAuthority |> Option.bind (fun x -> x.port () |> Option.ofObj)

    member this.tryIPLiteral =
        this.tryHost |> Option.bind (fun x -> x.ip_literal () |> Option.ofObj)

    member this.tryIPvFuture =
        this.tryIPLiteral |> Option.bind (fun x -> x.ip_v_future () |> Option.ofObj)

    member this.tryIPv6Address =
        this.tryIPLiteral |> Option.bind (fun x -> x.ip_v6_address () |> Option.ofObj)

    member this.tryIPv4Address =
        this.tryHost |> Option.bind (fun x -> x.ip_v4_address () |> Option.ofObj)

    member this.tryAbemptyPath = this.HierarchicalPart.ipath_abempty () |> Option.ofObj
    member this.tryAbsolutePath = this.HierarchicalPart.ipath_absolute () |> Option.ofObj
    member this.tryRootlessPath = this.HierarchicalPart.ipath_rootless () |> Option.ofObj
    member this.tryEmptyPath = this.HierarchicalPart.ipath_empty () |> Option.ofObj
    member this.tryQuery = this.iquery () |> Option.ofObj
    member this.tryFragment = this.ifragment () |> Option.ofObj


[<RequireQualifiedAccess>]
type ColumnFamily =
    | lexicalForms
    | ids
    | registeredNames
    | iriPaths
    | iriQueries
    | iris
    | literals

    member this.name = this.ToString()

    member this.idKey = $"{this.name.Singularize()}ID"

type ColumnFamilies with
    member this.add(name: string) =
        this.Add(ColumnFamilies.Descriptor(name, new ColumnFamilyOptions()))

    member this.add(options: ColumnFamilyOptions) =
        fun (name: string) -> this.Add(ColumnFamilies.Descriptor(name, options))

let columnFamilyNames =
    FSharpType.GetUnionCases typeof<ColumnFamily>
    |> Array.map (fun unionCase -> unionCase.Name)


type RocksDatabase =
    | PrimaryRocksDatabase of RocksDb
    | SecondaryRocksDatabase of RocksDb

    member this.database =
        match this with
        | PrimaryRocksDatabase database -> database
        | SecondaryRocksDatabase database -> database

    member this.columnFamily(columnFamily: ColumnFamily) =
        this.database.GetColumnFamily(columnFamily.name)


    interface IDisposable with
        member this.Dispose() = this.database.Dispose()

module RocksDatabase =

    let primary (path: string) =
        let columnFamilies = ColumnFamilies()
        columnFamilyNames |> Array.iter columnFamilies.add

        let options =
            new DbOptions()
            |> _.SetCreateIfMissing(true)
                .SetCreateMissingColumnFamilies(true)
                .IncreaseParallelism(Environment.ProcessorCount)

        RocksDb.Open(options, Path.Combine(path, "Primary"), columnFamilies)
        |> PrimaryRocksDatabase

    let secondary (path: string) =
        let columnFamilies = ColumnFamilies()
        columnFamilyNames |> Array.iter columnFamilies.add

        let options =
            new DbOptions()
            |> _.SetCreateIfMissing(true)
                .SetCreateMissingColumnFamilies(true)
                .IncreaseParallelism(Environment.ProcessorCount)

        RocksDb.OpenAsSecondary(options, Path.Combine(path, "Primary"), Path.Combine(path, "Secondary"), columnFamilies)
        |> SecondaryRocksDatabase

module rocksdb =
    let primary = RocksDatabase.primary @"F:\Persistence\RocksDB"
    let secondary = RocksDatabase.secondary @"F:\Persistence\RocksDB"

let lexicalForms = rocksdb.primary.columnFamily ColumnFamily.lexicalForms
let ids = rocksdb.primary.columnFamily ColumnFamily.ids

type Hash with
    member this.span: ReadOnlySpan<byte> = this.AsSpan()

type ColumnFamily with
    [<MethodImpl(MethodImplOptions.NoInlining)>]
    member this.nextID() =
        let key = this.idKey
        let byteCount = Encoding.UTF8.GetByteCount(key)

        let buffer =
            Span<byte>(NativePtr.stackalloc<byte> byteCount |> NativePtr.toVoidPtr, byteCount)

        let written = Encoding.UTF8.GetBytes(key.AsSpan(), buffer)

        let keyBytes: ReadOnlySpan<byte> = buffer.Slice(0, written)

        match rocksdb.primary.database.Get(keyBytes, rocksdb.primary.columnFamily ColumnFamily.ids) with
        | null -> 0UL
        | bytes when bytes.Length = 8 -> BinaryPrimitives.ReadUInt64BigEndian(bytes.AsSpan())
        | _ -> invalidOp $"Invalid identity counter for {this.name}."

type RocksDatabase with

    member this.put(key: string) =
        fun (value: string) -> fun (columnFamily: ColumnFamilyHandle) -> this.database.Put(key, value, columnFamily)

    member this.tryGet(key: string) =
        fun (columnFamily: ColumnFamilyHandle) -> this.database.Get(key, columnFamily) |> Option.ofObj

    member this.tryGet(key: Hash) =
        fun (columnFamily: ColumnFamilyHandle) -> this.database.Get(key.span, columnFamily) |> Option.ofObj

    member this.tryText(key: Hash) =
        fun (columnFamily: ColumnFamilyHandle) ->
            this.database.Get(key.span, columnFamily)
            |> Option.ofObj
            |> Option.map (fun utf8 -> Encoding.UTF8.GetString(utf8))

    member this.hasKey(key: string) =
        fun (columnFamily: ColumnFamilyHandle) ->

            this.database.HasKey(key, columnFamily)

    member this.hasKey(key: Hash) =
        fun (columnFamily: ColumnFamilyHandle) -> this.database.HasKey(key.span, columnFamily)

    member this.remove(key: string) =
        fun (columnFamily: ColumnFamilyHandle) -> this.database.Remove(key, columnFamily)

    member this.multiGet(keys: string array) =
        fun (columnFamily: ColumnFamilyHandle) ->
            let families = keys |> Array.map (fun _ -> columnFamily)
            this.database.MultiGet(keys, families)

    member this.multiGet(hashes: Hash array) =
        fun (columnFamily: ColumnFamilyHandle) ->
            let keys, families =
                hashes
                |> Array.map (fun hash -> hash.span.ToArray(), columnFamily)
                |> Array.unzip

            this.database.MultiGet(keys, families)

    member this.multiGet(keyFamilies: array<string * ColumnFamily>) =
        let keys, families = keyFamilies |> Array.unzip

        this.database.MultiGet(keys, families |> Array.map this.columnFamily)
        |> Array.filter (fun keyvalue -> keyvalue.Value <> null)



[<MethodImpl(MethodImplOptions.NoInlining)>]
let digest (text: string) (columnFamily: ColumnFamilyHandle) =

    let lengthOfBytesToAllocate = Encoding.UTF8.GetByteCount(text)

    let preAllocatedSpan =
        Span<byte>(NativePtr.stackalloc<byte> lengthOfBytesToAllocate |> NativePtr.toVoidPtr, lengthOfBytesToAllocate)

    let lengthOfBytesWritten = Encoding.UTF8.GetBytes(text.AsSpan(), preAllocatedSpan)

    let utf8: ReadOnlySpan<byte> = preAllocatedSpan.Slice(0, lengthOfBytesWritten)

    let hash = Hasher.Hash(utf8)

    if rocksdb.primary.database.HasKey(hash.span, columnFamily) then
        hash
    else
        rocksdb.primary.database.Put(hash.span, utf8, columnFamily)
        hash

let lexicalIdentityGate = obj ()

let tryIntern (hash: Hash) =

    lock lexicalIdentityGate (fun () ->

        if not (rocksdb.primary.database.HasKey(hash.span, lexicalForms)) then
            None
        else
            match rocksdb.primary.database.Get(hash.span, ids) with
            | bytes when not (isNull bytes) -> BinaryPrimitives.ReadUInt64BigEndian(bytes.AsSpan()) |> Some

            | _ ->
                let lexicalFormID = ColumnFamily.lexicalForms.nextID ()

                if lexicalFormID = UInt64.MaxValue then
                    invalidOp "lexicalFormID space exhausted."

                let lexicalFormIDSpan =
                    Span<byte>(NativePtr.stackalloc<byte> 8 |> NativePtr.toVoidPtr, 8)

                let nextIDSpan = Span<byte>(NativePtr.stackalloc<byte> 8 |> NativePtr.toVoidPtr, 8)

                BinaryPrimitives.WriteUInt64BigEndian(lexicalFormIDSpan, lexicalFormID)

                BinaryPrimitives.WriteUInt64BigEndian(nextIDSpan, lexicalFormID + 1UL)

                let lexicalFormIDKey: ReadOnlySpan<byte> = Span.op_Implicit lexicalFormIDSpan

                let nextIDValue: ReadOnlySpan<byte> = Span.op_Implicit nextIDSpan

                use batch = new WriteBatch()

                batch.Put(hash.span, lexicalFormIDKey, ids) |> ignore

                let lexicalFormValue = rocksdb.primary.database.Get(hash.span, lexicalForms)

                batch.Put(lexicalFormIDKey, lexicalFormValue, ids) |> ignore

                let nextIDText = ColumnFamily.lexicalForms.idKey

                let lengthOfBytesToAllocate = Encoding.UTF8.GetByteCount(nextIDText)

                let preAllocatedSpan =
                    Span<byte>(
                        NativePtr.stackalloc<byte> lengthOfBytesToAllocate |> NativePtr.toVoidPtr,
                        lengthOfBytesToAllocate
                    )

                let lengthOfBytesWritten =
                    Encoding.UTF8.GetBytes(nextIDText.AsSpan(), preAllocatedSpan)

                let nextIDKey: ReadOnlySpan<byte> = preAllocatedSpan.Slice(0, lengthOfBytesWritten)

                batch.Put(nextIDKey, nextIDValue, ids) |> ignore

                rocksdb.primary.database.Write(batch)

                Some lexicalFormID)

[<MethodImpl(MethodImplOptions.NoInlining)>]
let digestIntern (text: string) (columnFamily: ColumnFamilyHandle) =
    let hash = columnFamily |> digest text
    let id = tryIntern hash |> Option.get
    hash, id

let nilHash, nilID = lexicalForms |> digestIntern String.Empty

module ComplexID =

    let componentIdentityGate = obj ()

    [<MethodImpl(MethodImplOptions.NoInlining)>]
    let intern (family: ColumnFamily) (text: string) : uint64 =

        let familyTag =
            match family with
            | ColumnFamily.registeredNames -> 1uy
            | ColumnFamily.iriPaths -> 2uy
            | ColumnFamily.iriQueries -> 3uy
            | ColumnFamily.iris -> 4uy
            | ColumnFamily.literals -> 5uy
            | _ -> invalidArg (nameof family) "Expected a structured component family."

        let handle = rocksdb.primary.columnFamily family
        let hash = handle |> digest text
        let ids = rocksdb.primary.columnFamily ColumnFamily.ids

        System.Threading.Monitor.Enter(componentIdentityGate)

        try
            let lookupBuffer =
                Span<byte>(NativePtr.stackalloc<byte> 33 |> NativePtr.toVoidPtr, 33)

            lookupBuffer.[0] <- familyTag
            hash.span.CopyTo(lookupBuffer.Slice(1))

            let lookupKey: ReadOnlySpan<byte> = lookupBuffer

            match rocksdb.primary.database.Get(lookupKey, ids) with
            | existing when not (isNull existing) ->
                if existing.Length <> 8 then
                    invalidOp "Invalid component identity."

                BinaryPrimitives.ReadUInt64BigEndian(existing.AsSpan())

            | _ ->
                let id = family.nextID ()

                if id > uint64 UInt64.MaxValue then
                    invalidOp "Identity exceeds the UInt64 range."

                let idBytes = Span<byte>(NativePtr.stackalloc<byte> 8 |> NativePtr.toVoidPtr, 8)

                let nextBytes = Span<byte>(NativePtr.stackalloc<byte> 8 |> NativePtr.toVoidPtr, 8)

                BinaryPrimitives.WriteUInt64BigEndian(idBytes, id)
                BinaryPrimitives.WriteUInt64BigEndian(nextBytes, id + 1UL)

                let counterName = family.idKey
                let counterLength = Encoding.UTF8.GetByteCount(counterName)

                let counterBuffer =
                    Span<byte>(NativePtr.stackalloc<byte> counterLength |> NativePtr.toVoidPtr, counterLength)

                let written = Encoding.UTF8.GetBytes(counterName.AsSpan(), counterBuffer)

                let counterKey: ReadOnlySpan<byte> = counterBuffer.Slice(0, written)

                // Enables future ID -> Hash -> stored source retrieval.
                let reverseKey =
                    Span<byte>(NativePtr.stackalloc<byte> 10 |> NativePtr.toVoidPtr, 10)

                reverseKey.[0] <- 255uy
                reverseKey.[1] <- familyTag

                BinaryPrimitives.WriteUInt64BigEndian(reverseKey.Slice(2), id)

                let idValue: ReadOnlySpan<byte> = idBytes
                let nextValue: ReadOnlySpan<byte> = nextBytes
                let reverseLookupKey: ReadOnlySpan<byte> = reverseKey

                use batch = new WriteBatch()

                batch.Put(lookupKey, idValue, ids) |> ignore
                batch.Put(counterKey, nextValue, ids) |> ignore
                batch.Put(reverseLookupKey, hash.span, ids) |> ignore

                rocksdb.primary.database.Write(batch)
                id

        finally
            System.Threading.Monitor.Exit(componentIdentityGate)

    [<MethodImpl(MethodImplOptions.NoInlining)>]
    let findExtant (family: ColumnFamily) (source: string) : uint64 =

        let familyTag =
            match family with
            | ColumnFamily.registeredNames -> 1uy
            | ColumnFamily.iriPaths -> 2uy
            | ColumnFamily.iriQueries -> 3uy
            | ColumnFamily.iris -> 4uy
            | ColumnFamily.literals -> 5uy
            | _ -> invalidArg (nameof family) "Expected a structured identity family."

        let byteCount = Encoding.UTF8.GetByteCount(source)

        let buffer =
            Span<byte>(NativePtr.stackalloc<byte> (max 1 byteCount) |> NativePtr.toVoidPtr, byteCount)

        let written = Encoding.UTF8.GetBytes(source.AsSpan(), buffer)
        let hash = Hasher.Hash(buffer.Slice(0, written))

        let lookupBuffer =
            Span<byte>(NativePtr.stackalloc<byte> 33 |> NativePtr.toVoidPtr, 33)

        lookupBuffer.[0] <- familyTag
        hash.span.CopyTo(lookupBuffer.Slice(1))

        let lookupKey: ReadOnlySpan<byte> = lookupBuffer

        let storedID =
            rocksdb.secondary.database.Get(lookupKey, rocksdb.secondary.columnFamily ColumnFamily.ids)

        if isNull storedID || storedID.Length <> 8 then
            invalidOp $"No existing {family.name} identity for: {source}"

        let id = BinaryPrimitives.ReadUInt64BigEndian(storedID.AsSpan())

        if id > uint64 UInt64.MaxValue then
            invalidOp "Stored identity exceeds the UInt64 range."

        uint64 id

[<Measure>]
type lexicalFormID

module Lexical =

    [<Measure>]
    type form =
        static member string(value: string) : string<form> = Unsafe.cast value

    module form =

        let intern (text: string) : uint64<lexicalFormID> =
            let _, id = lexicalForms |> digestIntern text

            if id > uint64 UInt64.MaxValue then
                invalidOp "Lexical identity exceeds the UInt64 range."

            id |> uint64 |> Unsafe.cast

        [<MethodImpl(MethodImplOptions.NoInlining)>]
        let findExtant (text: string) : uint64<lexicalFormID> =

            let byteCount = Encoding.UTF8.GetByteCount(text)

            let buffer =
                Span<byte>(NativePtr.stackalloc<byte> (max 1 byteCount) |> NativePtr.toVoidPtr, byteCount)

            let written = Encoding.UTF8.GetBytes(text.AsSpan(), buffer)

            let hash = Hasher.Hash(buffer.Slice(0, written))

            let storedID =
                rocksdb.secondary.database.Get(hash.span, rocksdb.secondary.columnFamily ColumnFamily.ids)

            if isNull storedID || storedID.Length <> 8 then
                invalidOp $"Lexical form has no persisted identity: {text}"

            let id = BinaryPrimitives.ReadUInt64BigEndian(storedID.AsSpan())

            if id > uint64 UInt64.MaxValue then
                invalidOp "Lexical identity exceeds the UInt64 range."

            id |> uint64 |> Unsafe.cast

    [<Measure>]
    type utf8 =
        static member string(value: string) : bytearray<utf8> =
            Encoding.UTF8.GetBytes(value) |> Unsafe.cast

        static member form(value: string<form>) : bytearray<utf8> =
            UMX.untag value |> Encoding.UTF8.GetBytes |> Unsafe.cast


let nilForm: uint64<lexicalFormID> = Unsafe.cast nilID

type RocksDatabase with
    member this.tryText(keyID: uint64<lexicalFormID>) =
        rocksdb.secondary.database.TryCatchUpWithPrimary()
        let key = Span<byte>(NativePtr.stackalloc<byte> 8 |> NativePtr.toVoidPtr, 8)
        BinaryPrimitives.WriteUInt64BigEndian(key, uint64 keyID)

        this.database.Get(key, rocksdb.secondary.columnFamily ColumnFamily.ids)
        |> Option.ofObj
        |> Option.map (fun utf8 -> Encoding.UTF8.GetString(utf8))

    [<MethodImpl(MethodImplOptions.NoInlining)>]
    member this.tryComponentText(family: ColumnFamily, id: uint64) : string option =

        let familyTag =
            match family with
            | ColumnFamily.registeredNames -> 1uy
            | ColumnFamily.iriPaths -> 2uy
            | ColumnFamily.iriQueries -> 3uy
            | ColumnFamily.iris -> 4uy
            | ColumnFamily.literals -> 5uy
            | _ -> invalidArg (nameof family) $"{family.name} is not a structured component family."

        let reverseKey =
            Span<byte>(NativePtr.stackalloc<byte> 10 |> NativePtr.toVoidPtr, 10)

        reverseKey.[0] <- 255uy
        reverseKey.[1] <- familyTag

        BinaryPrimitives.WriteUInt64BigEndian(reverseKey.Slice(2), id)

        let reverseKeyBytes: ReadOnlySpan<byte> = Span.op_Implicit reverseKey

        let idsHandle = this.columnFamily ColumnFamily.ids

        match this.database.Get(reverseKeyBytes, idsHandle) with
        | null -> None

        | hashBytes when hashBytes.Length = 32 ->
            this.database.Get(hashBytes.AsSpan(), this.columnFamily family)
            |> Option.ofObj
            |> Option.map Encoding.UTF8.GetString

        | _ -> invalidOp "Invalid stored component hash."

[<Measure>]
type registeredNameID

module RegisteredName =


    [<Struct>]
    type Value =
        { LabelIDs: uint64<lexicalFormID>[]
          PublicSuffixLabelCount: int option }

    let intern (rawRegisteredName: string) : uint64<registeredNameID> =

        rawRegisteredName.Split([| '.' |], StringSplitOptions.None)
        |> Array.iter (Lexical.form.intern >> ignore)

        let id = ComplexID.intern ColumnFamily.registeredNames rawRegisteredName

        id |> uint64 |> Unsafe.cast

    let private tryPublicSuffixLabelCount
        (parser: Nager.PublicSuffix.IDomainParser)
        (rawLabels: string[])
        : int option =

        let hasRootDot = rawLabels.Length > 1 && rawLabels.[rawLabels.Length - 1] = ""

        let dnsLabels =
            if hasRootDot then
                rawLabels.[0 .. rawLabels.Length - 2]
            else
                rawLabels

        if
            dnsLabels.Length = 0
            || (dnsLabels |> Array.exists String.IsNullOrEmpty)
            || (dnsLabels |> Array.exists (fun label -> label.Contains('%')))
        then
            None
        else
            let idn = System.Globalization.IdnMapping()

            let normalized =
                try
                    dnsLabels
                    |> Array.map (fun label -> idn.GetAscii(label).ToLowerInvariant())
                    |> Some
                with :? ArgumentException ->
                    None

            match normalized with
            | None -> None

            | Some normalizedLabels ->
                let dnsName = String.Join(".", normalizedLabels)
                let domainInfo = parser.Parse(dnsName)

                if isNull domainInfo || String.IsNullOrEmpty(domainInfo.TopLevelDomain) then
                    None
                else
                    let suffixLabels =
                        domainInfo.TopLevelDomain.Split([| '.' |], StringSplitOptions.None)

                    let count = suffixLabels.Length
                    let beginning = normalizedLabels.Length - count

                    if beginning < 0 then
                        None
                    else
                        let matches =
                            Array.forall2
                                (fun expected actual ->
                                    String.Equals(expected, actual, StringComparison.OrdinalIgnoreCase))
                                suffixLabels
                                normalizedLabels.[beginning..]

                        if matches then Some count else None

    let fromStoredText (rawRegisteredName: string) : Value =
        let rawLabels = rawRegisteredName.Split([| '.' |], StringSplitOptions.None)

        { LabelIDs = rawLabels |> Array.map Lexical.form.findExtant

          PublicSuffixLabelCount = tryPublicSuffixLabelCount domainParser rawLabels }

    let private meaningfulCount (value: Value) =
        let n = value.LabelIDs.Length

        if n > 1 && value.LabelIDs.[n - 1] = 0UL<lexicalFormID> then
            n - 1
        else
            n

    let publicSuffixLabelIDs (value: Value) =
        match value.PublicSuffixLabelCount with
        | Some count when count > 0 && count <= meaningfulCount value ->
            let ending = meaningfulCount value
            Some value.LabelIDs.[ending - count .. ending - 1]
        | _ -> None

    let registrableLabelID (value: Value) =
        match value.PublicSuffixLabelCount with
        | Some count when count > 0 ->
            let position = meaningfulCount value - count - 1

            if position >= 0 then
                Some value.LabelIDs.[position]
            else
                None
        | _ -> None

    let subdomainLabelIDs (value: Value) =
        match value.PublicSuffixLabelCount with
        | Some count when count > 0 ->
            let registrablePosition = meaningfulCount value - count - 1

            if registrablePosition >= 0 then
                Some value.LabelIDs.[0 .. registrablePosition - 1]
            else
                None
        | _ -> None

    let findExtant (text: string) : uint64<registeredNameID> =
        ComplexID.findExtant ColumnFamily.registeredNames text |> Unsafe.cast

[<Measure>]
type iriPathID

module IriPath =


    // ihier-part selects one of these four alternatives (RFC 3987).
    // The kind is part of path identity: equal rendered text is not
    // sufficient to identify the grammatical alternative.
    type Kind =
        | Abempty = 0
        | Absolute = 1
        | Rootless = 2
        | Empty = 3

    [<Struct>]
    type Value =
        { Kind: Kind
          SegmentIDs: uint64<lexicalFormID>[] }
    // We split only on literal '/' separators. Percent-encoded '/' is
    // part of the original segment and must never become a separator.
    // Internal and trailing empty segments are also retained.
    let private splitSegments (kind: Kind) (text: string) =
        if isNull text then
            nullArg (nameof text)

        let split (value: string) =
            value.Split([| '/' |], StringSplitOptions.None)

        match kind with
        | Kind.Abempty ->
            if text.Length = 0 then
                [||]
            elif text.[0] <> '/' then
                invalidArg (nameof text) "An abempty path must begin with '/' or be empty."
            else
                // '/a//b/' -> [| 'a'; ''; 'b'; '' |]
                // '/'      -> [| '' |]
                split (text.Substring(1))

        | Kind.Absolute ->
            if
                text.Length = 0
                || text.[0] <> '/'
                || text.StartsWith("//", StringComparison.Ordinal)
            then
                invalidArg (nameof text) "An absolute path begins with one '/' and not '//'."
            elif text.Length = 1 then
                // The optional isegment-nz is absent.
                [||]
            else
                let segments = split (text.Substring(1))

                if segments.[0].Length = 0 then
                    invalidArg (nameof text) "An absolute path must have a nonempty first segment after '/'."

                segments

        | Kind.Rootless ->
            if text.Length = 0 || text.[0] = '/' then
                invalidArg (nameof text) "A rootless path begins with a nonempty segment."
            else
                split text

        | Kind.Empty ->
            if text.Length <> 0 then
                invalidArg (nameof text) "An empty path contains no characters."

            [||]

        | _ -> invalidArg (nameof kind) "Unknown IRI path kind."

    let segmentTexts (kind: Kind) (text: string) = splitSegments kind text

    let parseIdentityText (identityText: string) =
        if identityText.Length < 2 || identityText.[1] <> ':' then
            invalidOp "Invalid persisted path identity."

        let kind =
            match identityText.[0] with
            | '0' -> Kind.Abempty
            | '1' -> Kind.Absolute
            | '2' -> Kind.Rootless
            | '3' -> Kind.Empty
            | _ -> invalidOp "Invalid persisted path kind."

        kind, identityText.Substring(2)

    let fromStoredText (identityText: string) : Value =

        let kind, rawPath = parseIdentityText identityText

        { Kind = kind

          SegmentIDs = splitSegments kind rawPath |> Array.map Lexical.form.findExtant }

    let fromText (kind: Kind) (text: string) : Value =
        { Kind = kind
          SegmentIDs = splitSegments kind text |> Array.map Lexical.form.intern }

    let intern (kind: Kind, rawPath: string) : uint64<iriPathID> =

        let _ = fromText kind rawPath

        // The grammar alternative participates in identity.
        let identityText = $"{int kind}:{rawPath}"

        let id = ComplexID.intern ColumnFamily.iriPaths identityText

        id |> uint64 |> Unsafe.cast

    let segments (value: Value) =
        value.SegmentIDs
        |> Array.map (fun lexicalFormID ->
            rocksdb.secondary.tryText lexicalFormID
            |> Option.defaultWith (fun () -> invalidOp "Missing lexical segment."))

    let reconstruct (value: Value) =
        let content = String.Join("/", segments value)

        match value.Kind with
        | Kind.Abempty ->
            if value.SegmentIDs.Length = 0 then
                String.Empty
            else
                "/" + content

        | Kind.Absolute -> "/" + content
        | Kind.Rootless -> content
        | Kind.Empty -> String.Empty
        | _ -> invalidOp "Invalid IRI path kind."

    let findExtant (kind: Kind, rawPath: string) : uint64<iriPathID> =

        let identityText = $"{int kind}:{rawPath}"

        ComplexID.findExtant ColumnFamily.iriPaths identityText |> Unsafe.cast

[<Measure>]
type iriQueryID


module IriQuery =

    let intern (rawQuery: string) : uint64<iriQueryID> =

        if rawQuery.Length > 0 then
            for queryComponent in rawQuery.Split([| '&' |], StringSplitOptions.None) do

                let equalsIndex = queryComponent.IndexOf('=')

                if equalsIndex < 0 then
                    queryComponent |> Uri.UnescapeDataString |> Lexical.form.intern |> ignore

                else
                    queryComponent.Substring(0, equalsIndex)
                    |> Uri.UnescapeDataString
                    |> Lexical.form.intern
                    |> ignore

                    let rawValues = queryComponent.Substring(equalsIndex + 1)

                    for rawValue in rawValues.Split([| ',' |], StringSplitOptions.None) do
                        rawValue |> Uri.UnescapeDataString |> Lexical.form.intern |> ignore

        let id = ComplexID.intern ColumnFamily.iriQueries rawQuery

        id |> uint64 |> Unsafe.cast

    [<Struct>]
    type DecodedParameter =
        { Key: string; Values: string[] option }

    let decodedParameters (source: string) : DecodedParameter[] =

        if source.Length = 0 then
            [||]
        else
            source.Split([| '&' |], StringSplitOptions.None)
            |> Array.map (fun queryComponent ->

                let equalsIndex = queryComponent.IndexOf('=')

                if equalsIndex < 0 then
                    { Key = Uri.UnescapeDataString(queryComponent)
                      Values = None }
                else
                    let rawKey = queryComponent.Substring(0, equalsIndex)
                    let rawValues = queryComponent.Substring(equalsIndex + 1)

                    { Key = Uri.UnescapeDataString(rawKey)
                      Values =
                        rawValues.Split([| ',' |], StringSplitOptions.None)
                        |> Array.map Uri.UnescapeDataString
                        |> Some })

    let findExtant (text: string) : uint64<iriQueryID> =
        ComplexID.findExtant ColumnFamily.iriQueries text |> Unsafe.cast

let lexicalText (id: uint64<lexicalFormID>) =
    rocksdb.secondary.tryText id
    |> Option.defaultWith (fun () -> invalidOp $"Unknown lexical identity: {UMX.untag id}")

let optionalLexicalText (id: uint64<lexicalFormID> option) = id |> Option.map lexicalText

let componentText (family: ColumnFamily) (id: uint64) =
    rocksdb.secondary.tryComponentText (family, uint64 id)

[<Struct>]
type HostID =
    | IPLiteralHost of uint64<lexicalFormID>
    | IPv4AddressHost of uint64<lexicalFormID>
    | RegisteredNameHost of uint64<registeredNameID>

[<Struct>]
type AuthorityID =
    { UserInfoID: uint64<lexicalFormID> option
      HostID: HostID
      PortID: uint64<lexicalFormID> option }


[<Measure>]
type iriID

module Iri =


    let lexer (text: string) = IRILexer(CharStreams.fromString text)
    let tokens (text: string) = CommonTokenStream(lexer text)

    let parseContext (text: string) =
        let tokenStream = tokens text
        let resultParser = IRIParser(tokenStream)

        resultParser.ErrorHandler <- BailErrorStrategy()

        let result = resultParser.iri ()

        if
            resultParser.NumberOfSyntaxErrors <> 0
            || resultParser.CurrentToken.Type <> TokenConstants.Eof
        then
            invalidArg (nameof text) "The input was not completely parsed as an IRI."

        result

    let tryText (iriID: uint64<iriID>) =
        rocksdb.secondary.database.TryCatchUpWithPrimary()
        rocksdb.secondary.tryComponentText (ColumnFamily.iris, uint64 (UMX.untag iriID))


    let optionalContext<'Context when 'Context :> ParserRuleContext>
        (resolve: string -> uint64<lexicalFormID>)
        (maybeContext: 'Context option)
        =

        maybeContext |> Option.map (fun node -> resolve node.LexicalForm)

[<Measure>]
type literalID

[<Struct>]
type Iri =
    { IriID: uint64<iriID>
      SchemeID: uint64<lexicalFormID>
      UserInfoID: uint64<lexicalFormID> option
      RegisteredNameID: uint64<registeredNameID> option
      PathID: uint64<iriPathID>
      PortID: uint64<lexicalFormID> option
      IPLiteralID: uint64<lexicalFormID> option
      IPvFutureID: uint64<lexicalFormID> option
      IPv6AddressID: uint64<lexicalFormID> option
      IPv4AddressID: uint64<lexicalFormID> option
      QueryID: uint64<iriQueryID> option
      FragmentID: uint64<lexicalFormID> option }

    static member (^^)((lexicalForm: string), (iri: Iri)) =
        let literal =
            { lexicalForm = Lexical.form.intern lexicalForm
              datatype = iri.IriID
              language = nilForm
              ltr = None }

        Literal.intern literal |> ignore
        literal

and [<Struct>] RdfVocabulary =
    { namespacePrefix: uint64<lexicalFormID>
      namespaceIri: Iri
      distributionIris: Iri seq
      documentIris: Iri seq }

and DatatypeIri =
    | DatatypeIri of Iri

    member this.Iri =
        match this with
        | DatatypeIri iri -> iri

    member this.IriID = this.Iri.IriID

and FacetIri = FacetIri of Iri

and Datatype<[<Measure>] 'Datatype> =
    private
        { _datatypeIri: DatatypeIri }

    member this.Iri = this._datatypeIri.Iri

    static member (^^)((lexicalForm: System.String), (datatype: Datatype<'Datatype>)) : StaticTypedLiteral<'Datatype> =
        let literal =
            { lexicalForm = Lexical.form.intern lexicalForm
              datatype = datatype._datatypeIri.IriID
              language = nilForm
              ltr = None }

        Literal.intern literal |> ignore

        { literal = literal



          datatype = datatype }

and StaticTypedLiteral<[<Measure>] 'Datatype> =
    { literal: Literal
      datatype: Datatype<'Datatype> }

and [<Struct>] Literal =
    { lexicalForm: uint64<lexicalFormID>
      datatype: uint64<iriID>
      language: uint64<lexicalFormID>
      ltr: bool option }

    static member intern(literal: Literal) : uint64<literalID> =

        let direction =
            match literal.ltr with
            | None -> 0
            | Some true -> 1
            | Some false -> 2

        let identityText =
            $"{UMX.untag literal.lexicalForm}:{UMX.untag literal.datatype}:{UMX.untag literal.language}:{direction}"

        ComplexID.intern ColumnFamily.literals identityText |> uint64 |> Unsafe.cast

type Iri with
    member this.LexicalForm = Iri.tryText this.IriID |> Option.get

    static member get(iriID: uint64<iriID>) : Iri =

        let source =
            Iri.tryText iriID
            |> Option.defaultWith (fun () -> invalidArg (nameof iriID) "Unknown IRI identity.")

        // Iri.tryText has already caught the secondary up with the primary.
        let context = Iri.parseContext source

        Iri.fromContext (
            iriID,
            context,
            Lexical.form.findExtant,
            RegisteredName.findExtant,
            IriPath.findExtant,
            IriQuery.findExtant
        )

    static member fromContext
        (
            iriID: uint64<iriID>,
            context: IRIParser.IriContext,
            resolveLexical: string -> uint64<lexicalFormID>,
            resolveRegisteredName: string -> uint64<registeredNameID>,
            resolvePath: IriPath.Kind * string -> uint64<iriPathID>,
            resolveQuery: string -> uint64<iriQueryID>
        ) : Iri =

        let pathKind, pathText =
            match context.tryAbemptyPath, context.tryAbsolutePath, context.tryRootlessPath, context.tryEmptyPath with
            | Some node, None, None, None -> IriPath.Kind.Abempty, node.LexicalForm

            | None, Some node, None, None -> IriPath.Kind.Absolute, node.LexicalForm

            | None, None, Some node, None -> IriPath.Kind.Rootless, node.LexicalForm

            | None, None, None, Some node -> IriPath.Kind.Empty, node.LexicalForm

            | _ -> invalidArg (nameof context) "Expected exactly one IRI path alternative."

        { IriID = iriID
          SchemeID = resolveLexical context.Scheme.LexicalForm
          UserInfoID = Iri.optionalContext resolveLexical context.tryUserInfo

          RegisteredNameID =
            context.tryRegisteredName
            |> Option.map (fun node -> resolveRegisteredName node.LexicalForm)

          PathID = resolvePath (pathKind, pathText)

          PortID = Iri.optionalContext resolveLexical context.tryPort
          IPLiteralID = Iri.optionalContext resolveLexical context.tryIPLiteral
          IPvFutureID = Iri.optionalContext resolveLexical context.tryIPvFuture
          IPv6AddressID = Iri.optionalContext resolveLexical context.tryIPv6Address
          IPv4AddressID = Iri.optionalContext resolveLexical context.tryIPv4Address

          QueryID = context.tryQuery |> Option.map (fun node -> resolveQuery node.LexicalForm)

          FragmentID = Iri.optionalContext resolveLexical context.tryFragment }

    static member parser(text: string) : Iri =
        let context = Iri.parseContext text

        let pathKind, pathText =
            match context.tryAbemptyPath, context.tryAbsolutePath, context.tryRootlessPath, context.tryEmptyPath with
            | Some node, None, None, None -> IriPath.Kind.Abempty, node.LexicalForm

            | None, Some node, None, None -> IriPath.Kind.Absolute, node.LexicalForm

            | None, None, Some node, None -> IriPath.Kind.Rootless, node.LexicalForm

            | None, None, None, Some node -> IriPath.Kind.Empty, node.LexicalForm

            | _ -> invalidArg (nameof context) "Expected exactly one IRI path alternative."

        let schemeID = Lexical.form.intern context.Scheme.LexicalForm


        let registeredNameID =
            context.tryRegisteredName
            |> Option.map (fun node -> RegisteredName.intern node.LexicalForm)

        let pathID = IriPath.intern (pathKind, pathText)


        let queryID =
            context.tryQuery |> Option.map (fun node -> IriQuery.intern node.LexicalForm)

        let userInfoID = Iri.optionalContext Lexical.form.intern context.tryUserInfo

        let portID = Iri.optionalContext Lexical.form.intern context.tryPort

        let ipLiteralID = Iri.optionalContext Lexical.form.intern context.tryIPLiteral

        let ipvFutureID = Iri.optionalContext Lexical.form.intern context.tryIPvFuture

        let ipv6AddressID = Iri.optionalContext Lexical.form.intern context.tryIPv6Address

        let ipv4AddressID = Iri.optionalContext Lexical.form.intern context.tryIPv4Address

        let fragmentID = Iri.optionalContext Lexical.form.intern context.tryFragment
        // Assign the complete IRI identity only after its
        // constituent identities have been established.
        let iriID: uint64<iriID> =
            let id = ComplexID.intern ColumnFamily.iris text

            if id > uint64 UInt64.MaxValue then
                invalidOp "IRI identity exceeds the UInt64 range."

            id |> uint64 |> Unsafe.cast

        { IriID = iriID
          SchemeID = schemeID
          UserInfoID = userInfoID
          RegisteredNameID = registeredNameID
          PathID = pathID
          PortID = portID
          IPLiteralID = ipLiteralID
          IPvFutureID = ipvFutureID
          IPv6AddressID = ipv6AddressID
          IPv4AddressID = ipv4AddressID
          QueryID = queryID
          FragmentID = fragmentID }

    member this.Scheme = rocksdb.secondary.tryText this.SchemeID |> Option.get

    member this.UserInfo = optionalLexicalText this.UserInfoID

    member this.Port = optionalLexicalText this.PortID

    member this.IPLiteral = optionalLexicalText this.IPLiteralID

    member this.IPvFuture = optionalLexicalText this.IPvFutureID

    member this.IPv6Address = optionalLexicalText this.IPv6AddressID

    member this.IPv4Address = optionalLexicalText this.IPv4AddressID

    member this.Fragment = optionalLexicalText this.FragmentID

    member this.DomainName =
        this.RegisteredNameID
        |> Option.bind (fun id -> componentText ColumnFamily.registeredNames (UMX.untag id))

    member this.RegisteredNameLabels =
        this.DomainName
        |> Option.map (fun name -> name.Split([| '.' |], StringSplitOptions.None))

    member this.HostID: HostID option =
        match this.IPLiteralID, this.IPv4AddressID, this.RegisteredNameID with
        | Some id, None, None -> Some(IPLiteralHost id)

        | None, Some id, None -> Some(IPv4AddressHost id)

        | None, None, Some id -> Some(RegisteredNameHost id)

        | None, None, None -> None

        | _ -> invalidOp "An IRI host has multiple grammatical alternatives."

    member this.Host =
        match this.HostID with
        | Some(IPLiteralHost id) -> Some(lexicalText id)

        | Some(IPv4AddressHost id) -> Some(lexicalText id)

        | Some(RegisteredNameHost _) -> this.DomainName

        | None -> None

    member this.AuthorityID: AuthorityID option =
        match this.HostID with
        | None -> None

        | Some hostID ->
            Some
                { UserInfoID = this.UserInfoID
                  HostID = hostID
                  PortID = this.PortID }

    member this.Authority =
        match this.AuthorityID with
        | None -> None

        | Some authority ->
            let host =
                match this.Host with
                | Some value -> value
                | None -> invalidOp "Missing authority host."

            let userInfo =
                match authority.UserInfoID with
                | Some id -> lexicalText id + "@"
                | None -> String.Empty

            let port =
                match authority.PortID with
                | Some id -> ":" + lexicalText id
                | None -> String.Empty

            Some(userInfo + host + port)

    member this.PathValue =
        rocksdb.secondary.tryComponentText (ColumnFamily.iriPaths, uint64 (UMX.untag this.PathID))
        |> Option.defaultWith (fun () -> invalidOp "Unknown IRI path identity.")
        |> IriPath.fromStoredText

    member this.PathKind = this.PathValue.Kind

    member this.PathSegmentIDs = this.PathValue.SegmentIDs

    member this.PathSegments = IriPath.segments this.PathValue

    member this.Path = IriPath.reconstruct this.PathValue

    member this.AbemptyPath =
        if this.PathKind = IriPath.Kind.Abempty then
            Some this.Path
        else
            None

    member this.AbsolutePath =
        if this.PathKind = IriPath.Kind.Absolute then
            Some this.Path
        else
            None

    member this.RootlessPath =
        if this.PathKind = IriPath.Kind.Rootless then
            Some this.Path
        else
            None

    member this.EmptyPath =
        if this.PathKind = IriPath.Kind.Empty then
            Some this.Path
        else
            None

    member this.Query =
        this.QueryID
        |> Option.bind (fun id -> componentText ColumnFamily.iriQueries (UMX.untag id))

    member this.QueryParameters = this.Query |> Option.map IriQuery.decodedParameters

    member this.LocalPart =
        match this.Fragment with
        | Some fragment -> fragment
        | None -> this.PathSegments |> Array.tryLast |> Option.defaultValue String.Empty

    member this.RegisteredName =
        match this.RegisteredNameID with
        | None -> None

        | Some id ->
            rocksdb.secondary.tryComponentText (ColumnFamily.registeredNames, uint64 (UMX.untag id))
            |> Option.map RegisteredName.fromStoredText

    member this.PublicSuffixLabels =
        match this.RegisteredName with
        | Some registeredName ->
            match registeredName |> RegisteredName.publicSuffixLabelIDs with
            | Some labelIDs -> labelIDs |> Array.choose rocksdb.secondary.tryText
            | None -> [||]
        | None -> [||]

    member this.RegistrableLabelID =
        this.RegisteredName |> Option.bind RegisteredName.registrableLabelID

    member this.RegistrableLabel =
        this.RegistrableLabelID |> Option.bind (fun id -> rocksdb.secondary.tryText id)

    member this.SubdomainLabels =
        match this.RegisteredName with
        | Some registeredName ->
            match registeredName |> RegisteredName.subdomainLabelIDs with
            | Some labelIDs -> labelIDs |> Array.choose rocksdb.secondary.tryText
            | None -> [||]
        | None -> [||]

    member this.Protocol = this.Scheme + ":"
    member this.Search = this.Query |> Option.map (fun queryString -> "?" + queryString)

    member this.Hash =
        this.Fragment |> Option.map (fun fragmentString -> "#" + fragmentString)

    member this.Origin = $"{this.Protocol}//{defaultArg this.Host String.Empty}"

    member this.OriginID =
        this.SchemeID, this.IPLiteralID, this.IPv4AddressID, this.RegisteredNameID



module Literal =

    let fromStoredText (identityText: string) : Literal =

        match identityText.Split(':') with
        | [| lexicalForm; datatype; language; direction |] ->
            { lexicalForm = UInt64.Parse(lexicalForm) |> Unsafe.cast
              datatype = UInt64.Parse(datatype) |> Unsafe.cast
              language = UInt64.Parse(language) |> Unsafe.cast
              ltr =
                match direction with
                | "0" -> None
                | "1" -> Some true
                | "2" -> Some false
                | _ -> failwith $"Invalid literal direction: {direction}" }

        | _ -> failwith $"Invalid literal identity: {identityText}"

    let tryText (literalID: uint64<literalID>) =
        rocksdb.secondary.database.TryCatchUpWithPrimary()
        rocksdb.secondary.tryComponentText (ColumnFamily.literals, uint64 (UMX.untag literalID))

fsi.AddPrintTransformer<Iri>(fun iri ->
    iri.LexicalForm,
    box
        {|
           // AbemptyPath = iri.AbemptyPath
           // AbsolutePath = iri.AbsolutePath
           // Authority = iri.Authority
           // AuthorityID = iri.AuthorityID
           // DomainName = iri.DomainName
           // EmptyPath = iri.EmptyPath
           Fragment = iri.Fragment
           // Host = iri.Host
           // HostID = iri.HostID
           // IPLiteral = iri.IPLiteral
           // IPv4Address = iri.IPv4Address
           // IPv6Address = iri.IPv6Address
           // IPvFuture = iri.IPvFuture
           // LexicalForm = iri.LexicalForm
           LocalPart = iri.LocalPart
           // Origin = iri.Origin
           // Path = iri.Path
           // PathKind = iri.PathKind
           // PathSegmentIDs = iri.PathSegmentIDs
           PathSegments = iri.PathSegments
           // PathValue = iri.PathValue
           Port = iri.Port
           PublicSuffixLabels = iri.PublicSuffixLabels
           // Query = iri.Query
           QueryParameters = iri.QueryParameters
           // RegisteredName = iri.RegisteredName
           // RegisteredNameLabels = iri.RegisteredNameLabels
           RegistrableLabel = iri.RegistrableLabel
           // RegistrableLabelID = iri.RegistrableLabelID
           // RootlessPath = iri.RootlessPath
           Scheme = iri.Scheme
           SubdomainLabels = iri.SubdomainLabels
        // UserInfo = iri.UserInfo
        |})


let iriref (iriString: string) = Iri.parser iriString
let nilIri = iriref "http://www.w3.org/1999/02/22-rdf-syntax-ns#nil"
let stringIri = iriref "http://www.w3.org/2001/XMLSchema#string"
let langStringIri = iriref "http://www.w3.org/1999/02/22-rdf-syntax-ns#langString"

let dirLangStringIri =
    iriref "http://www.w3.org/1999/02/22-rdf-syntax-ns#dirLangString"


type Uri with
    static member ofPath(path: string<Path.Absolute.extensioned>) = Uri(UMX.untag path)





type IriStringCollector() =
    inherit BaseRdfHandler()

    let seen = Generic.HashSet<string>(StringComparer.Ordinal)
    let iriStrings = ResizeArray<string>()

    let collectNode (node: INode) =
        let iriString =
            match node with
            | :? IUriNode as uriNode -> Some uriNode.Uri.OriginalString

            | :? ILiteralNode as literalNode ->
                literalNode.DataType
                |> Option.ofObj
                |> Option.map (fun datatype -> datatype.OriginalString)

            | _ -> None

        match iriString with
        | Some value when seen.Add(value) -> iriStrings.Add(value)
        | _ -> ()

    member _.IriStrings = iriStrings.ToArray()

    override _.AcceptsAll = true

    override _.HandleTripleInternal(triple: Triple) =
        collectNode triple.Subject
        collectNode triple.Predicate
        collectNode triple.Object
        true

    override this.HandleQuadInternal(triple: Triple, _: IRefNode) = this.HandleTripleInternal(triple)









let loader = Loader()



let httpDirectory = DirectoryInfo "D:\http"
let httpsDirectory = DirectoryInfo "D:\https"

let ttlFiles =
    Array.concat
        [| httpDirectory.GetFiles("*.ttl", SearchOption.AllDirectories)
           httpsDirectory.GetFiles("*.ttl", SearchOption.AllDirectories) |]
    |> Array.filter (fun file -> not (file.FullName.StartsWith(@"D:\https\com\github\eristocrates")))
    |> Array.filter (fun file -> not (file.FullName.Contains(@"\src\test")))
    |> Array.filter (fun file -> not (file.FullName.Contains(@"-test-")))
    |> Array.filter (fun file -> not (file.FullName.Contains(@"\tests")))
    |> Array.filter (fun file -> not (file.FullName.Contains(@"\examples")))
    |> Array.sortBy (fun file -> file.Length)

let internErrors = ResizeArray<FileInfo * exn>()

module xsd =
    let _namespaceName = "http://www.w3.org/2001/XMLSchema#"
    let _prefix (localName: string) = iriref (_namespaceName + localName)
    let _datatype (localName: string) = _prefix localName |> DatatypeIri
    let _facet (localName: string) = _prefix localName |> FacetIri

    module Measure =
        [<Measure>]
        type anyURI =
            static member datatype: Datatype<anyURI> = { _datatypeIri = _datatype "anyURI" }

        [<Measure>]
        type base64Binary =

            static member datatype: Datatype<base64Binary> = { _datatypeIri = _datatype "base64Binary" }

        [<Measure>]
        type boolean =

            static member datatype: Datatype<boolean> = { _datatypeIri = _datatype "boolean" }

        [<Measure>]
        type date =

            static member datatype: Datatype<date> = { _datatypeIri = _datatype "date" }

        [<Measure>]
        type dateTime =
            static member datatype: Datatype<dateTime> = { _datatypeIri = _datatype "dateTime" }

        [<Measure>]
        type dateTimeStamp =
            static member datatype: Datatype<dateTimeStamp> = { _datatypeIri = _datatype "dateTimeStamp" }

        [<Measure>]
        type decimal =

            static member datatype: Datatype<decimal> = { _datatypeIri = _datatype "decimal" }

        [<Measure>]
        type precisionDecimal =

            static member datatype: Datatype<precisionDecimal> =
                { _datatypeIri = _datatype "precisionDecimal" }

        [<Measure>]
        type integer =
            static member datatype: Datatype<integer> = { _datatypeIri = _datatype "integer" }

        [<Measure>]
        type long =

            static member datatype: Datatype<long> = { _datatypeIri = _datatype "long" }

        [<Measure>]
        type int =

            static member datatype: Datatype<int> = { _datatypeIri = _datatype "int" }

        [<Measure>]
        type short =

            static member datatype: Datatype<short> = { _datatypeIri = _datatype "short" }

        [<Measure>]
        type byte =

            static member datatype: Datatype<byte> = { _datatypeIri = _datatype "byte" }

        [<Measure>]
        type nonNegativeInteger =

            static member datatype: Datatype<nonNegativeInteger> =
                { _datatypeIri = _datatype "nonNegativeInteger" }

        [<Measure>]
        type positiveInteger =

            static member datatype: Datatype<positiveInteger> =
                { _datatypeIri = _datatype "positiveInteger" }

        [<Measure>]
        type unsignedLong =

            static member datatype: Datatype<unsignedLong> = { _datatypeIri = _datatype "unsignedLong" }

        [<Measure>]
        type unsignedInt =

            static member datatype: Datatype<unsignedInt> = { _datatypeIri = _datatype "unsignedInt" }

        [<Measure>]
        type unsignedShort =

            static member datatype: Datatype<unsignedShort> = { _datatypeIri = _datatype "unsignedShort" }

        [<Measure>]
        type unsignedByte =

            static member datatype: Datatype<unsignedByte> = { _datatypeIri = _datatype "unsignedByte" }

        [<Measure>]
        type nonPositiveInteger =

            static member datatype: Datatype<nonPositiveInteger> =
                { _datatypeIri = _datatype "nonPositiveInteger" }

        [<Measure>]
        type negativeInteger =

            static member datatype: Datatype<negativeInteger> =
                { _datatypeIri = _datatype "negativeInteger" }

        [<Measure>]
        type double =

            static member datatype: Datatype<double> = { _datatypeIri = _datatype "double" }

        [<Measure>]
        type duration =

            static member datatype: Datatype<duration> = { _datatypeIri = _datatype "duration" }

        [<Measure>]
        type dayTimeDuration =

            static member datatype: Datatype<dayTimeDuration> =
                { _datatypeIri = _datatype "dayTimeDuration" }

        [<Measure>]
        type float =

            static member datatype: Datatype<float> = { _datatypeIri = _datatype "float" }

        [<Measure>]
        type hexBinary =
            static member datatype: Datatype<hexBinary> = { _datatypeIri = _datatype "hexBinary" }

        [<Measure>]
        type time =

            static member datatype: Datatype<time> = { _datatypeIri = _datatype "time" }

        [<Measure>]
        type yearMonthDuration =

            static member datatype: Datatype<yearMonthDuration> =
                { _datatypeIri = _datatype "yearMonthDuration" }

        [<Measure>]
        type gDay =

            static member datatype: Datatype<gDay> = { _datatypeIri = _datatype "gDay" }

        [<Measure>]
        type gMonth =

            static member datatype: Datatype<gMonth> = { _datatypeIri = _datatype "gMonth" }

        [<Measure>]
        type gMonthDay =

            static member datatype: Datatype<gMonthDay> = { _datatypeIri = _datatype "gMonthDay" }

        [<Measure>]
        type gYear =

            static member datatype: Datatype<gYear> = { _datatypeIri = _datatype "gYear" }

        [<Measure>]
        type gYearMonth =

            static member datatype: Datatype<gYearMonth> = { _datatypeIri = _datatype "gYearMonth" }

        [<Measure>]
        type string =
            static member datatype: Datatype<string> = { _datatypeIri = _datatype "string" }

        [<Measure>]
        type normalizedString =

            static member datatype: Datatype<normalizedString> =
                { _datatypeIri = _datatype "normalizedString" }

        [<Measure>]
        type token =

            static member datatype: Datatype<token> = { _datatypeIri = _datatype "token" }

        [<Measure>]
        type language =

            static member datatype: Datatype<language> = { _datatypeIri = _datatype "language" }

        [<Measure>]
        type Name =

            static member datatype: Datatype<Name> = { _datatypeIri = _datatype "Name" }

        [<Measure>]
        type NCName =

            static member datatype: Datatype<NCName> = { _datatypeIri = _datatype "NCName" }

        [<Measure>]
        type NMTOKEN =

            static member datatype: Datatype<NMTOKEN> = { _datatypeIri = _datatype "NMTOKEN" }




    let anyURI: Datatype<Measure.anyURI> = Measure.anyURI.datatype
    let base64Binary: Datatype<Measure.base64Binary> = Measure.base64Binary.datatype
    let boolean: Datatype<Measure.boolean> = Measure.boolean.datatype
    let date: Datatype<Measure.date> = Measure.date.datatype
    let dateTime: Datatype<Measure.dateTime> = Measure.dateTime.datatype
    let dateTimeStamp: Datatype<Measure.dateTimeStamp> = Measure.dateTimeStamp.datatype
    let decimal: Datatype<Measure.decimal> = Measure.decimal.datatype

    let precisionDecimal: Datatype<Measure.precisionDecimal> =
        Measure.precisionDecimal.datatype

    let integer: Datatype<Measure.integer> = Measure.integer.datatype
    let long: Datatype<Measure.long> = Measure.long.datatype
    let int: Datatype<Measure.int> = Measure.int.datatype
    let short: Datatype<Measure.short> = Measure.short.datatype
    let byte: Datatype<Measure.byte> = Measure.byte.datatype

    let nonNegativeInteger: Datatype<Measure.nonNegativeInteger> =
        Measure.nonNegativeInteger.datatype

    let positiveInteger: Datatype<Measure.positiveInteger> =
        Measure.positiveInteger.datatype

    let unsignedLong: Datatype<Measure.unsignedLong> = Measure.unsignedLong.datatype
    let unsignedInt: Datatype<Measure.unsignedInt> = Measure.unsignedInt.datatype
    let unsignedShort: Datatype<Measure.unsignedShort> = Measure.unsignedShort.datatype
    let unsignedByte: Datatype<Measure.unsignedByte> = Measure.unsignedByte.datatype

    let nonPositiveInteger: Datatype<Measure.nonPositiveInteger> =
        Measure.nonPositiveInteger.datatype

    let negativeInteger: Datatype<Measure.negativeInteger> =
        Measure.negativeInteger.datatype

    let double: Datatype<Measure.double> = Measure.double.datatype
    let duration: Datatype<Measure.duration> = Measure.duration.datatype

    let dayTimeDuration: Datatype<Measure.dayTimeDuration> =
        Measure.dayTimeDuration.datatype

    let yearMonthDuration: Datatype<Measure.yearMonthDuration> =
        Measure.yearMonthDuration.datatype

    let float: Datatype<Measure.float> = Measure.float.datatype
    let gDay: Datatype<Measure.gDay> = Measure.gDay.datatype
    let gMonth: Datatype<Measure.gMonth> = Measure.gMonth.datatype
    let gMonthDay: Datatype<Measure.gMonthDay> = Measure.gMonthDay.datatype
    let gYear: Datatype<Measure.gYear> = Measure.gYear.datatype
    let gYearMonth: Datatype<Measure.gYearMonth> = Measure.gYearMonth.datatype
    let hexBinary: Datatype<Measure.hexBinary> = Measure.hexBinary.datatype
    let string: Datatype<Measure.string> = Measure.string.datatype

    let normalizedString: Datatype<Measure.normalizedString> =
        Measure.normalizedString.datatype

    let token: Datatype<Measure.token> = Measure.token.datatype
    let language: Datatype<Measure.language> = Measure.language.datatype
    let Name: Datatype<Measure.Name> = Measure.Name.datatype
    let NCName: Datatype<Measure.NCName> = Measure.NCName.datatype
    let NMTOKEN: Datatype<Measure.NMTOKEN> = Measure.NMTOKEN.datatype
    let time: Datatype<Measure.time> = Measure.time.datatype
    let enumeration = _facet "enumeration"
    let fractionDigits = _facet "fractionDigits"
    let length = _facet "length"
    let maxExclusive = _facet "maxExclusive"
    let maxInclusive = _facet "maxInclusive"
    let maxLength = _facet "maxLength"
    let minExclusive = _facet "minExclusive"
    let minInclusive = _facet "minInclusive"
    let minLength = _facet "minLength"
    let pattern = _facet "pattern"
    let totalDigits = _facet "totalDigits"
    let whiteSpace = _facet "whiteSpace"
    // https://www.w3.org/TR/rdf12-concepts/#xsd-datatypes
    let QName = _prefix "QName"
    let ENTITY = _prefix "ENTITY"
    let ID = _prefix "ID"
    let IDREF = _prefix "IDREF"
    let NOTATION = _prefix "NOTATION"
    let IDREFS = _prefix "IDREFS"
    let ENTITIES = _prefix "ENTITIES"
    let NMTOKENS = _prefix "NMTOKENS"
    let anyType = _prefix "anyType"
    let anySimpleType = _prefix "anySimpleType"
    let anyAtomicType = _prefix "anyAtomicType"
    let element = _prefix "element"
    let attribute = _prefix "attribute"
    let notation = _prefix "notation"
    let schema = _prefix "schema"
    let group = _prefix "group"
    let simpleType = _prefix "simpleType"
    let attributeGroup = _prefix "attributeGroup"
    let anyAttribute = _prefix "anyAttribute"
    let assert_ = _prefix "assert"
    let complexContent = _prefix "complexContent"
    let restriction = _prefix "restriction"
    let extension = _prefix "extension"
    let openContent = _prefix "openContent"
    let any = _prefix "any"
    let defaultOpenContent = _prefix "defaultOpenContent"
    let simpleContent = _prefix "simpleContent"
    let complexType = _prefix "complexType"
    let alternative = _prefix "alternative"
    let all = _prefix "all"
    let choice = _prefix "choice"
    let sequence = _prefix "sequence"
    let include_ = _prefix "include"
    let redefine = _prefix "redefine"
    let override_ = _prefix "override"
    let import = _prefix "import"
    let selector = _prefix "selector"
    let field = _prefix "field"
    let unique = _prefix "unique"
    let key = _prefix "key"
    let keyref = _prefix "keyref"
    let appinfo = _prefix "appinfo"
    let documentation = _prefix "documentation"
    let annotation = _prefix "annotation"
    let facet = _prefix "facet"
    let list = _prefix "list"
    let union = _prefix "union"
    let assertion = _prefix "assertion"
    let explicitTimezone = _prefix "explicitTimezone"

fsi.AddPrinter<StaticTypedLiteral<_>>(fun typedLiteral ->
    match rocksdb.secondary.tryText typedLiteral.literal.lexicalForm, Iri.tryText typedLiteral.datatype.Iri.IriID with
    | Some lexicalForm, Some iri -> sprintf "\"%s\"<%s>" lexicalForm iri
    | _, _ -> sprintf "%A" typedLiteral)



let trueBool = "true" ^^ xsd.boolean
let trueString = "true" ^^ xsd.string
trueString.literal.lexicalForm = trueBool.literal.lexicalForm

let internTurtleFilesTask =

    TrackedTask.progress (fun progressContext ->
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
                collector.NamespaceMap :?> NamespaceMapper, Array.singleton nilIri))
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
