module Doxa.Aletheia.Persistence.RocksID


open Doxa.Aletheia
open Doxa.Aletheia.UnitsOfMeasure
open Extensions.Span
open Extensions.PublicSuffix
open Extensions.Antlr
open Persistence.RocksDB


open Antlr4.Runtime
open Blake3
open FSharp.NativeInterop
open GCore.Antlr.Grammers.Iri
open Nager.PublicSuffix
open RocksDbSharp
open System
open System.Buffers.Binary
open System.Runtime.CompilerServices
open System.Text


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

          PublicSuffixLabelCount = tryPublicSuffixLabelCount DomainInfo.parser rawLabels }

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
