module Doxa.Aletheia.Persistence.RocksDB

open Doxa.Aletheia
open Extensions.Span

open Blake3
open FSharp.NativeInterop
open Humanizer
open Microsoft.FSharp.Reflection
open RocksDbSharp
open System
open System.Buffers.Binary
open System.IO
open System.Runtime.CompilerServices
open System.Text

type ColumnFamilies with
    member this.add(name: string) =
        this.Add(ColumnFamilies.Descriptor(name, new ColumnFamilyOptions()))

    member this.add(options: ColumnFamilyOptions) =
        fun (name: string) -> this.Add(ColumnFamilies.Descriptor(name, options))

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

    static member Names =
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
        ColumnFamily.Names |> Array.iter columnFamilies.add

        let options =
            new DbOptions()
            |> _.SetCreateIfMissing(true)
                .SetCreateMissingColumnFamilies(true)
                .IncreaseParallelism(Environment.ProcessorCount)

        RocksDb.Open(options, Path.Combine(path, "Primary"), columnFamilies)
        |> PrimaryRocksDatabase

    let secondary (path: string) =
        let columnFamilies = ColumnFamilies()
        ColumnFamily.Names |> Array.iter columnFamilies.add

        let options =
            new DbOptions()
            |> _.SetCreateIfMissing(true)
                .SetCreateMissingColumnFamilies(true)
                .IncreaseParallelism(Environment.ProcessorCount)

        RocksDb.OpenAsSecondary(options, Path.Combine(path, "Primary"), Path.Combine(path, "Secondary"), columnFamilies)
        |> SecondaryRocksDatabase

module rocksdb =
    let primary = RocksDatabase.primary @"D:\Persistence\RocksDB"
    let secondary = RocksDatabase.secondary @"D:\Persistence\RocksDB"

let lexicalForms = rocksdb.primary.columnFamily ColumnFamily.lexicalForms
let ids = rocksdb.primary.columnFamily ColumnFamily.ids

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
