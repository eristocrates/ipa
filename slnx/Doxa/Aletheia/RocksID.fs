module Doxa.Aletheia.Persistence.RocksID


open Doxa.Aletheia
open Doxa.Aletheia.UnitsOfMeasure
open Extensions.PublicSuffix
open Extensions.Antlr
open Persistence.RocksDB


open Antlr4.Runtime
open GCore.Antlr.Grammers.Iri
open Nager.PublicSuffix
open System
open System.Text


[<Measure>]
type lexicalFormID

module Lexical =

    [<Measure>]
    type form =
        static member string(value: string) : string<form> = Unsafe.cast value

    module form =

        let intern (database: PrimaryRocksDatabase) (text: string) : uint64<lexicalFormID> =

            Identity.intern database ColumnFamily.lexicalForms text |> Unsafe.cast

        let findExtant (database: RocksDatabase) (text: string) : uint64<lexicalFormID> =

            Identity.findExtant database ColumnFamily.lexicalForms text |> Unsafe.cast

        let tryText (database: RocksDatabase) (identity: uint64<lexicalFormID>) =

            Identity.tryText database ColumnFamily.lexicalForms (UMX.untag identity)

    [<Measure>]
    type utf8 =
        static member string(value: string) : bytearray<utf8> =
            Encoding.UTF8.GetBytes(value) |> Unsafe.cast

        static member form(value: string<form>) : bytearray<utf8> =
            UMX.untag value |> Encoding.UTF8.GetBytes |> Unsafe.cast


let nilForm (database: RocksDatabase) : uint64<lexicalFormID> =
    Lexical.form.findExtant database String.Empty


[<Measure>]
type registeredNameID

module RegisteredName =


    [<Struct>]
    type Value =
        { LabelIDs: uint64<lexicalFormID>[]
          PublicSuffixLabelCount: int option }

    let intern (database: PrimaryRocksDatabase) (rawRegisteredName: string) : uint64<registeredNameID> =

        rawRegisteredName.Split([| '.' |], StringSplitOptions.None)
        |> Array.iter (Lexical.form.intern database >> ignore)

        Identity.intern database ColumnFamily.registeredNames rawRegisteredName
        |> Unsafe.cast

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

    let fromStoredText (database: RocksDatabase) (rawRegisteredName: string) : Value =
        let rawLabels = rawRegisteredName.Split([| '.' |], StringSplitOptions.None)

        { LabelIDs = rawLabels |> Array.map (Lexical.form.findExtant database)

          PublicSuffixLabelCount = tryPublicSuffixLabelCount DomainInfo.parser rawLabels }

    let private meaningfulCount (database: RocksDatabase) (value: Value) =
        let n = value.LabelIDs.Length

        if n > 1 && value.LabelIDs.[n - 1] = nilForm database then
            n - 1
        else
            n

    let publicSuffixLabelIDs (database: RocksDatabase) (value: Value) =
        match value.PublicSuffixLabelCount with
        | Some count when count > 0 && count <= meaningfulCount database value ->
            let ending = meaningfulCount database value
            Some value.LabelIDs.[ending - count .. ending - 1]
        | _ -> None

    let registrableLabelID (database: RocksDatabase) (value: Value) =
        match value.PublicSuffixLabelCount with
        | Some count when count > 0 ->
            let position = meaningfulCount database value - count - 1

            if position >= 0 then
                Some value.LabelIDs.[position]
            else
                None
        | _ -> None

    let subdomainLabelIDs (database: RocksDatabase) (value: Value) =
        match value.PublicSuffixLabelCount with
        | Some count when count > 0 ->
            let registrablePosition = meaningfulCount database value - count - 1

            if registrablePosition >= 0 then
                Some value.LabelIDs.[0 .. registrablePosition - 1]
            else
                None
        | _ -> None

    let findExtant (database: RocksDatabase) (text: string) : uint64<registeredNameID> =
        Identity.findExtant database ColumnFamily.registeredNames text |> Unsafe.cast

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

    let fromStoredText (database: RocksDatabase) (identityText: string) : Value =

        let kind, rawPath = parseIdentityText identityText

        { Kind = kind

          SegmentIDs = splitSegments kind rawPath |> Array.map (Lexical.form.findExtant database) }

    let fromText (database: PrimaryRocksDatabase) (kind: Kind) (text: string) : Value =
        { Kind = kind
          SegmentIDs = splitSegments kind text |> Array.map (Lexical.form.intern database) }

    let intern (database: PrimaryRocksDatabase) (kind: Kind, rawPath: string) : uint64<iriPathID> =

        splitSegments kind rawPath
        |> Array.iter (Lexical.form.intern database >> ignore)

        // The grammatical alternative is part of the existing persisted identity.
        let identityText = $"{int kind}:{rawPath}"

        Identity.intern database ColumnFamily.iriPaths identityText |> Unsafe.cast

    let segments (database: RocksDatabase) (value: Value) =
        value.SegmentIDs
        |> Array.map (fun lexicalFormID ->
            Lexical.form.tryText database lexicalFormID
            |> Option.defaultWith (fun () -> invalidOp "Missing lexical segment."))

    let reconstruct (database: RocksDatabase) (value: Value) =
        let content = String.Join("/", segments database value)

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

    let findExtant (database: RocksDatabase) (kind: Kind, rawPath: string) : uint64<iriPathID> =

        let identityText = $"{int kind}:{rawPath}"

        Identity.findExtant database ColumnFamily.iriPaths identityText |> Unsafe.cast

[<Measure>]
type iriQueryID


module IriQuery =

    let intern (database: PrimaryRocksDatabase) (rawQuery: string) : uint64<iriQueryID> =

        if rawQuery.Length > 0 then
            for queryComponent in rawQuery.Split([| '&' |], StringSplitOptions.None) do

                let equalsIndex = queryComponent.IndexOf('=')

                if equalsIndex < 0 then
                    queryComponent |> Uri.UnescapeDataString |> Lexical.form.intern database |> ignore

                else
                    queryComponent.Substring(0, equalsIndex)
                    |> Uri.UnescapeDataString
                    |> Lexical.form.intern database
                    |> ignore

                    let rawValues = queryComponent.Substring(equalsIndex + 1)

                    for rawValue in rawValues.Split([| ',' |], StringSplitOptions.None) do
                        rawValue |> Uri.UnescapeDataString |> Lexical.form.intern database |> ignore

        let id = Identity.intern database ColumnFamily.iriQueries rawQuery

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

    let findExtant (database: RocksDatabase) (text: string) : uint64<iriQueryID> =
        Identity.findExtant database ColumnFamily.iriQueries text |> Unsafe.cast

let lexicalText (database: RocksDatabase) (id: uint64<lexicalFormID>) =
    Lexical.form.tryText database id
    |> Option.defaultWith (fun () -> invalidOp $"Unknown lexical identity: {UMX.untag id}")

let optionalLexicalText (database: RocksDatabase) (id: uint64<lexicalFormID> option) =
    id |> Option.map (lexicalText database)

let componentText (database: RocksDatabase) (family: ColumnFamily) (id: uint64) =
    Identity.tryText database family id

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

    let tryText (database: RocksDatabase) (iriID: uint64<iriID>) =
        Identity.tryText database ColumnFamily.iris (UMX.untag iriID)


    let optionalContext<'Context when 'Context :> ParserRuleContext>
        (resolve: string -> uint64<lexicalFormID>)
        (maybeContext: 'Context option)
        =

        maybeContext |> Option.map (fun node -> resolve node.LexicalForm)

[<Measure>]
type literalID
