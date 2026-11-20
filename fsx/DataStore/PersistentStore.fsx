#time on
fsi.PrintLength <- 1
fsi.ShowDeclarationValues <- false
open System
open System.Text
open System.IO
open System.Collections
open System.Globalization
open System.Threading
open System.Threading.Tasks
#r "nuget: LightningDB"
open LightningDB
#I @"D:\https\com\github\eristocrates\ipa\fs\DoxAletheia\src\DoxAletheia.Runtime\bin\Release\net10.0"
#r "DoxAletheia.Runtime.dll"
open DoxAletheia
open DoxAletheia.Runtime
#load @"D:\https\com\github\eristocrates\ipa\fsx\.paket\load\main.group.fsx"
open Nerdbank.MessagePack
open PolyType
open PolyType.ReflectionProvider
open Json.Pointer
open Json.Path
open Newtonsoft.Json
open Spectre.Console
open FSharp.Collections.ParallelSeq
type rdf = VocabularyProvider<"rdf", "http://www.w3.org/1999/02/22-rdf-syntax-ns#", @"D:\http\org\w3\www\1999\02\22-rdf-syntax-ns&num;\text\turtle.ttl">
let a = rdf.``type``
type jsonvalues = VocabularyProvider<"json", "https://ontology.inferal.com/modules/json-values/", @"D:\https\com\inferal\ontology\modules\json-values&sol;\text\turtle.ttl">
type fx = VocabularyProvider<"fx", "http://sparql.xyz/facade-x/ns/", @"D:\http\xyz\sparql\facade-x\ns&sol;\text\turtle.ttl">
type fxe = VocabularyProvider<"fx", "http://sparql.xyz/facade-x/engine/", @"D:\http\xyz\sparql\facade-x\engine%sol;\text\turtle.ttl">

module fdc_dataset =
    let _namespace = RdfVocabulary.personal "fdc_dataset"

module fdc =
    let _namespace = RdfVocabulary.PREFIX("fdc", "https://fdc.nal.usda.gov/fdc-datasets/")
module fxd =
    let _namespace = RdfVocabulary.PREFIX("fxd", "http://sparql.xyz/facade-x/data/")

let lmdbDirectory = Directory.CreateDirectory @"D:\Persistence\LMDB\commonplace"
let GiB = 1024L * 1024L * 1024L
let mapSize = int64 100 * GiB
let bytesToGiB (bytes: int64) = float bytes / 1024.0 / 1024.0 / 1024.0
let mutable batchSize = 250_000

let environment = new LightningEnvironment(lmdbDirectory.FullName)
environment.MapSize <- mapSize
environment.MaxDatabases <- 30

environment.Open()
type LightningEnvironment with
    member this.stats =

        let info = this.Info
        let stat = this.EnvironmentStats

        let pageSize = int64 stat.PageSize

        let usedBytes = (int64 info.LastPageNumber + 1L) * pageSize

        let mapSize = info.MapSize

        let remainingBytes = mapSize - usedBytes

        let usedPercent = (float usedBytes / float mapSize) * 100.0

        printfn ""
        printfn "LMDB Environment"
        printfn "----------------"
        printfn "Page Size:        %i bytes" pageSize
        printfn "Last Page Number: %i" info.LastPageNumber
        printfn "Map Size:         %.2f GiB" (bytesToGiB mapSize)
        printfn "Used:             %.2f GiB" (bytesToGiB usedBytes)
        printfn "Remaining:        %.2f GiB" (bytesToGiB remainingBytes)
        printfn "Usage:            %.2f%%" usedPercent
        printfn ""


type BinaryCodec<'Value> = {
    encode: 'Value -> byte[]
    decode: byte[] -> 'Value
}
module BinaryCodec =
    let UInt32Codec: BinaryCodec<UInt32> = {
        encode = fun (value: UInt32) -> BitConverter.GetBytes(value)
        decode = fun (bytes: byte array) -> BitConverter.ToUInt32(bytes, 0)
    }
    let messagePack<'Value> () : BinaryCodec<'Value> =

        let serializer = MessagePackSerializer()

        let shape = ReflectionTypeShapeProvider.Default.GetTypeShapeOrThrow<'Value>()

        {
            encode =
                fun value ->
                    let localValue = value
                    serializer.Serialize(&localValue, shape)

            decode = fun bytes -> serializer.Deserialize(bytes, shape)
        }

type UInt32 with
    static member encodeKey(integer: UInt32) = BitConverter.GetBytes(integer)
    static member encodeBigEndian(integer: UInt32) =
        let bytes = BitConverter.GetBytes(integer)


        if BitConverter.IsLittleEndian then
            Array.Reverse(bytes)

        bytes

type DataStore<'Key, 'Value> = {
    database: LightningDatabase
    keyCodec: BinaryCodec<'Key>
    valueCodec: BinaryCodec<'Value>
    fixedValueByteLength: int option
} with

    member this.encodeKey(key: 'Key) : byte[] = this.keyCodec.encode key
    member this.decodeKey(bytes: byte[]) = this.keyCodec.decode bytes
    member this.tryEncodeValue(value: 'Value) : Result<byte[], int * int> =

        let encodedValue: byte[] = this.valueCodec.encode value

        match this.fixedValueByteLength with
        | Some expectedLength when encodedValue.Length <> expectedLength -> Error(expectedLength, encodedValue.Length)

        | _ -> Ok encodedValue
type WriteOperation =
    | WriteOpen of MDBResultCode
    | WriteCommit of MDBResultCode
    | WriteUpsert of MDBResultCode
    | WriteInsert of MDBResultCode
    | WriteDelete of MDBResultCode

    member this.result =
        match this with
        | WriteOpen result -> result
        | WriteCommit result -> result
        | WriteUpsert result -> result
        | WriteInsert result -> result
        | WriteDelete result -> result
    static member shouldPreventCommit(operation: WriteOperation) : bool =
        match operation with
        | WriteOpen MDBResultCode.Success
        | WriteCommit MDBResultCode.Success
        | WriteUpsert MDBResultCode.Success
        | WriteUpsert MDBResultCode.KeyExist
        | WriteInsert MDBResultCode.Success
        | WriteInsert MDBResultCode.KeyExist
        | WriteDelete MDBResultCode.Success
        | WriteDelete MDBResultCode.NotFound -> false

        | _ -> true
type TypedDatabase<'Key, 'Value> =
    private
    | KeyValueStore of DataStore<'Key, 'Value>
    | KeyValueCollection of DataStore<'Key, 'Value>
    | KeyFixedValueCollection of DataStore<'Key, 'Value>
    | UInt32KeyValueStore of DataStore<'Key, 'Value>
    | UInt32KeyValueCollection of DataStore<'Key, 'Value>
    | UInt32KeyUInt32ValueCollection of DataStore<'Key, 'Value>

    member this.store =
        match this with
        | KeyValueStore store -> store
        | KeyValueCollection store -> store
        | KeyFixedValueCollection store -> store
        | UInt32KeyValueStore store -> store
        | UInt32KeyValueCollection store -> store
        | UInt32KeyUInt32ValueCollection store -> store
    member this.isCollection: bool =
        match this with
        | KeyValueStore _
        | UInt32KeyValueStore _ -> false

        | KeyValueCollection _
        | KeyFixedValueCollection _
        | UInt32KeyValueCollection _
        | UInt32KeyUInt32ValueCollection _ -> true
    member this.database = this.store.database
    member this.keyCodec = this.store.keyCodec
    member this.valueCodec = this.store.valueCodec
    member this.encodeKey(key: 'Key) = this.keyCodec.encode key

    member this.decodeKey(bytes: byte[]) = this.keyCodec.decode bytes

type WriteTransaction =
    private
    | WriteTransaction of LightningTransaction

    static member ofEnvironment(environment: LightningEnvironment) =
        environment.BeginTransaction() |> WriteTransaction
    member this.transaction =
        match this with
        | WriteTransaction transaction -> transaction
    member this.Commit() = this.transaction.Commit()
    member this.Dispose() = this.transaction.Dispose()
    member this.CommitDispose() =
        this.Commit() |> ignore
        this.Dispose()
type ReadTransaction =
    private
    | ReadTransaction of LightningTransaction

    static member ofEnvironment(environment: LightningEnvironment) =
        environment.BeginTransaction(TransactionBeginFlags.ReadOnly) |> ReadTransaction
    member this.transaction =
        match this with
        | ReadTransaction transaction -> transaction
    member this.Dispose() = this.transaction.Dispose()

type WriteTransactionBuilder(write: WriteTransaction) =
    let writeOperations = ResizeArray<WriteOperation>()
    let trackOperation (writeOperation: WriteOperation) =
        writeOperations.Add(writeOperation)
        writeOperation
    let transaction = write.transaction
    [<CustomOperation("currentTransaction", MaintainsVariableSpaceUsingBind = true, AllowIntoPattern = true)>]
    member _.CurrentTransaction(_previousState: 'StateType) : LightningTransaction =

        write.transaction
    [<CustomOperation("Upsert", MaintainsVariableSpaceUsingBind = true, AllowIntoPattern = true)>]
    member _.Upsert<'Key, 'Value, 'StateType>(_previousState: 'StateType, typedDatabase: TypedDatabase<'Key, 'Value>, entry: 'Key * 'Value) =

        let key, value = entry

        let keyBytes: byte[] = typedDatabase.encodeKey key


        let options: PutOptions =
            if typedDatabase.isCollection then
                PutOptions.NoDuplicateData
            else
                PutOptions.None
        match typedDatabase.store.tryEncodeValue value with
        | Ok valueBytes ->
            transaction.Put(typedDatabase.database, keyBytes, valueBytes, options)
            |> WriteUpsert
            |> trackOperation,
            value

        | Error(expectedLength, actualLength) ->
            printfn "Expected length %d:\n Actual length: %d" expectedLength actualLength
            WriteUpsert MDBResultCode.BadValSize |> trackOperation, value

    [<CustomOperation("Insert", MaintainsVariableSpaceUsingBind = true, AllowIntoPattern = true)>]
    member this.Insert<'Key, 'Value, 'StateType>(_previousState: 'StateType, typedDatabase: TypedDatabase<'Key, 'Value>, entry: 'Key * 'Value) =

        let key, value = entry

        let keyBytes: byte[] = typedDatabase.encodeKey key

        let options: PutOptions =
            if typedDatabase.isCollection then
                PutOptions.NoDuplicateData
            else
                PutOptions.NoOverwrite

        match typedDatabase.store.tryEncodeValue value with
        | Ok valueBytes ->
            transaction.Put(typedDatabase.database, keyBytes, valueBytes, options)
            |> WriteInsert
            |> trackOperation,
            value

        | Error(expectedLength, actualLength) ->
            printfn "Expected length %d:\n Actual length: %d" expectedLength actualLength
            WriteInsert MDBResultCode.BadValSize |> trackOperation, value

    [<CustomOperation("InsertMany", MaintainsVariableSpaceUsingBind = true, AllowIntoPattern = true)>]
    member this.InsertMany<'Key, 'Value, 'StateType>
        (
            _previousState: 'StateType,
            typedDatabase: TypedDatabase<'Key, 'Value>,
            [<ProjectionParameter>] getHeadEntry: 'StateType -> ('Key * 'Value),
            [<ProjectionParameter>] getTailEntries: 'StateType -> seq<'Key * 'Value>
        ) =
        let headEntry = getHeadEntry _previousState
        let tailEntries = getTailEntries _previousState
        let mutable lastOperation = this.Insert((), typedDatabase, headEntry)

        for tailEntry in tailEntries do
            lastOperation <- this.Insert((), typedDatabase, tailEntry)
        lastOperation




    [<CustomOperation("Delete", MaintainsVariableSpaceUsingBind = true, AllowIntoPattern = true)>]
    member this.Delete<'Key, 'Value, 'StateType>(_previousState: 'StateType, typedDatabase: TypedDatabase<'Key, 'Value>, key: 'Key) =

        let keyBytes: byte[] = typedDatabase.encodeKey key

        transaction.Delete(typedDatabase.database, keyBytes)
        |> WriteDelete
        |> trackOperation,
        key
    member _.For<'ItemType, 'ResultType>(sequence: seq<'ItemType>, processItem: 'ItemType -> 'ResultType) : unit =

        for item in sequence do
            processItem item |> ignore
    member _.Yield<'StateType>(state: 'StateType) : 'StateType =

        state
    member _.Bind(value: 'ValueType, processValue: 'ValueType -> 'OutputType) : 'OutputType =

        processValue value
    member this.Return(value: 'ValueType) : 'ValueType = value
    member _.Delay<'ResultType>(evaluate: unit -> 'ResultType) : unit -> 'ResultType =

        evaluate
    member _.Run<'ValueType>(processValue: unit -> WriteOperation * 'ValueType) : Result<WriteOperation array, WriteOperation array> * 'ValueType =
        use activeTransaction: LightningTransaction = transaction
        let lastOperation, value = processValue ()

        let maybeCriticalFailure: WriteOperation option = writeOperations |> Seq.tryFind WriteOperation.shouldPreventCommit

        match maybeCriticalFailure with
        | Some failure -> Error(writeOperations |> Seq.toArray), value
        | None ->
            let commitOperation: WriteOperation = activeTransaction.Commit() |> WriteCommit |> trackOperation

            let results: WriteOperation array = writeOperations.ToArray()

            match commitOperation.result with
            | MDBResultCode.Success -> Ok results, value

            | _ -> Error results, value

type ReadTransactionBuilder(read: ReadTransaction) as this =

    let transaction = read.transaction

    [<CustomOperation("ContainsKey", MaintainsVariableSpaceUsingBind = true, AllowIntoPattern = true)>]
    member _.ContainsKey<'Key, 'Value>(_previousState: unit, typedDatabase: TypedDatabase<'Key, 'Value>, key: 'Key) : bool =

        let keyBytes: byte[] = typedDatabase.encodeKey key

        let struct (resultCode, _, _) = transaction.Get(typedDatabase.database, keyBytes)

        match resultCode with
        | MDBResultCode.Success -> true
        | MDBResultCode.NotFound -> false
        | error -> failwithf "LMDB ContainsKey failed: %A" error

    [<CustomOperation("Count", MaintainsVariableSpaceUsingBind = true, AllowIntoPattern = true)>]
    member _.Count<'Key, 'Value>(_previousState: unit, typedDatabase: TypedDatabase<'Key, 'Value>) : int64 =

        transaction.GetEntriesCount(typedDatabase.database)
    [<CustomOperation("TryGet", MaintainsVariableSpaceUsingBind = true, AllowIntoPattern = true)>]
    member this.TryGet<'Key, 'Value>(_previousState: unit, typedDatabase: TypedDatabase<'Key, 'Value>, key: 'Key) : 'Value option =

        let keyBytes: byte[] = typedDatabase.encodeKey key

        let struct (resultCode, _, storedValue) = transaction.Get(typedDatabase.database, keyBytes)

        match resultCode with
        | MDBResultCode.Success ->
            let valueBytes: byte[] = storedValue.CopyToNewArray()

            let value: 'Value = typedDatabase.valueCodec.decode valueBytes

            Some value

        | MDBResultCode.NotFound -> None

        | error -> failwithf "LMDB Get failed: %A" error


    [<CustomOperation("Get", MaintainsVariableSpaceUsingBind = true, AllowIntoPattern = true)>]
    member _.Get<'Key, 'Value>(_previousState: unit, typedDatabase: TypedDatabase<'Key, 'Value>, key: 'Key) : 'Value =
        this.TryGet((), typedDatabase, key) |> Option.get
    [<CustomOperation("KeySeq", MaintainsVariableSpaceUsingBind = true, AllowIntoPattern = true)>]
    member _.KeySeq<'Key, 'Value, 'StateType>(_previousState: 'StateType, typedDatabase: TypedDatabase<'Key, 'Value>) : seq<'Key> =

        seq {
            use cursor = transaction.CreateCursor(typedDatabase.database)

            let mutable current = cursor.First()
            let mutable completed = false

            while not completed do

                let struct (resultCode, storedKey, _) = current

                match resultCode with
                | MDBResultCode.Success ->

                    let key: 'Key = storedKey.CopyToNewArray() |> typedDatabase.decodeKey

                    yield key

                    current <-
                        if typedDatabase.isCollection then
                            cursor.NextNoDuplicate()
                        else
                            cursor.Next()

                | MDBResultCode.NotFound -> completed <- true

                | error -> failwithf "LMDB KeySeq failed: %A" error
        }

    member _.For<'ItemType, 'ResultType>(sequence: seq<'ItemType>, processItem: 'ItemType -> 'ResultType) : unit =

        for item in sequence do
            processItem item |> ignore

    member _.Yield<'StateType>(state: 'StateType) : 'StateType =

        state
    member _.Bind<'ValueType, 'OutputType>(value: 'ValueType, processValue: 'ValueType -> 'OutputType) : 'OutputType =

        processValue value

    member _.Return<'ValueType>(value: 'ValueType) : 'ValueType =

        value

    member _.Delay<'ValueType>(evaluate: unit -> 'ValueType) : unit -> 'ValueType =

        evaluate

    member _.Run<'ValueType>(evaluate: unit -> 'ValueType) : 'ValueType =

        use transaction = read.transaction
        evaluate ()
    [<CustomOperation("GetAll", MaintainsVariableSpaceUsingBind = true, AllowIntoPattern = true)>]
    member _.GetAll<'Key, 'Value>(_previousState: unit, typedDatabase: TypedDatabase<'Key, 'Value>, key: 'Key) : 'Value array =

        if not typedDatabase.isCollection then

            this.TryGet((), typedDatabase, key) |> Option.toArray

        else

            let keyBytes: byte[] = typedDatabase.encodeKey key

            use cursor = transaction.CreateCursor(typedDatabase.database)

            let decodeValue (storedValue: MDBValue) : 'Value =
                storedValue.CopyToNewArray() |> typedDatabase.valueCodec.decode

            let struct (resultCode, _, firstValue) = cursor.SetKey(keyBytes)

            match resultCode with
            | MDBResultCode.NotFound -> [||]

            | MDBResultCode.Success ->

                let values = ResizeArray<'Value>()

                values.Add(decodeValue firstValue)

                let mutable completed = false

                while not completed do

                    let struct (nextResultCode, _, nextValue) = cursor.NextDuplicate()

                    match nextResultCode with
                    | MDBResultCode.Success -> values.Add(decodeValue nextValue)

                    | MDBResultCode.NotFound -> completed <- true

                    | error -> failwithf "LMDB GetAll failed: %A" error

                values.ToArray()

            | error -> failwithf "LMDB GetAll failed: %A" error

type LightningEnvironment with
    member this.read = ReadTransactionBuilder(ReadTransaction.ofEnvironment this)
    member this.write = WriteTransactionBuilder(WriteTransaction.ofEnvironment this)
type TypedDatabase<'Key, 'Value> with

    static member OpenKeyValueStore<'Key, 'Value>(name: string) =
        environment.write {
            currentTransaction into transaction

            let database: LightningDatabase = transaction.OpenDatabase(name, DatabaseConfiguration(Flags = DatabaseOpenFlags.Create))

            return
                WriteOpen MDBResultCode.Success,
                KeyValueStore {
                    database = database
                    keyCodec = BinaryCodec.messagePack<'Key> ()
                    valueCodec = BinaryCodec.messagePack<'Value> ()
                    fixedValueByteLength = None
                }
        }

    static member OpenKeyValueCollection<'Key, 'Value>(encodeKey: 'Key -> byte[]) =
        fun (name: string) ->
            environment.write {
                currentTransaction into transaction

                let database: LightningDatabase =
                    transaction.OpenDatabase(name, DatabaseConfiguration(Flags = (DatabaseOpenFlags.Create ||| DatabaseOpenFlags.DuplicatesSort)))

                return
                    WriteOpen MDBResultCode.Success,
                    KeyValueCollection {
                        database = database
                        keyCodec = BinaryCodec.messagePack<'Key> ()
                        valueCodec = BinaryCodec.messagePack<'Value> ()
                        fixedValueByteLength = None
                    }
            }
    static member OpenKeyFixedValueCollection<'Key, 'Value>(encodeKey: 'Key -> byte[]) =
        fun (byteLength: int) ->
            fun (name: string) ->
                environment.write {
                    currentTransaction into transaction

                    let database: LightningDatabase =
                        transaction.OpenDatabase(
                            name,
                            DatabaseConfiguration(
                                Flags =
                                    (DatabaseOpenFlags.Create
                                     ||| DatabaseOpenFlags.DuplicatesSort
                                     ||| DatabaseOpenFlags.DuplicatesFixed)
                            )
                        )

                    return
                        WriteOpen MDBResultCode.Success,
                        KeyFixedValueCollection {
                            database = database
                            keyCodec = BinaryCodec.messagePack<'Key> ()
                            valueCodec = BinaryCodec.messagePack<'Value> ()
                            fixedValueByteLength = Some byteLength
                        }
                }


    static member OpenUInt32KeyValueStore<'Value>(name: string) : Result<WriteOperation array, WriteOperation array> * TypedDatabase<UInt32, 'Value> =

        environment.write {
            currentTransaction into transaction

            let database: LightningDatabase = transaction.OpenDatabase(name, DatabaseConfiguration(Flags = (DatabaseOpenFlags.Create ||| DatabaseOpenFlags.IntegerKey)))

            return
                WriteOpen MDBResultCode.Success,
                UInt32KeyValueStore {
                    database = database
                    keyCodec = BinaryCodec.UInt32Codec
                    valueCodec = BinaryCodec.messagePack<'Value> ()
                    fixedValueByteLength = None
                }
        }
    static member OpenUInt32KeyValueCollection<'Value>(name: string) : Result<WriteOperation array, WriteOperation array> * TypedDatabase<UInt32, 'Value> =
        environment.write {
            currentTransaction into transaction

            let database: LightningDatabase =
                transaction.OpenDatabase(
                    name,
                    DatabaseConfiguration(
                        Flags =
                            (DatabaseOpenFlags.Create
                             ||| DatabaseOpenFlags.IntegerKey
                             ||| DatabaseOpenFlags.DuplicatesSort)
                    )
                )

            return
                WriteOpen MDBResultCode.Success,
                UInt32KeyValueCollection {
                    database = database
                    keyCodec = BinaryCodec.UInt32Codec
                    valueCodec = BinaryCodec.messagePack<'Value> ()
                    fixedValueByteLength = None
                }
        }
    static member OpenUInt32KeyUInt32ValueCollection(name: string) : Result<WriteOperation array, WriteOperation array> * TypedDatabase<UInt32, UInt32> =
        environment.write {
            currentTransaction into transaction

            let database: LightningDatabase =
                transaction.OpenDatabase(
                    name,
                    DatabaseConfiguration(
                        Flags =
                            (DatabaseOpenFlags.Create
                             ||| DatabaseOpenFlags.IntegerKey
                             ||| DatabaseOpenFlags.DuplicatesSort
                             ||| DatabaseOpenFlags.DuplicatesFixed
                             ||| DatabaseOpenFlags.IntegerDuplicates)
                    )
                )

            return
                WriteOpen MDBResultCode.Success,
                UInt32KeyUInt32ValueCollection {
                    database = database
                    keyCodec = BinaryCodec.UInt32Codec
                    valueCodec = BinaryCodec.UInt32Codec
                    fixedValueByteLength = Some 4
                }
        }



type JsonLineStackFrame = {
    pointer: JsonPointer
    path: JsonPath
    isArray: bool
    mutable nextIndex: int
    mutable propertyName: string option
}

type JsonLine =
    | JsonObjectLine of pointer: JsonPointer * path: JsonPath
    | JsonArrayLine of pointer: JsonPointer * path: JsonPath
    | JsonStringLine of pointer: JsonPointer * path: JsonPath * value: string
    | JsonNumberLine of pointer: JsonPointer * path: JsonPath * value: string
    | JsonBooleanLine of pointer: JsonPointer * path: JsonPath * value: bool
    | JsonNullLine of pointer: JsonPointer * path: JsonPath


    member this.pointer =
        match this with
        | JsonObjectLine(pointer, _)
        | JsonArrayLine(pointer, _)
        | JsonStringLine(pointer, _, _)
        | JsonNumberLine(pointer, _, _)
        | JsonBooleanLine(pointer, _, _)
        | JsonNullLine(pointer, _) -> pointer

    member this.path =
        match this with
        | JsonObjectLine(_, path)
        | JsonArrayLine(_, path)
        | JsonStringLine(_, path, _)
        | JsonNumberLine(_, path, _)
        | JsonBooleanLine(_, path, _)
        | JsonNullLine(_, path) -> path


    member this.isContainer =
        match this with
        | JsonObjectLine _
        | JsonArrayLine _ -> true
        | _ -> false

    member this.isRoot = this.isContainer && this.path.ToString() = "$"
    member this.isNonRoot = not this.isRoot
    member this.isNonRootContainer = this.isContainer && this.isNonRoot

    static member keyValue(jsonLine: JsonLine) =
        match jsonLine.pointer.ToString() with
        | "" -> "/", jsonLine
        | pointer -> pointer, jsonLine
    static member stream(file: FileInfo) : seq<JsonLine> =
        seq {
            use fileStream = File.OpenRead(file.FullName)
            use text = new StreamReader(fileStream)
            use reader = new JsonTextReader(text)

            reader.DateParseHandling <- DateParseHandling.None

            let containers = Generic.Stack<JsonLineStackFrame>()

            let nextLocation () =
                if containers.Count = 0 then
                    JsonPointer.Empty, JsonPath.Root
                else
                    let parent = containers.Peek()

                    if parent.isArray then
                        let index = parent.nextIndex
                        parent.nextIndex <- index + 1

                        parent.pointer.Combine(index), parent.path.Append(index)

                    else
                        match parent.propertyName with
                        | Some propertyName ->
                            parent.propertyName <- None

                            let path =
                                if propertyName = "" then
                                    JsonPath.Parse(parent.path.ToString() + "[\"\"]")
                                else
                                    parent.path.Append(propertyName)

                            parent.pointer.Combine(propertyName), path

                        | None -> failwith "Expected JSON property name."

            while reader.Read() do
                match reader.TokenType with

                | JsonToken.PropertyName -> containers.Peek().propertyName <- Some(string reader.Value)

                | JsonToken.StartObject ->
                    let pointer, path = nextLocation ()

                    containers.Push {
                        pointer = pointer
                        path = path
                        isArray = false
                        nextIndex = 0
                        propertyName = None
                    }

                    yield JsonObjectLine(pointer, path)

                | JsonToken.StartArray ->
                    let pointer, path = nextLocation ()

                    containers.Push {
                        pointer = pointer
                        path = path
                        isArray = true
                        nextIndex = 0
                        propertyName = None
                    }

                    yield JsonArrayLine(pointer, path)

                | JsonToken.EndObject
                | JsonToken.EndArray -> containers.Pop() |> ignore

                | JsonToken.String ->
                    let pointer, path = nextLocation ()

                    yield JsonStringLine(pointer, path, string reader.Value)

                | JsonToken.Integer
                | JsonToken.Float ->
                    let pointer, path = nextLocation ()

                    yield JsonNumberLine(pointer, path, Convert.ToString(reader.Value, CultureInfo.InvariantCulture))

                | JsonToken.Boolean ->
                    let pointer, path = nextLocation ()

                    yield JsonBooleanLine(pointer, path, unbox<bool> reader.Value)

                | JsonToken.Null ->
                    let pointer, path = nextLocation ()

                    yield JsonNullLine(pointer, path)

                | JsonToken.Comment -> ()

                | token -> failwithf "Unsupported JSON token: %A" token
        }

module JsonNumber =

    let decimalLexicalForm (lexicalForm: string) : string =

        if not (System.Text.RegularExpressions.Regex.IsMatch(lexicalForm, @"^-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?$")) then
            invalidArg (nameof lexicalForm) "Invalid JSON number"

        let exponentIndex = lexicalForm.IndexOfAny([| 'e'; 'E' |])

        if exponentIndex < 0 then
            lexicalForm
        else
            let significand = lexicalForm[.. exponentIndex - 1]
            let exponent = Int64.Parse(lexicalForm[exponentIndex + 1 ..], Globalization.CultureInfo.InvariantCulture)

            let negative = significand.StartsWith("-")
            let unsigned = if negative then significand[1..] else significand

            let decimalIndex = unsigned.IndexOf('.')

            let integerDigits =
                if decimalIndex < 0 then
                    unsigned
                else
                    unsigned[.. decimalIndex - 1]

            let fractionalDigits =
                if decimalIndex < 0 then
                    ""
                else
                    unsigned[decimalIndex + 1 ..]

            let digits = integerDigits + fractionalDigits
            let position = int64 integerDigits.Length + exponent

            // Prevent unbounded allocation from extreme exponents.
            let outputLength = max (int64 digits.Length) (abs position) + 2L

            if outputLength > 1_000_000L then
                invalidArg (nameof lexicalForm) "Expanded decimal exceeds size limit"

            let expanded =
                if position <= 0L then
                    "0." + String('0', int -position) + digits
                elif position >= int64 digits.Length then
                    digits + String('0', int (position - int64 digits.Length))
                else
                    digits[.. int position - 1] + "." + digits[int position ..]

            (if negative then "-" else "") + expanded

type JsonPointer with

    member this.tryParent = this.GetParent() |> Option.ofNullable

    member this.parent = this.tryParent.Value

    member this.isDescendantOf(ancestor: JsonPointer) =
        match this.tryParent with
        | None -> false
        | Some parent when parent = ancestor -> true
        | Some parent -> parent.isDescendantOf (ancestor)
type FxSlot =
    | NumberSlot of int
    | StringSlot of string

    member this.segment =
        match this with
        | NumberSlot index -> string index
        | StringSlot name -> name
    member this.PrefixedName(vocabulary: RdfVocabulary) =
        match this with
        | StringSlot localName -> vocabulary.curie localName |> IriPredicate
        | NumberSlot index -> rdf.vocabulary'.curie $"_{index + 1}" |> IriPredicate
    member this.Iri = this.PrefixedName fxd._namespace
    member this.nameLiteral =
        match this with
        | StringSlot localName -> localName.rdfString
        | NumberSlot index -> Literal.autotyped index
type JsonPath with
    member this.FxSlot =
        let lastSegment = this.Segments |> Array.last
        match lastSegment.Selectors |> Array.last with
        | :? NameSelector as selector -> StringSlot selector.Name
        | :? IndexSelector as selector -> NumberSlot selector.Index
type RdfVocabulary with
    member this.curie(jsonPointer: JsonPointer) =
        fun (sourceName: string) ->
            let localName = $"{sourceName}{jsonPointer.ToString()}"
            this.curie localName
    member this.curie(slot: FxSlot) =
        fun (jsonPointer: JsonPointer) ->
            fun (sourceName: string) ->
                let localName = $"{sourceName}{jsonPointer}?{slot.segment}"
                this.curie localName

type JsonLine with
    member this.triplify(sourceName: string) : seq<NormativeTriple> =
        seq {
            let subject = sourceName |> fdc._namespace.curie this.pointer

            let jsonNull = jsonvalues.NamedIndividual'.``null``

            let valueResource =
                match this with
                | JsonNullLine _ -> jsonNull.Iri
                | _ -> subject

            // Every non-root value is associated with a member
            // or an element of its containing JSON value.
            if this.pointer <> JsonPointer.Empty then

                let parentPointer = this.pointer.parent

                let parent = sourceName |> fdc._namespace.curie parentPointer

                match this.path.FxSlot with

                | StringSlot name ->

                    let memberOccurrence = sourceName |> fdc._namespace.curie this.path.FxSlot parentPointer

                    yield memberOccurrence --/ a /-> jsonvalues.``Member'JSON object member``

                    yield parent --/ jsonvalues.hasMember /-> memberOccurrence

                    yield memberOccurrence --/ jsonvalues.memberOfObject /-> parent

                    yield memberOccurrence --/ jsonvalues.memberName /-> name.literal

                    yield memberOccurrence --/ jsonvalues.memberValue /-> valueResource
                    yield
                        valueResource
                        --/ (jsonvalues.vocabulary'.predicate "valueOfMember") /-> memberOccurrence

                | NumberSlot index ->

                    let elementOccurrence = sourceName |> fdc._namespace.curie this.path.FxSlot parentPointer

                    yield elementOccurrence --/ a /-> (jsonvalues.vocabulary'.curie "Element")

                    yield parent --/ jsonvalues.hasElement /-> elementOccurrence

                    yield elementOccurrence --/ jsonvalues.elementOfArray /-> parent

                    yield elementOccurrence --/ jsonvalues.elementIndex /-> Literal.autotyped index

                    yield elementOccurrence --/ jsonvalues.elementValue /-> valueResource
                    yield
                        valueResource
                        --/ (jsonvalues.vocabulary'.predicate "valueOfElement") /-> elementOccurrence

                (*
                // Retain the independent Façade-X projection.
                yield
                    parent
                    --/ this.path.FxSlot.Iri /->
                    valueResource
*)

                // Façade-X projection.
                let slot = this.path.FxSlot.Iri

                match this with
                | JsonObjectLine _
                | JsonArrayLine _ -> yield parent --/ slot /-> subject

                | JsonStringLine(_, _, value) -> yield parent --/ slot /-> value.literal

                | JsonNumberLine(_, _, value) ->
                    let decimalLiteral = JsonNumber.decimalLexicalForm value ^^ xsd.decimal

                    yield parent --/ slot /-> decimalLiteral

                | JsonBooleanLine(_, _, value) -> yield parent --/ slot /-> Literal.autotyped value

                | JsonNullLine _ -> ()

            // Describe the JSON value itself.
            match this with

            | JsonObjectLine(pointer, _) ->

                if pointer = JsonPointer.Empty then
                    yield subject --/ a /-> fx.Root.Iri
                    yield subject --/ a /-> jsonvalues.``Object'JSON object``

            | JsonArrayLine(pointer, _) ->

                if pointer = JsonPointer.Empty then
                    yield subject --/ a /-> fx.Root.Iri
                    yield subject --/ a /-> jsonvalues.``Array'JSON array``

            | JsonStringLine(_, _, value) ->

                yield subject --/ a /-> jsonvalues.``String'JSON string``

                yield subject --/ jsonvalues.stringValue /-> value.literal

            | JsonNumberLine(_, _, value) ->

                yield subject --/ a /-> jsonvalues.``Number'JSON number``

                yield subject --/ jsonvalues.numberLexicalForm /-> value.literal

            | JsonBooleanLine(_, _, value) ->

                yield subject --/ a /-> jsonvalues.``Boolean'JSON boolean``

                yield subject --/ jsonvalues.booleanValue /-> Literal.autotyped value

            | JsonNullLine _ ->
                // json:null is the ontology-defined singleton.
                // Its containment was already emitted above.
                ()
        }

module branded_food =
    let jsonFile = FileInfo @"D:\https\gov\usda\nal\fdc\fdc-datasets\FoodData_Central_branded_food_json_2026-10-29.json"
    let jsonl = JsonLine.stream jsonFile
    let _, database = "branded_food" |> TypedDatabase<string, JsonLine>.OpenKeyValueStore

let chunkJsonLines (chunkSize: int) (cancellationToken: CancellationToken) : Task<Result<unit, WriteOperation array>> =

    Task.Run(
        Func<Result<unit, WriteOperation array>>(fun () ->

            let existingEntryCount: int64 =
                environment.read {
                    Count branded_food.database into count
                    return count
                }
            let batches: seq<JsonLine array> =
                branded_food.jsonl
                |> Seq.skip (int existingEntryCount)
                |> Seq.chunkBySize chunkSize

            let maybeFailure: WriteOperation array option =
                batches
                |> Seq.tryPick (fun batch ->
                    printfn "%A - currently %d entries" DateTime.Now (environment.read { Count branded_food.database })
                    cancellationToken.ThrowIfCancellationRequested()

                    let result, _ =
                        environment.write {
                            let headEntry = batch |> Seq.head |> JsonLine.keyValue
                            let tailEntries = batch |> Seq.skip 1 |> Seq.map JsonLine.keyValue

                            InsertMany branded_food.database headEntry tailEntries
                        }

                    match result with
                    | Ok _ -> None
                    | Error operations -> Some operations)

            cancellationToken.ThrowIfCancellationRequested()

            match maybeFailure with
            | Some failure -> Error failure
            | None -> Ok()),
        cancellationToken
    )

let cancellationSource = new CancellationTokenSource()
(*
cancellationSource.Cancel()
*)
let chunkSize = 1_000_000
let progressDisplay =
    AnsiConsole
        .Progress()
        .Columns(
            [|
                TaskDescriptionColumn() :> ProgressColumn
                ProgressBarColumn() :> ProgressColumn
                PercentageColumn() :> ProgressColumn
                ElapsedTimeColumn() :> ProgressColumn
                RemainingTimeColumn() :> ProgressColumn
            |]
        )

(*
let writingTask = cancellationSource.Token |> chunkJsonLines chunkSize
writingTask.Status
let taskResult = writingTask.Result
*)

let longestKey (cancellationToken: CancellationToken) =
    Task.Run(fun () ->
        progressDisplay.Start(fun (context: ProgressContext) ->

            let progress = context.AddTask("KeySeq.maxBy key.Length", maxValue = float (environment.read { Count branded_food.database }))

            environment.read {
                KeySeq branded_food.database into keys
                return
                    keys
                    |> Seq.maxBy (fun key ->
                        cancellationToken.ThrowIfCancellationRequested()
                        progress.Increment(1.0)
                        key.Length)
            }))

let keys =
    environment.read {
        KeySeq branded_food.database into keyseq
        return keyseq |> Seq.take 10 |> Seq.toArray
    }
environment.read { Get branded_food.database keys[1] }

let values =
    keys
    |> Array.Parallel.map (fun key ->

        environment.read { Get branded_food.database key }

    )
