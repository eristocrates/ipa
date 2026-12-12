module Doxa.Aletheia.Persistence.RocksDB

open Doxa.Aletheia
open Extensions.Span

open Blake3
open Humanizer
open Microsoft.FSharp.Reflection
open RocksDbSharp
open System
open System.Buffers.Binary
open System.IO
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




type RocksDatabase internal (database: RocksDb) =

    member internal this.columnFamily(family: ColumnFamily) = database.GetColumnFamily(family.name)

    member this.tryGet(family: ColumnFamily, key: byte array) =
        database.Get(ReadOnlySpan<byte>(key), this.columnFamily family) |> Option.ofObj

    member this.tryText(family: ColumnFamily, key: byte array) =
        this.tryGet (family, key) |> Option.map Encoding.UTF8.GetString

    member this.hasKey(family: ColumnFamily, key: byte array) =
        database.HasKey(ReadOnlySpan<byte>(key), this.columnFamily family)

    member this.multiGet(keys: (ColumnFamily * byte array) array) =

        let families, keys = Array.unzip keys

        database.MultiGet(keys, families |> Array.map this.columnFamily)

    interface IDisposable with
        member this.Dispose() = database.Dispose()


type PrimaryRocksDatabase internal (database: RocksDb) =
    inherit RocksDatabase(database)

    let _identityGate = obj ()

    member internal this.identityGate = _identityGate

    member internal this.put(family: ColumnFamily, key: byte array, value: byte array) =

        database.Put(ReadOnlySpan<byte>(key), ReadOnlySpan<byte>(value), this.columnFamily family)

    member internal this.remove(family: ColumnFamily, key: byte array) =
        database.Remove(key, this.columnFamily family)

    member internal this.write(entries: (ColumnFamily * byte array * byte array) list) =

        use batch = new WriteBatch()

        for family, key, value in entries do
            batch.Put(ReadOnlySpan<byte>(key), ReadOnlySpan<byte>(value), this.columnFamily family)
            |> ignore

        database.Write(batch)


type SecondaryRocksDatabase internal (database: RocksDb) =
    inherit RocksDatabase(database)

    member this.catchUpWithPrimary() = database.TryCatchUpWithPrimary()

module RocksDatabase =

    let private columnFamilies () =

        let families = ColumnFamilies()

        ColumnFamily.Names |> Array.iter families.add

        families

    let primary (path: string) =

        let primaryPath = Path.Combine(path, "Primary")

        let options =
            new DbOptions()
            |> _.SetCreateIfMissing(true)
                .SetCreateMissingColumnFamilies(true)
                .IncreaseParallelism(Environment.ProcessorCount)

        let database = RocksDb.Open(options, primaryPath, columnFamilies ())

        new PrimaryRocksDatabase(database)

    let secondary (path: string) =

        let primaryPath = Path.Combine(path, "Primary")

        let secondaryPath = Path.Combine(path, "Secondary", Guid.NewGuid().ToString("N"))

        Directory.CreateDirectory(secondaryPath) |> ignore

        let options =
            new DbOptions()
            |> _.SetCreateIfMissing(false).SetCreateMissingColumnFamilies(false).SetMaxOpenFiles(-1)

        let database =
            RocksDb.OpenAsSecondary(options, primaryPath, secondaryPath, columnFamilies ())

        new SecondaryRocksDatabase(database)

module Identity =

    let private encodeIdentity (identity: uint64) =
        let bytes = Array.zeroCreate<byte> 8
        BinaryPrimitives.WriteUInt64BigEndian(bytes.AsSpan(), identity)
        bytes

    let private decodeIdentity (bytes: byte array) =

        if bytes.Length <> 8 then
            invalidOp "Invalid persisted identity."

        BinaryPrimitives.ReadUInt64BigEndian(bytes.AsSpan())

    let private familyTag (family: ColumnFamily) =
        match family with
        | ColumnFamily.registeredNames -> 1uy
        | ColumnFamily.iriPaths -> 2uy
        | ColumnFamily.iriQueries -> 3uy
        | ColumnFamily.iris -> 4uy
        | ColumnFamily.literals -> 5uy
        | _ -> invalidArg (nameof family) "Expected a structured identity family."

    let private forwardKey (family: ColumnFamily) (hash: byte array) =

        match family with
        | ColumnFamily.lexicalForms -> hash

        | _ -> Array.append [| familyTag family |] hash

    let private reverseKey (family: ColumnFamily) (identity: uint64) =

        match family with
        | ColumnFamily.lexicalForms -> encodeIdentity identity

        | _ -> Array.append [| 255uy; familyTag family |] (encodeIdentity identity)

    let private counterKey (family: ColumnFamily) = Encoding.UTF8.GetBytes(family.idKey)

    let private digest (source: byte array) =
        let hash = Hasher.Hash(source.AsSpan())
        hash.span.ToArray()

    let tryFind (database: RocksDatabase) (family: ColumnFamily) (text: string) =

        let hash = text |> Encoding.UTF8.GetBytes |> digest

        let key = forwardKey family hash

        database.tryGet (ColumnFamily.ids, key) |> Option.map decodeIdentity


    let findExtant (database: RocksDatabase) (family: ColumnFamily) (text: string) =

        tryFind database family text
        |> Option.defaultWith (fun () -> invalidOp $"Unknown {family.name} identity: {text}")


    let tryText (database: RocksDatabase) (family: ColumnFamily) (identity: uint64) =

        let key = reverseKey family identity

        match family with

        | ColumnFamily.lexicalForms -> database.tryText (ColumnFamily.ids, key)

        | _ ->
            database.tryGet (ColumnFamily.ids, key)
            |> Option.bind (fun hash -> database.tryText (family, hash))

    let intern (database: PrimaryRocksDatabase) (family: ColumnFamily) (text: string) =

        let source = Encoding.UTF8.GetBytes(text)
        let hash = digest source
        let lookupKey = forwardKey family hash

        lock database.identityGate (fun () ->

            match database.tryGet (ColumnFamily.ids, lookupKey) with

            | Some existing -> decodeIdentity existing

            | None ->

                let counter = counterKey family

                let identity =
                    database.tryGet (ColumnFamily.ids, counter)
                    |> Option.map decodeIdentity
                    |> Option.defaultValue 0UL

                if identity = UInt64.MaxValue then
                    invalidOp $"Identity space exhausted: {family.name}"

                let reverseValue =
                    match family with
                    | ColumnFamily.lexicalForms -> source
                    | _ -> hash

                database.write
                    [ family, hash, source

                      ColumnFamily.ids, lookupKey, encodeIdentity identity

                      ColumnFamily.ids, reverseKey family identity, reverseValue

                      ColumnFamily.ids, counter, encodeIdentity (identity + 1UL) ]

                identity)

// Access to the single authoritative RDF identity store. Connections are
// established on demand, and the primary can only be opened explicitly.
module rocksdb =
    let private path = @"D:\Persistence\RocksDB"
    let private connectionGate = obj ()
    let private catchUpGate = obj ()
    let mutable private primaryConnection: PrimaryRocksDatabase option = None
    let mutable private secondaryConnection: SecondaryRocksDatabase option = None

    let enableAuthoring () =
        lock connectionGate (fun () ->
            match primaryConnection with
            | Some database -> database
            | None ->
                let database = RocksDatabase.primary path
                try
                    // Establish the empty lexical form before authoring any terms.
                    Identity.intern database ColumnFamily.lexicalForms String.Empty |> ignore
                    primaryConnection <- Some database
                    database
                with _ ->
                    (database :> IDisposable).Dispose()
                    reraise ())

    let tryPrimary () =
        lock connectionGate (fun () -> primaryConnection)

    let primary () =
        tryPrimary ()
        |> Option.defaultWith (fun () ->
            invalidOp "Authoring has not been enabled. Call rocksdb.enableAuthoring() in the primary-owning script.")

    let secondary () =
        lock connectionGate (fun () ->
            match secondaryConnection with
            | Some database -> database
            | None ->
                let database = RocksDatabase.secondary path
                secondaryConnection <- Some database
                database)

    let catchUpWithPrimary () =
        let database = secondary ()
        lock catchUpGate (fun () -> database.catchUpWithPrimary ())

    // Existing identities are append-only. Retry a missing identity after one
    // refresh, rather than refreshing the secondary for every successful lookup.
    let tryRead (lookup: RocksDatabase -> 'ValueType option) =
        let database = secondary ()
        match lookup database with
        | Some value -> Some value
        | None ->
            lock catchUpGate (fun () -> database.catchUpWithPrimary ())
            lookup database

    // Call only after all operations using the primary have finished.
    let closeAuthoring () =
        lock connectionGate (fun () ->
            match primaryConnection with
            | None -> ()
            | Some database ->
                primaryConnection <- None
                (database :> IDisposable).Dispose())

    // Call only after all operations using this secondary have finished.
    let closeSecondary () =
        lock connectionGate (fun () ->
            match secondaryConnection with
            | None -> ()
            | Some database ->
                secondaryConnection <- None
                (database :> IDisposable).Dispose())

