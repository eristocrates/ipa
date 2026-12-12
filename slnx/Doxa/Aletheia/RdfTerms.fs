module Doxa.Aletheia.ResourceDescriptionFramework.Terms


open Doxa.Aletheia
open UnitsOfMeasure
open Extensions.Span
open Extensions.Core
open Extensions.Text
open Extensions.PublicSuffix
open Extensions.Antlr
open Persistence.RocksDB
open Persistence.RocksID

open System
open System.IO
open System.Globalization
open System.Collections
open System.Buffers.Binary
open System.Runtime.CompilerServices
open System.Text
open System.Text.RegularExpressions
open System.Security.Cryptography
open System.Xml









open TypeShape
open TypeEquality
open TypeShape.Core
open FSharpPlus
open Antlr4.Runtime
open Blake3
open FSharp.NativeInterop
open GCore.Antlr.Grammers.Iri
open Nager.PublicSuffix
open RocksDbSharp
open FSharp.HashCollections

open VDS.RDF
open VDS.RDF.Parsing
open VDS.RDF
open VDS.RDF.Parsing
open VDS.RDF.Parsing.Handlers
open VDS.RDF.Nodes

open NLanguageTag


// The RDF interface uses the single authoritative store. Identity operations
// themselves remain explicit in RocksID.
let private tryLexicalText (identity: uint64<lexicalFormID>) =
    rocksdb.tryRead (fun database -> Lexical.form.tryText database identity)

let private lexicalText (identity: uint64<lexicalFormID>) =
    tryLexicalText identity
    |> Option.defaultWith (fun () -> invalidOp $"Unknown lexical identity: {UMX.untag identity}")

let private optionalLexicalText (identity: uint64<lexicalFormID> option) =
    identity |> Option.map lexicalText

let private componentText (family: ColumnFamily) (identity: uint64) =
    rocksdb.tryRead (fun database -> Identity.tryText database family identity)

let private tryIriText (identity: uint64<iriID>) =
    componentText ColumnFamily.iris (UMX.untag identity)
let private ensureIdentity
    (family: ColumnFamily)
    (text: string)
    : uint64 =

    match rocksdb.tryPrimary() with
    | Some database ->
        Identity.intern database family text

    | None ->
        rocksdb.tryRead (fun database ->
            Identity.tryFind database family text)
        |> Option.defaultWith (fun () ->
            invalidOp
                $"Unknown {family.name} identity: {text}. Authoring is not enabled.")
let private ensureLexicalIdentity
    (text: string)
    : uint64<lexicalFormID> =

    ensureIdentity ColumnFamily.lexicalForms text
    |> Unsafe.cast
// Predefined namespace prefixes must also be resolvable in seeded read-only
// environments, since the vocabulary modules contain eager value bindings.

let private ensureNamespacePrefix (prefix: string) =
    ensureLexicalIdentity prefix
type LanguageTag with
    member this.identity = this.ToString().ToLowerInvariant()

type InitialTextDirection =
    | Ltr
    | Rtl

    static member tryParse(rawString: string) =
        match rawString.ToLowerInvariant() with
        | "ltr" -> Some Ltr
        | "rtl" -> Some Rtl
        | _ -> None

    member this.identity = this.ToString().ToLowerInvariant()

[<Struct; CustomEquality; CustomComparison>]
type Iri =
    { IriID: uint64<iriID>
      vocabularyNamespace: VocabularyNamespace option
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
      FragmentID: uint64<lexicalFormID> option

    }

    member this.lexicalForm = tryIriText this.IriID |> Option.get


    member this.Scheme = tryLexicalText this.SchemeID |> Option.get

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
        componentText ColumnFamily.iriPaths (UMX.untag this.PathID)
        |> Option.defaultWith (fun () -> invalidOp "Unknown IRI path identity.")
        |> (IriPath.fromStoredText (rocksdb.secondary ()))

    member this.PathKind = this.PathValue.Kind

    member this.PathSegmentIDs = this.PathValue.SegmentIDs

    member this.PathSegments = IriPath.segments (rocksdb.secondary ()) this.PathValue

    member this.Path = IriPath.reconstruct (rocksdb.secondary ()) this.PathValue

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

    member this.RegisteredName =
        match this.RegisteredNameID with
        | None -> None

        | Some id ->
            componentText ColumnFamily.registeredNames (UMX.untag id)
            |> Option.map (RegisteredName.fromStoredText (rocksdb.secondary ()))

    member this.PublicSuffixLabels =
        match this.RegisteredName with
        | Some registeredName ->
            match registeredName |> (RegisteredName.publicSuffixLabelIDs (rocksdb.secondary ())) with
            | Some labelIDs -> labelIDs |> Array.choose tryLexicalText
            | None -> [||]
        | None -> [||]

    member this.RegistrableLabelID =
        this.RegisteredName |> Option.bind (RegisteredName.registrableLabelID (rocksdb.secondary ()))

    member this.RegistrableLabel =
        this.RegistrableLabelID |> Option.bind (fun id -> tryLexicalText id)

    member this.SubdomainLabels =
        match this.RegisteredName with
        | Some registeredName ->
            match registeredName |> (RegisteredName.subdomainLabelIDs (rocksdb.secondary ())) with
            | Some labelIDs -> labelIDs |> Array.choose tryLexicalText
            | None -> [||]
        | None -> [||]

    member this.Protocol = this.Scheme + ":"
    member this.Search = this.Query |> Option.map (fun queryString -> "?" + queryString)

    member this.Hash =
        this.Fragment |> Option.map (fun fragmentString -> "#" + fragmentString)

    member this.Origin = $"{this.Protocol}//{defaultArg this.Host String.Empty}"

    member this.OriginID =
        this.SchemeID, this.IPLiteralID, this.IPv4AddressID, this.RegisteredNameID

    member this.LocalPart =
        match this.Fragment with
        | Some fragment -> fragment
        | None -> this.PathSegments |> Array.tryLast |> Option.defaultValue String.Empty

    member this.localName =
        match this.vocabularyNamespace with
        | Some vocabularyNamespace -> this.lexicalForm[vocabularyNamespace.namespaceName.Length ..]
        | None -> this.LocalPart

    member this.curie = 
        match this.vocabularyNamespace with 
        | Some vocabularyNamespace -> $"{vocabularyNamespace.namespacePrefix}:{this.LocalPart}"
        | None -> this.lexicalForm

    member this.identity = this.lexicalForm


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
          vocabularyNamespace = None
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


    static member get(iriID: uint64<iriID>) : Iri =

        let source =
            tryIriText iriID
            |> Option.defaultWith (fun () -> invalidArg (nameof iriID) "Unknown IRI identity.")

        // The complete IRI identity is published after its constituents.
        let database = rocksdb.secondary ()
        let context = Iri.parseContext source

        Iri.fromContext (
            iriID,
            context,
            Lexical.form.findExtant database,
            RegisteredName.findExtant database,
            IriPath.findExtant database,
            IriQuery.findExtant database
        )

    static member parser(text: string) : Iri =
        match rocksdb.tryPrimary () with
        | None ->
            // Read-only consumers can resolve an already seeded IRI, but can
            // never implicitly open a primary or allocate an identity.
            let iriID: uint64<iriID> =
                rocksdb.tryRead (fun database -> Identity.tryFind database ColumnFamily.iris text)
                |> Option.defaultWith (fun () -> invalidOp $"IRI has not been seeded: {text}")
                |> Unsafe.cast

            Iri.get iriID

        | Some database ->
            let context = Iri.parseContext text

            let pathKind, pathText =
                match context.tryAbemptyPath, context.tryAbsolutePath, context.tryRootlessPath, context.tryEmptyPath with
                | Some node, None, None, None -> IriPath.Kind.Abempty, node.LexicalForm

                | None, Some node, None, None -> IriPath.Kind.Absolute, node.LexicalForm

                | None, None, Some node, None -> IriPath.Kind.Rootless, node.LexicalForm

                | None, None, None, Some node -> IriPath.Kind.Empty, node.LexicalForm

                | _ -> invalidArg (nameof context) "Expected exactly one IRI path alternative."

            let schemeID = Lexical.form.intern database context.Scheme.LexicalForm


            let registeredNameID =
                context.tryRegisteredName
                |> Option.map (fun node -> RegisteredName.intern database node.LexicalForm)

            let pathID = IriPath.intern database (pathKind, pathText)


            let queryID =
                context.tryQuery |> Option.map (fun node -> IriQuery.intern database node.LexicalForm)

            let userInfoID = Iri.optionalContext (Lexical.form.intern database) context.tryUserInfo

            let portID = Iri.optionalContext (Lexical.form.intern database) context.tryPort

            let ipLiteralID = Iri.optionalContext (Lexical.form.intern database) context.tryIPLiteral

            let ipvFutureID = Iri.optionalContext (Lexical.form.intern database) context.tryIPvFuture

            let ipv6AddressID = Iri.optionalContext (Lexical.form.intern database) context.tryIPv6Address

            let ipv4AddressID = Iri.optionalContext (Lexical.form.intern database) context.tryIPv4Address

            let fragmentID = Iri.optionalContext (Lexical.form.intern database) context.tryFragment
            // Assign the complete IRI identity only after its
            // constituent identities have been established.
            let iriID: uint64<iriID> =
                Identity.intern database ColumnFamily.iris text |> Unsafe.cast

            { IriID = iriID
              vocabularyNamespace = None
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

    member this.asSubject = IriSubject this
    member this.asPredicate = IriPredicate this
    member this.asObject = IriObject this |> BasicNormativeObject
    member this.asRdfTerm = IriTerm this |> BasicRdfTerm

    static member (^^)((lexicalForm: string), (iri: Iri)) =
        Literal.datatyped lexicalForm iri
    override this.Equals(other: obj) =
        match other with
        | :? Iri as other ->
            this.IriID = other.IriID
        | _ ->
            false

    override this.GetHashCode() =
        this.IriID.GetHashCode()

    interface System.IComparable with
        member this.CompareTo(other: obj) =
            match other with
            | :? Iri as other ->
                compare this.IriID other.IriID
            | null ->
                1
            | _ ->
                invalidArg
                    (nameof other)
                    "An IRI can only be compared with another IRI."
and [<Struct>] VocabularyNamespace =
    { prefixID: uint64<lexicalFormID>
      namespaceIri: Iri }
    member this.namespacePrefix = tryLexicalText this.prefixID |> Option.get
    member this.namespaceName : string = this.namespaceIri.lexicalForm

    member this.prefix(localName: string) =
        let vocabularyTerm = Iri.parser (this.namespaceName + localName)

        { vocabularyTerm with
            vocabularyNamespace = Some this }

    member this.datatype(localName: string) = this.prefix localName |> DatatypeIri
    member this.facet(localName: string) = this.prefix localName |> FacetIri

    static member PREFIX(prefix: string) =
        fun (iriString: string) ->
            let vocabularyNamespace = 
                { prefixID = ensureNamespacePrefix prefix
                  namespaceIri = Iri.parser iriString }
            {
                vocabularyNamespace with 
                    namespaceIri = 
                        {
                            vocabularyNamespace.namespaceIri with 
                                vocabularyNamespace = Some vocabularyNamespace
                        }
            }

    static member xsd = VocabularyNamespace.PREFIX "xsd" "http://www.w3.org/2001/XMLSchema#"

    static member rdf =
        VocabularyNamespace.PREFIX "rdf" "http://www.w3.org/1999/02/22-rdf-syntax-ns#"

and DatatypeIri =
    | DatatypeIri of Iri

    member this.Iri =
        match this with
        | DatatypeIri iri -> iri

    member this.lexicalForm = this.Iri.lexicalForm

    static member op_Implicit(datatypeIri: DatatypeIri) = datatypeIri.Iri
    member this.IriID = this.Iri.IriID

    static member get(iriID: uint64<iriID>) = Iri.get iriID |> DatatypeIri

and FacetIri = FacetIri of Iri

and Datatype<[<Measure>] 'Datatype> =
    private
        { _datatypeIri: DatatypeIri }

    member this.Iri = this._datatypeIri.Iri
    static member (^^)
        ((lexicalForm: string), (datatype: Datatype<'Datatype>))
        : StaticTypedLiteral<'Datatype> =

        {
            literal = Literal.datatyped lexicalForm datatype.Iri
            datatype = datatype
        }

and NamedIndividual =
    | NamedIndividualIri of Iri

    static member op_Implicit(iri: Iri) = NamedIndividualIri iri

    member this.Iri: Iri =
        match this with
        | NamedIndividualIri iri -> iri

    member this.asSubject = this.Iri.asSubject
    member this.asObject = this.Iri.asObject
    member this.asRdfTerm = this.Iri.asRdfTerm

and StaticTypedLiteral<[<Measure>] 'Datatype> =
    { literal: Literal
      datatype: Datatype<'Datatype> }

    member this.asObject = this.literal.asObject


and [<Struct>] Literal =
    { lexicalFormID: uint64<lexicalFormID>
      datatype: uint64<iriID>
      language: uint64<lexicalFormID>
      ltr: bool option }
    static member private persist(literal: Literal) : Literal =
        Literal.intern literal |> ignore
        literal
    member this.asObject = LiteralObject this |> BasicNormativeObject
    member this.asRdfTerm = LiteralTerm this |> BasicRdfTerm
    member this.datatypeIri = Iri.get this.datatype
    member this.lexicalForm = tryLexicalText this.lexicalFormID |> Option.get

    member this.languageTag = tryLexicalText this.language |> Option.get
    member this.tryLanguageTag = Option.ofNullOrWhiteSpace this.languageTag

    member this.tryBaseDirection =
        match this.ltr with
        | Some true -> Some Ltr
        | Some false -> Some Rtl
        | None -> None

    /// https://www.w3.org/TR/sparql12-query/#dfn-argument-compatible
    member this.isArgumentCompatibleWith(other: Literal) =
        match this.datatypeIri.lexicalForm, other.datatypeIri.lexicalForm with
        | "http://www.w3.org/2001/XMLSchema#string", "http://www.w3.org/2001/XMLSchema#string" -> true
        | "http://www.w3.org/1999/02/22-rdf-syntax-ns#langString",
          "http://www.w3.org/1999/02/22-rdf-syntax-ns#langString" when this.language = other.language -> true
        | "http://www.w3.org/1999/02/22-rdf-syntax-ns#dirLangString",
          "http://www.w3.org/1999/02/22-rdf-syntax-ns#dirLangString" when
            this.language = other.language && this.ltr = other.ltr
            ->
            true
        | "http://www.w3.org/1999/02/22-rdf-syntax-ns#langString", "http://www.w3.org/2001/XMLSchema#string" -> true
        | "http://www.w3.org/1999/02/22-rdf-syntax-ns#dirLangString", "http://www.w3.org/2001/XMLSchema#string" -> true
        | _, _ -> false

    static member tryText(literalID: uint64<literalID>) =
        componentText ColumnFamily.literals (UMX.untag literalID)

    static member map(source: Literal) =
        fun (mapping: string -> string) -> mapping source.lexicalForm

    static member datatyped(literalValue: string) =
        fun (datatypeIri: Iri) ->
            {
                lexicalFormID = ensureLexicalIdentity literalValue
                datatype = datatypeIri.IriID
                language = ensureLexicalIdentity String.Empty
                ltr = None
            }
            |> Literal.persist


    static member plain(literalValue: string) =
        Iri.parser "http://www.w3.org/2001/XMLSchema#string"
        |> Literal.datatyped literalValue


    static member langString(lexicalForm: string) =
        fun (languageTag: string) ->
            {
                lexicalFormID = ensureLexicalIdentity lexicalForm

                datatype =
                    VocabularyNamespace.rdf.datatype "langString"
                    |> _.IriID

                language =
                    languageTag.ToLowerInvariant()
                    |> ensureLexicalIdentity

                ltr = None
            }
            |> Literal.persist


    static member dirLangString(lexicalForm: string) =
        fun (languageTag: string) ->
            fun (baseDirection: InitialTextDirection) ->
                {
                    lexicalFormID = ensureLexicalIdentity lexicalForm

                    datatype =
                        VocabularyNamespace.rdf.datatype "dirLangString"
                        |> _.IriID

                    language =
                        languageTag.ToLowerInvariant()
                        |> ensureLexicalIdentity

                    ltr = Some baseDirection.IsLtr
                }
                |> Literal.persist

    static member xsd'string(literalValue: string) =
        Iri.parser "http://www.w3.org/2001/XMLSchema#string"
        |> Literal.datatyped literalValue

    static member xsd'nonNegativeInteger(value: uint32) =
        let literalValue = string value

        Iri.parser $"http://www.w3.org/2001/XMLSchema#nonNegativeInteger"
        |> Literal.datatyped literalValue

    static member xsd'boolean(value: bool) =
        let literalValue = if value then "true" else "false"

        Iri.parser $"http://www.w3.org/2001/XMLSchema#boolean"
        |> Literal.datatyped literalValue


    // byte[] -> xsd:base64Binary
    static member xsd'base64Binary(value: byte array) =
        let literalValue = Convert.ToBase64String value

        Iri.parser "http://www.w3.org/2001/XMLSchema#base64Binary"
        |> Literal.datatyped literalValue

    // byte -> xsd:unsignedByte
    static member xsd'unsignedByte(value: byte) =
        let literalValue = Convert.ToString(value, CultureInfo.InvariantCulture)

        Iri.parser "http://www.w3.org/2001/XMLSchema#unsignedByte"
        |> Literal.datatyped literalValue

    // DateOnly -> xsd:date
    static member xsd'date(value: DateOnly) =
        let literalValue = value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)

        Iri.parser "http://www.w3.org/2001/XMLSchema#date"
        |> Literal.datatyped literalValue

    // DateTime -> xsd:dateTime
    static member xsd'dateTime(value: DateTime) =
        let literalValue = value.ToString("o", CultureInfo.InvariantCulture)

        Iri.parser "http://www.w3.org/2001/XMLSchema#dateTime"
        |> Literal.datatyped literalValue

    // DateTimeOffset -> xsd:dateTimeStamp
    static member xsd'dateTimeStamp(value: DateTimeOffset) =
        let literalValue = value.ToString("o", CultureInfo.InvariantCulture)

        Iri.parser "http://www.w3.org/2001/XMLSchema#dateTimeStamp"
        |> Literal.datatyped literalValue

    // decimal -> xsd:decimal
    static member xsd'decimal(value: decimal) =
        let literalValue = Convert.ToString(value, CultureInfo.InvariantCulture)

        Iri.parser "http://www.w3.org/2001/XMLSchema#decimal"
        |> Literal.datatyped literalValue

    // double -> xsd:double
    static member xsd'double(value: double) =
        let literalValue = Xml.XmlConvert.ToString(value)

        Iri.parser "http://www.w3.org/2001/XMLSchema#double"
        |> Literal.datatyped literalValue

    // int16 -> xsd:short
    static member xsd'short(value: int16) =
        let literalValue = Convert.ToString(value, CultureInfo.InvariantCulture)

        Iri.parser "http://www.w3.org/2001/XMLSchema#short"
        |> Literal.datatyped literalValue

    // int32 -> xsd:int
    static member xsd'int(value: int32) =
        let literalValue = Convert.ToString(value, CultureInfo.InvariantCulture)

        Iri.parser "http://www.w3.org/2001/XMLSchema#int"
        |> Literal.datatyped literalValue

    // int64 -> xsd:long
    static member xsd'long(value: int64) =
        let literalValue = Convert.ToString(value, CultureInfo.InvariantCulture)

        Iri.parser "http://www.w3.org/2001/XMLSchema#long"
        |> Literal.datatyped literalValue

    // sbyte -> xsd:byte
    static member xsd'byte(value: sbyte) =
        let literalValue = Convert.ToString(value, CultureInfo.InvariantCulture)

        Iri.parser "http://www.w3.org/2001/XMLSchema#byte"
        |> Literal.datatyped literalValue

    // single -> xsd:float
    static member xsd'float(value: single) =
        let literalValue = Xml.XmlConvert.ToString(value)

        Iri.parser "http://www.w3.org/2001/XMLSchema#float"
        |> Literal.datatyped literalValue

    // TimeOnly -> xsd:time
    static member xsd'time(value: TimeOnly) =
        let literalValue = value.ToString("HH:mm:ss.fffffff", CultureInfo.InvariantCulture)

        Iri.parser "http://www.w3.org/2001/XMLSchema#time"
        |> Literal.datatyped literalValue

    // TimeSpan -> xsd:duration
    static member xsd'duration(value: TimeSpan) =
        let literalValue = Xml.XmlConvert.ToString value

        Iri.parser "http://www.w3.org/2001/XMLSchema#duration"
        |> Literal.datatyped literalValue

    // uint16 -> xsd:unsignedShort
    static member xsd'unsignedShort(value: uint16) =
        let literalValue = Convert.ToString(value, CultureInfo.InvariantCulture)

        Iri.parser "http://www.w3.org/2001/XMLSchema#unsignedShort"
        |> Literal.datatyped literalValue

    // uint32 -> xsd:unsignedInt
    static member xsd'unsignedInt(value: uint32) =
        let literalValue = Convert.ToString(value, CultureInfo.InvariantCulture)

        Iri.parser "http://www.w3.org/2001/XMLSchema#unsignedInt"
        |> Literal.datatyped literalValue

    // uint64 -> xsd:unsignedLong
    static member xsd'unsignedLong(value: uint64) =
        let literalValue = Convert.ToString(value, CultureInfo.InvariantCulture)

        Iri.parser "http://www.w3.org/2001/XMLSchema#unsignedLong"
        |> Literal.datatyped literalValue

    // System.Uri -> xsd:anyURI
    static member xsd'anyURI(value: Uri) =
        let literalValue = value.OriginalString

        Iri.parser "http://www.w3.org/2001/XMLSchema#anyURI"
        |> Literal.datatyped literalValue

    static member intern(literal: Literal) : uint64<literalID> =

        let direction =
            match literal.ltr with
            | None -> 0
            | Some true -> 1
            | Some false -> 2

        let identityText =
            $"{UMX.untag literal.lexicalFormID}:{UMX.untag literal.datatype}:{UMX.untag literal.language}:{direction}"

        ensureIdentity ColumnFamily.literals identityText
        |> Unsafe.cast
and [<CustomEquality; CustomComparison>] BNode =

    { guid: Guid
      scope: string
      localIdentifier: string option }

    static member Mint(scope: string) =
        { guid = Guid.NewGuid()
          scope = scope
          localIdentifier = None }

    member this.asSubject = BNodeSubject this
    member this.asObject = BNodeObject this |> BasicNormativeObject
    member this.asRdfTerm = BNodeTerm this |> BasicRdfTerm
    member this.identity = this.guid.ToString("N")

    override this.Equals(other: obj) =
        match other with
        | :? BNode as other -> this.identity = other.identity && this.scope = other.scope
        | _ -> false

    override this.GetHashCode() =
        HashCode.Combine(this.scope, this.identity)

    interface IComparable with
        member this.CompareTo(other: obj) =
            match other with
            | :? BNode as other -> compare (this.scope, this.identity) (other.scope, other.identity)

            | _ -> invalidArg (nameof other) $"Cannot compare {typeof<BNode>.Name} with {other.GetType().Name}"

and AnonymousIndividual =
    | AnonymousIndividualBNode of BNode

    static member op_Implicit(bnode: BNode) = AnonymousIndividualBNode bnode

    member this.BNode: BNode =
        match this with
        | AnonymousIndividualBNode bnode -> bnode

    member this.asSubject = this.BNode.asSubject
    member this.asObject = this.BNode.asObject
    member this.asRdfTerm = this.BNode.asRdfTerm

and Individual =
    | Individual of NamedIndividual
    | AnonymousIndividual of AnonymousIndividual

    member this.asSubject =
        match this with
        | Individual namedIndividual -> namedIndividual.asSubject
        | AnonymousIndividual anonymousIndividual -> anonymousIndividual.asSubject

    member this.asObject =
        match this with
        | Individual namedIndividual -> namedIndividual.asObject
        | AnonymousIndividual anonymousIndividual -> anonymousIndividual.asObject

    member this.asRdfTerm =
        match this with
        | Individual namedIndividual -> namedIndividual.asRdfTerm
        | AnonymousIndividual anonymousIndividual -> anonymousIndividual.asRdfTerm

and BasicNormativeTriple =
    { normativeSubject: NormativeSubject
      normativePredicate: NormativePredicate
      basicNormativeObject: BasicNormativeObject }

    static member SPO((S: NormativeSubject), (P: NormativePredicate), (O: BasicNormativeObject)) =
        { normativeSubject = S
          normativePredicate = P
          basicNormativeObject = O }

    static member SOP((S: NormativeSubject), (O: BasicNormativeObject), (P: NormativePredicate)) =
        BasicNormativeTriple.SPO(S, P, O)

    static member PSO((P: NormativePredicate), (S: NormativeSubject), (O: BasicNormativeObject)) =
        BasicNormativeTriple.SPO(S, P, O)

    static member POS((P: NormativePredicate), (O: BasicNormativeObject), (S: NormativeSubject)) =
        BasicNormativeTriple.SPO(S, P, O)

    static member OSP((O: BasicNormativeObject), (S: NormativeSubject), (P: NormativePredicate)) =
        BasicNormativeTriple.SPO(S, P, O)

    static member OPS((O: BasicNormativeObject), (S: NormativeSubject), (P: NormativePredicate)) =
        BasicNormativeTriple.SPO(S, P, O)

    static member toNormativeTriple(basicNormativeTriple: BasicNormativeTriple) =
        { normativeSubject = basicNormativeTriple.normativeSubject
          normativePredicate = basicNormativeTriple.normativePredicate
          normativeObject = BasicNormativeObject basicNormativeTriple.basicNormativeObject }

    member this.asNormativeTriple = BasicNormativeTriple.toNormativeTriple this
    member this.asRdfTerm = TripleTerm this.asNormativeTriple |> RdfTripleTerm
    static member op_Implicit(basicNormativeTriple: BasicNormativeTriple) = basicNormativeTriple.asNormativeTriple

    static member PropositionForm (subject: BNode) (predicate: Iri) (objectValue: BasicNormativeObject) =
        { normativeSubject = BNodeSubject subject
          normativePredicate = IriPredicate predicate
          basicNormativeObject = objectValue }

    member this.BNodes =
        match this.normativeSubject, this.basicNormativeObject with
        | BNodeSubject bnodeSubject, BNodeObject bnodeObject -> [| bnodeSubject; bnodeObject |]
        | BNodeSubject bnodeSubject, _ -> [| bnodeSubject |]
        | _, BNodeObject bnodeObject -> [| bnodeObject |]
        | _, _ -> [||]

    member this.Iris =
        match this.normativeSubject, this.basicNormativeObject with
        | IriSubject iriSubject, IriObject iriObject ->
            [| iriSubject.IriID; this.normativePredicate.Iri.IriID; iriObject.IriID |]
        | IriSubject iriSubject, _ -> [| iriSubject.IriID; this.normativePredicate.Iri.IriID |]
        | _, IriObject iriObject -> [| this.normativePredicate.Iri.IriID; iriObject.IriID |]
        | _, LiteralObject literalObject -> [| this.normativePredicate.Iri.IriID; literalObject.datatype |]
        | _, _ -> [| this.normativePredicate.Iri.IriID |]

    member this.PrefixedNames =
        this.Iris
        |> Array.map Iri.get
        |> Array.choose (fun iri ->
            match iri.vocabularyNamespace with
            | Some prefixedName -> Some prefixedName
            | _ -> None)

and TripleTerm =
    | TripleTerm of NormativeTriple

    member this.triple =
        match this with
        | TripleTerm triple -> triple

    member this.ttSubject = this.triple.normativeSubject
    member this.ttPredicate = this.triple.normativePredicate
    member this.ttObject = this.triple.normativeObject

    member this.asObject = TripleTermObject this
    member this.asRdfTerm = RdfTripleTerm this


and NormativeTriple =
    { normativeSubject: NormativeSubject
      normativePredicate: NormativePredicate
      normativeObject: NormativeObject }


    static member SPO((S: NormativeSubject), (P: NormativePredicate), (O: NormativeObject)) =
        { normativeSubject = S
          normativePredicate = P
          normativeObject = O }

    static member SOP((S: NormativeSubject), (O: NormativeObject), (P: NormativePredicate)) =
        NormativeTriple.SPO(S, P, O)

    static member PSO((P: NormativePredicate), (S: NormativeSubject), (O: NormativeObject)) =
        NormativeTriple.SPO(S, P, O)

    static member POS((P: NormativePredicate), (O: NormativeObject), (S: NormativeSubject)) =
        NormativeTriple.SPO(S, P, O)

    static member OSP((O: NormativeObject), (S: NormativeSubject), (P: NormativePredicate)) =
        NormativeTriple.SPO(S, P, O)

    static member OPS((O: NormativeObject), (S: NormativeSubject), (P: NormativePredicate)) =
        NormativeTriple.SPO(S, P, O)

    member this.BNodes =
        let subjectBNodes =
            match this.normativeSubject with
            | BNodeSubject bnode -> [| bnode |]
            | IriSubject _ -> [||]

        let objectBNodes =
            match this.normativeObject with
            | BasicNormativeObject(BNodeObject bnode) -> [| bnode |]

            | TripleTermObject(TripleTerm triple) -> triple.BNodes

            | _ -> Array.empty

        Array.append subjectBNodes objectBNodes

    member this.Iris =
        let subjectIris =
            match this.normativeSubject with
            | IriSubject iri -> [| iri.IriID |]
            | BNodeSubject _ -> Array.empty

        let objectIris =
            match this.normativeObject with
            | BasicNormativeObject(IriObject iri) -> [| iri.IriID |]
            | BasicNormativeObject(LiteralObject literal) -> [| literal.datatype |]
            | TripleTermObject(TripleTerm triple) -> triple.Iris
            | _ -> Array.empty

        Array.concat [ subjectIris; [| this.normativePredicate.Iri.IriID |]; objectIris ]

    member this.PrefixedNames =
        this.Iris
        |> Array.map Iri.get
        |> Array.choose (fun iri ->
            match iri.vocabularyNamespace with
            | Some vocabularyNamespace -> Some iri
            | _ -> None)

    member this.isPropositionFormMarker =
        match this.normativeSubject, this.normativePredicate, this.normativeObject with
        | BNodeSubject _, IriPredicate predicate, BasicNormativeObject(IriObject objectIri) when
            predicate.lexicalForm = "http://www.w3.org/1999/02/22-rdf-syntax-ns#type"
            && objectIri.lexicalForm = "http://www.w3.org/1999/02/22-rdf-syntax-ns#PropositionForm"
            ->
            true
        | _ -> false

and NormativeSubject =
    | IriSubject of Iri
    | BNodeSubject of BNode

    member this.asBasicNormativeObject = BasicNormativeObject.ofNormativeSubject this

    member this.asRdfTerm =
        match this with
        | IriSubject iri -> IriTerm iri |> BasicRdfTerm
        | BNodeSubject bnode -> BNodeTerm bnode |> BasicRdfTerm

and NormativePredicate =
    | IriPredicate of Iri

    static member inline (/->)((predicate: NormativePredicate), (curObject: NormativeObject)) =
        PredicateObject(predicate, curObject)

    static member (/->)(predicate: NormativePredicate, iriObject: Iri) : PredicateObject =
        PredicateObject(predicate, iriObject.asObject)

    static member (/->)(predicate: NormativePredicate, bnodeObject: BNode) : PredicateObject =
        PredicateObject(predicate, bnodeObject.asObject)

    static member (/->)(predicate: NormativePredicate, literalObject: Literal) : PredicateObject =
        PredicateObject(predicate, literalObject.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: string) : PredicateObject =
        let literal = Literal.xsd'string literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: bool) : PredicateObject =
        let literal = Literal.xsd'boolean literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: byte array) : PredicateObject =
        let literal = Literal.xsd'base64Binary literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: byte) : PredicateObject =
        let literal = Literal.xsd'unsignedByte literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: DateOnly) : PredicateObject =
        let literal = Literal.xsd'date literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: DateTime) : PredicateObject =
        let literal = Literal.xsd'dateTime literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: DateTimeOffset) : PredicateObject =
        let literal = Literal.xsd'dateTimeStamp literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: decimal) : PredicateObject =
        let literal = Literal.xsd'decimal literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: double) : PredicateObject =
        let literal = Literal.xsd'double literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: int16) : PredicateObject =
        let literal = Literal.xsd'short literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: int32) : PredicateObject =
        let literal = Literal.xsd'int literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: int64) : PredicateObject =
        let literal = Literal.xsd'long literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: sbyte) : PredicateObject =
        let literal = Literal.xsd'byte literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: single) : PredicateObject =
        let literal = Literal.xsd'float literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: TimeOnly) : PredicateObject =
        let literal = Literal.xsd'time literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: TimeSpan) : PredicateObject =
        let literal = Literal.xsd'duration literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: uint16) : PredicateObject =
        let literal = Literal.xsd'unsignedShort literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: uint32) : PredicateObject =
        let literal = Literal.xsd'unsignedInt literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: uint64) : PredicateObject =
        let literal = Literal.xsd'unsignedLong literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, literalValue: Uri) : PredicateObject =
        let literal = Literal.xsd'anyURI literalValue
        PredicateObject(predicate, literal.asObject)

    static member (/->)
        (predicate: NormativePredicate, ((lexicalForm: System.String), (datatype: Datatype<'Datatype>)))
        : PredicateObject =
        let literal = lexicalForm ^^ datatype
        PredicateObject(predicate, literal.asObject)

    static member (/->)(predicate: NormativePredicate, tripleTerm: TripleTerm) : PredicateObject =
        PredicateObject(predicate, tripleTerm.asObject)

    static member (/->)(predicate: NormativePredicate, namedIndividualObject: NamedIndividual) : PredicateObject =
        PredicateObject(predicate, namedIndividualObject.asObject)

    static member (/->)
        (predicate: NormativePredicate, anonymousIndividualObject: AnonymousIndividual)
        : PredicateObject =
        PredicateObject(predicate, anonymousIndividualObject.asObject)

    static member (/->)(predicate: NormativePredicate, individualObject: Individual) : PredicateObject =
        PredicateObject(predicate, individualObject.asObject)

    static member (/->)(predicate: NormativePredicate, objects: Iri list) : PredicateObjectList =
        PredicateObject.List(predicate, objects |> List.map _.asObject)

    static member (/->)(predicate: NormativePredicate, objects: BNode list) : PredicateObjectList =
        PredicateObject.List(predicate, objects |> List.map _.asObject)

    static member (/->)(predicate: NormativePredicate, objects: Literal list) : PredicateObjectList =
        PredicateObject.List(predicate, objects |> List.map _.asObject)

    static member (/->)(predicate: NormativePredicate, objects: TripleTerm list) : PredicateObjectList =
        PredicateObject.List(predicate, objects |> List.map _.asObject)

    static member (/->)(predicate: NormativePredicate, objects: NamedIndividual list) : PredicateObjectList =
        PredicateObject.List(predicate, objects |> List.map _.asObject)

    static member (/->)(predicate: NormativePredicate, objects: AnonymousIndividual list) : PredicateObjectList =
        PredicateObject.List(predicate, objects |> List.map _.asObject)

    static member (/->)(predicate: NormativePredicate, objects: Individual list) : PredicateObjectList =
        PredicateObject.List(predicate, objects |> List.map _.asObject)

    static member inline (/->)
        ((predicate: NormativePredicate), (curObject: ^Object when ^Object: (member asObject: NormativeObject)))
        =
        predicate /-> curObject.asObject

    static member (/->)((predicate: NormativePredicate), (objectList: NormativeObject list)) =
        PredicateObject.List(predicate, objectList)

    static member inline (/->)
        ((predicate: NormativePredicate), (objectList: ^Object list when ^Object: (member asObject: NormativeObject)))
        =
        PredicateObject.List(predicate, objectList |> List.map _.asObject)

    member this.Iri =
        match this with
        | IriPredicate iri -> iri

    member this.asBasicNormativeObject = BasicNormativeObject.ofNormativePredicate this
    member this.asRdfTerm = this.Iri.asRdfTerm

and BasicNormativeObject =
    | IriObject of Iri
    | BNodeObject of BNode
    | LiteralObject of Literal

    member this.asRdfTerm =
        match this with
        | IriObject iri -> IriTerm iri |> BasicRdfTerm
        | BNodeObject bnode -> BNodeTerm bnode |> BasicRdfTerm
        | LiteralObject literal -> LiteralTerm literal |> BasicRdfTerm

    static member ofNormativeSubject(normativeSubject: NormativeSubject) =
        match normativeSubject with
        | IriSubject iri -> IriObject iri
        | BNodeSubject bnode -> BNodeObject bnode

    static member ofNormativePredicate(normativePredicate: NormativePredicate) =
        match normativePredicate with
        | IriPredicate iri -> IriObject iri

    member this.asObject = BasicNormativeObject this

and NormativeObject =
    | BasicNormativeObject of BasicNormativeObject
    | TripleTermObject of TripleTerm

and SubjectPredicate =

    { curSubject: NormativeSubject
      curPredicate: NormativePredicate }

and PredicateObject =
    | PredicateObject of NormativePredicate * NormativeObject

    member this.curPredicate =
        match this with
        | PredicateObject(curPredicate, curObject) -> curPredicate

    member this.curObject =
        match this with
        | PredicateObject(curPredicate, curObject) -> curObject

    static member inline (--/)((curSubject: NormativeSubject), (predicateObject: PredicateObject)) =
        NormativeTriple.SPO(curSubject, predicateObject.curPredicate, predicateObject.curObject)

    static member inline (--/)((curSubject: Iri), (predicateObject: PredicateObject)) =
        NormativeTriple.SPO(curSubject.asSubject, predicateObject.curPredicate, predicateObject.curObject)

    static member inline (--/)((curSubject: BNode), (predicateObject: PredicateObject)) =
        NormativeTriple.SPO(curSubject.asSubject, predicateObject.curPredicate, predicateObject.curObject)

    static member inline (--/)((curSubject: NamedIndividual), (predicateObject: PredicateObject)) =
        NormativeTriple.SPO(curSubject.asSubject, predicateObject.curPredicate, predicateObject.curObject)

    static member inline (--/)((curSubject: AnonymousIndividual), (predicateObject: PredicateObject)) =
        NormativeTriple.SPO(curSubject.asSubject, predicateObject.curPredicate, predicateObject.curObject)

    static member inline (--/)((curSubject: Individual), (predicateObject: PredicateObject)) =
        NormativeTriple.SPO(curSubject.asSubject, predicateObject.curPredicate, predicateObject.curObject)

    static member inline (--/)
        ((curSubject: ^Subject when ^Subject: (member asSubject: NormativeSubject)), (predicateObject: PredicateObject))
        =
        curSubject.asSubject --/ predicateObject

    static member inline (-+/)((subjects: NormativeSubject list), (predicateObject: PredicateObject)) =
        subjects
        |> List.map (fun curSubject ->
            NormativeTriple.SPO(curSubject, predicateObject.curPredicate, predicateObject.curObject))

    static member inline (-+/)
        (subjects: seq<#NamedIndividual>, predicateObject: PredicateObject)
        : NormativeTriple list =

        subjects
        |> Seq.map (fun subject ->
            NormativeTriple.SPO(IriSubject subject.Iri, predicateObject.curPredicate, predicateObject.curObject))
        |> Seq.toList

    static member inline (-+/)((subjects: Iri list), (predicateObject: PredicateObject)) =
        subjects
        |> List.map (fun curSubject ->
            NormativeTriple.SPO(curSubject.asSubject, predicateObject.curPredicate, predicateObject.curObject))

    static member inline (-+/)((subjects: BNode list), (predicateObject: PredicateObject)) =
        subjects
        |> List.map (fun curSubject ->
            NormativeTriple.SPO(curSubject.asSubject, predicateObject.curPredicate, predicateObject.curObject))

    static member inline (-+/)((subjects: NamedIndividual list), (predicateObject: PredicateObject)) =
        subjects
        |> List.map (fun curSubject ->
            NormativeTriple.SPO(curSubject.asSubject, predicateObject.curPredicate, predicateObject.curObject))

    static member inline (-+/)((subjects: AnonymousIndividual list), (predicateObject: PredicateObject)) =
        subjects
        |> List.map (fun curSubject ->
            NormativeTriple.SPO(curSubject.asSubject, predicateObject.curPredicate, predicateObject.curObject))

    static member inline (-+/)((subjects: Individual list), (predicateObject: PredicateObject)) =
        subjects
        |> List.map (fun curSubject ->
            NormativeTriple.SPO(curSubject.asSubject, predicateObject.curPredicate, predicateObject.curObject))

    static member inline (-+/)
        (
            (subjects: ^Subject list when ^Subject: (member asSubject: NormativeSubject)),
            (predicateObject: PredicateObject)
        ) =
        (subjects |> List.map _.asSubject) -+/ predicateObject

    static member List((curPredicate: NormativePredicate), (objectList: NormativeObject list)) : PredicateObjectList =
        match objectList with
        | [ curObject ] -> PredicateObjectList(curPredicate, curObject, List.empty)
        | headObject :: tailObjects -> PredicateObjectList(curPredicate, headObject, tailObjects)
        | [] -> invalidOp "One-or-more List must have at least one item."

    static member inline List
        ((curPredicate: NormativePredicate), (objectList: ^Object list when ^Object: (member asObject: NormativeObject))) =
        PredicateObject.List(curPredicate, objectList |> List.map _.asObject)

    static member inline List
        (
            (curPredicate: ^Predicate when ^Predicate: (member asPredicate: NormativePredicate)),
            (objectList: NormativeObject list)
        ) =
        PredicateObject.List(curPredicate.asPredicate, objectList)

    static member inline List
        (
            (curPredicate: ^Predicate when ^Predicate: (member asPredicate: NormativePredicate)),
            (objectList: ^Object list when ^Object: (member asObject: NormativeObject))
        ) =
        PredicateObject.List(curPredicate.asPredicate, objectList)

and PredicateObjectList = PredicateObjectList of NormativePredicate * NormativeObject * NormativeObject list

and BasicRdfTerm =
    | IriTerm of Iri
    | LiteralTerm of Literal
    | BNodeTerm of BNode

and RdfTerm =
    | BasicRdfTerm of BasicRdfTerm
    | RdfTripleTerm of TripleTerm

    static member inline sameTerm(term1: ^Term1 when ^Term1: (member asRdfTerm: RdfTerm)) =
        fun (term2: ^Term2 when ^Term2: (member asRdfTerm: RdfTerm)) ->
            match term1.asRdfTerm, term2.asRdfTerm with
            | RdfTripleTerm tripleTerm1, RdfTripleTerm tripleTerm2 -> tripleTerm1 = tripleTerm2
            | BasicRdfTerm basic1, BasicRdfTerm basic2 ->
                match basic1, basic2 with
                | IriTerm iri1, IriTerm iri2 -> iri1 = iri2
                | LiteralTerm literal1, LiteralTerm literal2 -> literal1 = literal2
                | BNodeTerm bnode1, BNodeTerm bnode2 -> bnode1 = bnode2
                | _, _ -> false
            | _, _ -> false

    static member inline isIRI(term: ^Term when ^Term: (member asRdfTerm: RdfTerm)) =
        match term.asRdfTerm with
        | BasicRdfTerm(IriTerm _) -> true
        | _ -> false

    static member inline isBLANK(term: ^Term when ^Term: (member asRdfTerm: RdfTerm)) =
        match term.asRdfTerm with
        | BasicRdfTerm(BNodeTerm _) -> true
        | _ -> false

    static member inline isLITERAL(term: ^Term when ^Term: (member asRdfTerm: RdfTerm)) =
        match term.asRdfTerm with
        | BasicRdfTerm(LiteralTerm _) -> true
        | _ -> false

    static member inline isNumeric(term: ^Term when ^Term: (member asRdfTerm: RdfTerm)) =

        match term.asRdfTerm with
        | BasicRdfTerm(LiteralTerm literal) ->
            match literal.datatypeIri.lexicalForm with
            | "http://www.w3.org/2001/XMLSchema#integer"
            | "http://www.w3.org/2001/XMLSchema#decimal"
            | "http://www.w3.org/2001/XMLSchema#float"
            | "http://www.w3.org/2001/XMLSchema#double" -> true
            | _ -> false
        | _ -> false

    static member STR(iri: Iri) = iri.identity
    static member STR(literal: Literal) = literal.lexicalForm
    static member LANG(literal: Literal) = literal.tryLanguageTag
    static member LANGDIR(literal: Literal) = literal.tryBaseDirection
    static member hasLANG(literal: Literal) = literal.tryLanguageTag.IsSome
    static member hasLANGDIR(literal: Literal) = literal.tryBaseDirection.IsSome
    static member DATATYPE(literal: Literal) = literal.datatypeIri
    static member IRI(iriString: string) = Iri.parser iriString
    static member BNODE(scope: string) = BNode.Mint scope

    static member STRDT((lexicalForm: string), (datatypeIri: DatatypeIri)) =
        if
            datatypeIri.lexicalForm = "http://www.w3.org/1999/02/22-rdf-syntax-ns#langString"
            || datatypeIri.lexicalForm = "http://www.w3.org/1999/02/22-rdf-syntax-ns#dirLangString"
        then
            invalidArg
                "datatypeIri"
                "STRDT should not be called with datatypeIRI argument rdf:langString or rdf:dirLangString. To create literals with these IRIs as datatype IRI, function STRLANG or STRLANGDIR should be used."
        else
            Literal.datatyped lexicalForm datatypeIri

    static member STRDT(lexicalForm: string) =
        fun (datatypeIri: DatatypeIri) -> RdfTerm.STRDT(lexicalForm, datatypeIri)

    static member STRLANG((lexicalForm: string), (languageTag: string)) =
        Literal.langString lexicalForm languageTag

    static member STRLANG(lexicalForm: string) =
        fun (languageTag: string) -> RdfTerm.STRLANG(lexicalForm, languageTag)

    static member STRLANGDIR((lexicalForm: string), (languageTag: string), (baseDirection: InitialTextDirection)) =
        Literal.dirLangString lexicalForm languageTag baseDirection


    static member STRLANGDIR(lexicalForm: string) =
        fun (languageTag: string) ->
            fun (baseDirection: InitialTextDirection) -> RdfTerm.STRLANGDIR(lexicalForm, languageTag, baseDirection)

    static member UUID() =
        let guid = Guid.NewGuid().asHyphenatedString
        guid.prefix "urn:uuid:" |> Iri.parser

    static member STRUUID() =
        Guid.NewGuid().asHyphenatedString |> Literal.plain

    static member STRLEN(source: Literal) = source.lexicalForm.runes.Length

    static member SUBSTR(source: Literal, startingLoc: int, ?length: int) =

        let runes = source.lexicalForm.runes

        let startPosition = int64 startingLoc

        let selected =
            runes
            |> Array.mapi (fun index rune -> int64 index + 1L, rune)
            |> Array.choose (fun (position, rune) ->
                let included =
                    position >= startPosition
                    && match length with
                       | None -> true
                       | Some count -> position < startPosition + int64 count

                if included then Some rune else None)

        let lexicalForm = selected |> Array.map _.ToString() |> String.concat ""

        Literal.map source (fun _ -> lexicalForm)

    static member UCASE(source: Literal) = Literal.map source _.ToUpperInvariant()
    static member LCASE(source: Literal) = Literal.map source _.ToLowerInvariant()

    static member STRSTARTS(arg1: Literal, arg2: Literal) =
        if arg1.isArgumentCompatibleWith arg2 then
            arg1.lexicalForm.StartsWith(arg2.lexicalForm, StringComparison.Ordinal)
        else
            invalidArg "arg2" "Arguments must be compatible."


    static member STRENDS(arg1: Literal, arg2: Literal) =
        if not (arg1.isArgumentCompatibleWith arg2) then
            invalidArg "arg2" "Arguments must be compatible."

        arg1.lexicalForm.EndsWith(arg2.lexicalForm, StringComparison.Ordinal)

    static member CONTAINS(arg1: Literal, arg2: Literal) =
        if not (arg1.isArgumentCompatibleWith arg2) then
            invalidArg "arg2" "Arguments must be compatible."

        arg1.lexicalForm.Contains(arg2.lexicalForm, StringComparison.Ordinal)

    static member STRBEFORE(arg1: Literal, arg2: Literal) =
        if not (arg1.isArgumentCompatibleWith arg2) then
            invalidArg "arg2" "Arguments must be compatible."

        match arg2.lexicalForm.substringFirstBeforeOrdinal arg1.lexicalForm with
        | Some lexicalForm -> Literal.map arg1 (fun _ -> lexicalForm)
        | None -> String.Empty

    static member STRAFTER(arg1: Literal, arg2: Literal) =
        if not (arg1.isArgumentCompatibleWith arg2) then
            invalidArg "arg2" "Arguments must be compatible."

        match arg2.lexicalForm.substringFirstAfterOrdinal arg1.lexicalForm with
        | Some lexicalForm -> Literal.map arg1 (fun _ -> lexicalForm)
        | None -> String.Empty

    static member CONCAT([<ParamArray>] arguments: Literal array) =

        match arguments with
        | [||] -> Literal.plain String.Empty

        | [| single |] -> single

        | _ ->
            let lexicalForm = arguments |> Array.map _.lexicalForm |> String.concat ""

            let argumentsHaveCommonLanguageTag =
                arguments
                |> Array.forall (fun argument ->
                    argument.language <> nilForm (rocksdb.primary ()) && argument.language = arguments[0].language)

            let argumentsHaveCommonBaseDirection =
                arguments
                |> Array.forall (fun argument ->
                    match argument.ltr, arguments[0].ltr with
                    | Some direction, Some firstDirection -> direction = firstDirection
                    | _, _ -> false)

            match argumentsHaveCommonLanguageTag, argumentsHaveCommonBaseDirection with
            | true, true when arguments[0].ltr = Some true ->
                Literal.dirLangString lexicalForm arguments[0].languageTag Ltr
            | true, true when arguments[0].ltr = Some false ->
                Literal.dirLangString lexicalForm arguments[0].languageTag Rtl
            | true, false -> Literal.langString lexicalForm arguments[0].languageTag
            | _, _ -> Literal.plain lexicalForm

    static member langMATCHES(languageTag: LanguageTag, languageRange: string) =

        let tag = languageTag.identity

        if languageRange = "*" then
            not (String.IsNullOrEmpty tag)
        else
            tag.Equals(languageRange, StringComparison.OrdinalIgnoreCase)
            || tag.StartsWith(languageRange + "-", StringComparison.OrdinalIgnoreCase)

    static member private regexOptions(flags: string) =

        flags
        |> Seq.fold
            (fun options flag ->
                match flag with
                | 'i' -> options ||| RegexOptions.IgnoreCase
                | 'm' -> options ||| RegexOptions.Multiline
                | 's' -> options ||| RegexOptions.Singleline
                | 'x' -> options ||| RegexOptions.IgnorePatternWhitespace
                | 'q' -> options
                | _ -> invalidArg "flags" $"Unsupported regex flag: {flag}")
            RegexOptions.CultureInvariant

    static member REGEX(source: Literal, pattern: string, ?flags: string) =

        let flags = defaultArg flags ""

        let pattern =
            if flags.Contains('q') then
                Regex.Escape(pattern)
            else
                pattern

        Regex.IsMatch(source.lexicalForm, pattern, RdfTerm.regexOptions flags)

    static member REPLACE(source: Literal, pattern: string, replacement: string, ?flags: string) =

        let flags = defaultArg flags ""

        let quoted = flags.Contains('q')

        let pattern = if quoted then Regex.Escape(pattern) else pattern

        let regex = Regex(pattern, RdfTerm.regexOptions flags)

        if regex.IsMatch("") then
            invalidArg "pattern" "Pattern must not match an empty string."

        let lexicalForm =
            if quoted then
                regex.Replace(source.lexicalForm, MatchEvaluator(fun _ -> replacement))
            else
                regex.Replace(
                    source.lexicalForm,
                    MatchEvaluator(fun matched ->

                        let result = StringBuilder()
                        let mutable index = 0

                        while index < replacement.Length do
                            match replacement[index] with
                            | '\\' ->
                                if index + 1 >= replacement.Length then
                                    invalidArg "replacement" "Invalid trailing escape."

                                match replacement[index + 1] with
                                | '\\'
                                | '$' as escaped ->
                                    result.Append(escaped) |> ignore
                                    index <- index + 2
                                | _ -> invalidArg "replacement" "Invalid replacement escape."

                            | '$' ->
                                let start = index + 1
                                let mutable finish = start

                                while finish < replacement.Length
                                      && replacement[finish] >= '0'
                                      && replacement[finish] <= '9' do
                                    finish <- finish + 1

                                if finish = start then
                                    invalidArg "replacement" "Expected a capture-group number."

                                let groupNumber = Int32.Parse(replacement[start .. finish - 1])

                                if groupNumber >= matched.Groups.Count then
                                    invalidArg "replacement" "Unknown capture group."

                                result.Append(matched.Groups[groupNumber].Value) |> ignore

                                index <- finish

                            | character ->
                                result.Append(character) |> ignore
                                index <- index + 1

                        result.ToString())
                )

        Literal.map source (fun _ -> lexicalForm)

    static member REGEX(source: Literal, pattern: Regex) = pattern.IsMatch(source.lexicalForm)

    static member REPLACE(source: Literal, pattern: Regex, replacement: string) =

        Literal.map source (fun lexicalForm -> pattern.Replace(lexicalForm, replacement))

    static member REPLACE(source: Literal, pattern: Regex, evaluator: MatchEvaluator) =

        Literal.map source (fun lexicalForm -> pattern.Replace(lexicalForm, evaluator))

    static member ENCODE_FOR_URI(source: Literal) =
        source.lexicalForm |> Uri.EscapeDataString |> Literal.plain

    static member TRIPLE(triple: NormativeTriple) : TripleTerm = TripleTerm triple

    static member inline TRIPLE(curSubject: ^Subject when ^Subject: (member asSubject: NormativeSubject)) =
        fun (curPredicate: ^Predicate when ^Predicate: (member asPredicate: NormativePredicate)) ->
            fun (curObject: ^Object when ^Object: (member asObject: NormativeObject)) ->
                NormativeTriple.SPO(curSubject.asSubject, curPredicate.asPredicate, curObject.asObject)
                |> TripleTerm

    static member SUBJECT(tripleTerm: TripleTerm) = tripleTerm.ttSubject
    static member SUBJECT(triple: NormativeTriple) = triple.normativeSubject

    static member inline SUBJECT(rdfTerm: ^Term when ^Term: (member asRdfTerm: RdfTerm)) =
        match rdfTerm.asRdfTerm with
        | RdfTripleTerm tripleTerm -> Some tripleTerm.ttSubject
        | _ -> None

    static member PREDICATE(tripleTerm: TripleTerm) = tripleTerm.ttPredicate
    static member PREDICATE(triple: NormativeTriple) = triple.normativePredicate

    static member inline PREDICATE(rdfTerm: ^Term when ^Term: (member asRdfTerm: RdfTerm)) =
        match rdfTerm.asRdfTerm with
        | RdfTripleTerm tripleTerm -> Some tripleTerm.ttPredicate
        | _ -> None

    static member OBJECT(tripleTerm: TripleTerm) = tripleTerm.ttObject
    static member OBJECT(triple: NormativeTriple) = triple.normativeObject

    static member inline OBJECT(rdfTerm: ^Term when ^Term: (member asRdfTerm: RdfTerm)) =
        match rdfTerm.asRdfTerm with
        | RdfTripleTerm tripleTerm -> Some tripleTerm.ttObject
        | _ -> None

    static member inline isTRIPLE(rdfTerm: ^Term when ^Term: (member asRdfTerm: RdfTerm)) =
        match rdfTerm.asRdfTerm with
        | RdfTripleTerm tripleTerm -> true
        | _ -> false

    static member private HASH(bytes: byte array) =
        bytes |> Convert.ToHexString |> _.ToLowerInvariant() |> Literal.plain

    static member MD5(source: Literal) =
        source.lexicalForm.mapUtf8 (fun utf8 -> MD5.HashData(utf8)) |> RdfTerm.HASH

    static member SHA1(source: Literal) =
        source.lexicalForm.mapUtf8 (fun utf8 -> SHA1.HashData(utf8)) |> RdfTerm.HASH


    static member SHA256(source: Literal) =
        source.lexicalForm.mapUtf8 (fun utf8 -> SHA256.HashData(utf8)) |> RdfTerm.HASH

    static member SHA384(source: Literal) =
        source.lexicalForm.mapUtf8 (fun utf8 -> SHA384.HashData(utf8)) |> RdfTerm.HASH

    static member SHA512(source: Literal) =
        source.lexicalForm.mapUtf8 (fun utf8 -> SHA512.HashData(utf8)) |> RdfTerm.HASH

and BasicNormativeGraph =
    { context: Iri option
      basicNormativeTriples: HashSet<BasicNormativeTriple> }

    member this.normativeTriples =
        this.basicNormativeTriples
        |> Seq.map BasicNormativeTriple.toNormativeTriple
        |> HashSet.ofSeq

and NormativeGraph =

    { context: Iri option
      normativeTriples: HashSet<NormativeTriple> }

    member this.BNodes =
        this.normativeTriples
        |> Seq.toArray
        |> Array.collect (fun normativeTriple -> normativeTriple.BNodes)

    member this.Iris =
        this.normativeTriples
        |> Seq.toArray
        |> Array.collect (fun normativeTriple -> normativeTriple.Iris)

    member this.BNodeIdentities =
        this.BNodes |> Array.map (fun (bnode: BNode) -> bnode.identity) |> HashSet.ofSeq

    /// https://w3c.github.io/rdf-interop/spec/#section-basicenc-algo
    member this.basicEncode: BasicNormativeGraph =
        let hasTripleTerms =
            this.normativeTriples
            |> Seq.exists (fun (triple: NormativeTriple) -> triple.normativeObject.IsTripleTermObject)

        let hasPropositionFormMarker =
            this.normativeTriples
            |> Seq.exists (fun triple -> triple.isPropositionFormMarker)

        if hasTripleTerms && hasPropositionFormMarker then
            invalidOp
                "RDF 1.2 basic encoding is undefined for a hybrid graph containing both triple terms and blank-node rdf:PropositionForm markers."
        // Freshness is checked on the exported blank-node identity, not only on
        // Doxaletheia's (scope, identity) equality, because external RDF libraries
        // generally expose the identifier without our scope component.
        let mutable extantBNodeIdentities = this.BNodeIdentities

        let freshBlankNode () =
            let rec create () =
                let sinsignId = Guid.NewGuid()
                let identity = sinsignId.ToString("N")

                if extantBNodeIdentities |> HashSet.contains identity then
                    create ()
                else
                    extantBNodeIdentities <- extantBNodeIdentities |> HashSet.add identity

                    { guid = sinsignId
                      scope =
                        this.context
                        |> Option.map (fun iri -> iri.lexicalForm)
                        |> Option.defaultValue String.Empty
                      localIdentifier = None }

            create ()

        let tripleTermMap = Generic.Dictionary<NormativeTriple, BNode>()
        let outputTriples = ResizeArray<BasicNormativeTriple>()

        let rec encodeNormativeObject (normativeObject: NormativeObject) : BasicNormativeObject =
            match normativeObject with
            | BasicNormativeObject basicObject -> basicObject
            | TripleTermObject tripleTerm -> encodeTripleTerm tripleTerm |> BNodeObject

        and encodeTripleTerm (tripleTerm: TripleTerm) : BNode =
            let (TripleTerm triple) = tripleTerm

            match tripleTermMap.TryGetValue triple with
            | true, existingBlankNode -> existingBlankNode
            | false, _ ->
                let encodedObject = encodeNormativeObject triple.normativeObject
                let blankNode = freshBlankNode ()
                tripleTermMap.Add(triple, blankNode)

                outputTriples.Add(
                    BasicNormativeTriple.PropositionForm
                        blankNode
                        (Iri.parser "http://www.w3.org/1999/02/22-rdf-syntax-ns#type")
                        (IriObject(Iri.parser "http://www.w3.org/1999/02/22-rdf-syntax-ns#PropositionForm"))
                )

                outputTriples.Add(
                    BasicNormativeTriple.PropositionForm
                        blankNode
                        (Iri.parser "http://www.w3.org/1999/02/22-rdf-syntax-ns#PropositionFormSubject")
                        triple.normativeSubject.asBasicNormativeObject
                )

                outputTriples.Add(
                    BasicNormativeTriple.PropositionForm
                        blankNode
                        (Iri.parser "http://www.w3.org/1999/02/22-rdf-syntax-ns#PropositionFormPredicate")
                        triple.normativePredicate.asBasicNormativeObject
                )

                outputTriples.Add(
                    BasicNormativeTriple.PropositionForm
                        blankNode
                        (Iri.parser "http://www.w3.org/1999/02/22-rdf-syntax-ns#PropositionFormObject")
                        encodedObject
                )

                blankNode

        for normativeTriple in this.normativeTriples do
            outputTriples.Add
                { normativeSubject = normativeTriple.normativeSubject
                  normativePredicate = normativeTriple.normativePredicate
                  basicNormativeObject = encodeNormativeObject normativeTriple.normativeObject }

        { context = this.context
          basicNormativeTriples = outputTriples |> HashSet.ofSeq }

and NormativeQuad =
    { normativeTriple: NormativeTriple
      graphName: GraphName option }

and GraphName =
    | GraphName of NormativeSubject

    member this.normativeSubject =
        match this with
        | GraphName normativeSubject -> normativeSubject

    member this.identity =
        match this.normativeSubject with
        | IriSubject iri -> iri.lexicalForm
        | BNodeSubject bnode -> bnode.identity



module Literal =

    let fromStoredText (identityText: string) : Literal =

        match identityText.Split(':') with
        | [| lexicalForm; datatype; language; direction |] ->
            { lexicalFormID = UInt64.Parse(lexicalForm) |> Unsafe.cast
              datatype = UInt64.Parse(datatype) |> Unsafe.cast
              language = UInt64.Parse(language) |> Unsafe.cast
              ltr =
                match direction with
                | "0" -> None
                | "1" -> Some true
                | "2" -> Some false
                | _ -> failwith $"Invalid literal direction: {direction}" }

        | _ -> failwith $"Invalid literal identity: {identityText}"

    let tryGet (identity: uint64<literalID>) : Literal option =
        Literal.tryText identity
        |> Option.map fromStoredText

    let get (identity: uint64<literalID>) : Literal =
        tryGet identity
        |> Option.defaultWith (fun () ->
            invalidArg (nameof identity) "Unknown literal identity.")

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


let iriref (iriString: string) = Iri.parser iriString

type BNode with
    static member skolemize(bnode: BNode) =
        iriref $"https://eristocrates.dev/.well-known/genid/{bnode.identity}"

[<Measure>]
type htmlString

[<Measure>]
type xmlString

[<Measure>]
type jsonString

[<Measure>]
type javascriptString



module VocabularyNamespace =

    module xsd =
        let _namespace =
            VocabularyNamespace.PREFIX "xsd" "http://www.w3.org/2001/XMLSchema#"


        module Measure =
            [<Measure>]
            type anyURI =
                static member datatype: Datatype<anyURI> = { _datatypeIri = _namespace.datatype "anyURI" }

            [<Measure>]
            type base64Binary =

                static member datatype: Datatype<base64Binary> =
                    { _datatypeIri = _namespace.datatype "base64Binary" }

            [<Measure>]
            type boolean =

                static member datatype: Datatype<boolean> = { _datatypeIri = _namespace.datatype "boolean" }

            [<Measure>]
            type date =

                static member datatype: Datatype<date> = { _datatypeIri = _namespace.datatype "date" }

            [<Measure>]
            type dateTime =
                static member datatype: Datatype<dateTime> = { _datatypeIri = _namespace.datatype "dateTime" }

            [<Measure>]
            type dateTimeStamp =
                static member datatype: Datatype<dateTimeStamp> =
                    { _datatypeIri = _namespace.datatype "dateTimeStamp" }

            [<Measure>]
            type decimal =

                static member datatype: Datatype<decimal> = { _datatypeIri = _namespace.datatype "decimal" }

            [<Measure>]
            type precisionDecimal =

                static member datatype: Datatype<precisionDecimal> =
                    { _datatypeIri = _namespace.datatype "precisionDecimal" }

            [<Measure>]
            type integer =
                static member datatype: Datatype<integer> = { _datatypeIri = _namespace.datatype "integer" }

            [<Measure>]
            type long =

                static member datatype: Datatype<long> = { _datatypeIri = _namespace.datatype "long" }

            [<Measure>]
            type int =

                static member datatype: Datatype<int> = { _datatypeIri = _namespace.datatype "int" }

            [<Measure>]
            type short =

                static member datatype: Datatype<short> = { _datatypeIri = _namespace.datatype "short" }

            [<Measure>]
            type byte =

                static member datatype: Datatype<byte> = { _datatypeIri = _namespace.datatype "byte" }

            [<Measure>]
            type nonNegativeInteger =

                static member datatype: Datatype<nonNegativeInteger> =
                    { _datatypeIri = _namespace.datatype "nonNegativeInteger" }

            [<Measure>]
            type positiveInteger =

                static member datatype: Datatype<positiveInteger> =
                    { _datatypeIri = _namespace.datatype "positiveInteger" }

            [<Measure>]
            type unsignedLong =

                static member datatype: Datatype<unsignedLong> =
                    { _datatypeIri = _namespace.datatype "unsignedLong" }

            [<Measure>]
            type unsignedInt =

                static member datatype: Datatype<unsignedInt> =
                    { _datatypeIri = _namespace.datatype "unsignedInt" }

            [<Measure>]
            type unsignedShort =

                static member datatype: Datatype<unsignedShort> =
                    { _datatypeIri = _namespace.datatype "unsignedShort" }

            [<Measure>]
            type unsignedByte =

                static member datatype: Datatype<unsignedByte> =
                    { _datatypeIri = _namespace.datatype "unsignedByte" }

            [<Measure>]
            type nonPositiveInteger =

                static member datatype: Datatype<nonPositiveInteger> =
                    { _datatypeIri = _namespace.datatype "nonPositiveInteger" }

            [<Measure>]
            type negativeInteger =

                static member datatype: Datatype<negativeInteger> =
                    { _datatypeIri = _namespace.datatype "negativeInteger" }

            [<Measure>]
            type double =

                static member datatype: Datatype<double> = { _datatypeIri = _namespace.datatype "double" }

            [<Measure>]
            type duration =

                static member datatype: Datatype<duration> = { _datatypeIri = _namespace.datatype "duration" }

            [<Measure>]
            type dayTimeDuration =

                static member datatype: Datatype<dayTimeDuration> =
                    { _datatypeIri = _namespace.datatype "dayTimeDuration" }

            [<Measure>]
            type float =

                static member datatype: Datatype<float> = { _datatypeIri = _namespace.datatype "float" }

            [<Measure>]
            type hexBinary =
                static member datatype: Datatype<hexBinary> =
                    { _datatypeIri = _namespace.datatype "hexBinary" }

            [<Measure>]
            type time =

                static member datatype: Datatype<time> = { _datatypeIri = _namespace.datatype "time" }

            [<Measure>]
            type yearMonthDuration =

                static member datatype: Datatype<yearMonthDuration> =
                    { _datatypeIri = _namespace.datatype "yearMonthDuration" }

            [<Measure>]
            type gDay =

                static member datatype: Datatype<gDay> = { _datatypeIri = _namespace.datatype "gDay" }

            [<Measure>]
            type gMonth =

                static member datatype: Datatype<gMonth> = { _datatypeIri = _namespace.datatype "gMonth" }

            [<Measure>]
            type gMonthDay =

                static member datatype: Datatype<gMonthDay> =
                    { _datatypeIri = _namespace.datatype "gMonthDay" }

            [<Measure>]
            type gYear =

                static member datatype: Datatype<gYear> = { _datatypeIri = _namespace.datatype "gYear" }

            [<Measure>]
            type gYearMonth =

                static member datatype: Datatype<gYearMonth> =
                    { _datatypeIri = _namespace.datatype "gYearMonth" }

            [<Measure>]
            type string =
                static member datatype: Datatype<string> = { _datatypeIri = _namespace.datatype "string" }

            [<Measure>]
            type normalizedString =

                static member datatype: Datatype<normalizedString> =
                    { _datatypeIri = _namespace.datatype "normalizedString" }

            [<Measure>]
            type token =

                static member datatype: Datatype<token> = { _datatypeIri = _namespace.datatype "token" }

            [<Measure>]
            type language =

                static member datatype: Datatype<language> = { _datatypeIri = _namespace.datatype "language" }

            [<Measure>]
            type Name =

                static member datatype: Datatype<Name> = { _datatypeIri = _namespace.datatype "Name" }

            [<Measure>]
            type NCName =

                static member datatype: Datatype<NCName> = { _datatypeIri = _namespace.datatype "NCName" }

            [<Measure>]
            type NMTOKEN =

                static member datatype: Datatype<NMTOKEN> = { _datatypeIri = _namespace.datatype "NMTOKEN" }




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
        let enumeration = _namespace.facet "enumeration"
        let fractionDigits = _namespace.facet "fractionDigits"
        let length = _namespace.facet "length"
        let maxExclusive = _namespace.facet "maxExclusive"
        let maxInclusive = _namespace.facet "maxInclusive"
        let maxLength = _namespace.facet "maxLength"
        let minExclusive = _namespace.facet "minExclusive"
        let minInclusive = _namespace.facet "minInclusive"
        let minLength = _namespace.facet "minLength"
        let pattern = _namespace.facet "pattern"
        let totalDigits = _namespace.facet "totalDigits"
        let whiteSpace = _namespace.facet "whiteSpace"

    module rdf =
        let _namespace =
            VocabularyNamespace.PREFIX "rdf" "http://www.w3.org/1999/02/22-rdf-syntax-ns#"

        module Measure =
            /// https://www.w3.org/TR/rdf-plain-literal-1/
            [<Measure>]
            type langString =

                /// https://www.w3.org/TR/rdf-plain-literal-1/
                static member Datatype: Datatype<langString> =
                    { _datatypeIri = _namespace.datatype "langString" }

            [<Measure>]
            type dirLangString =

                /// https://www.w3.org/TR/rdf-plain-literal-1/
                static member Datatype: Datatype<dirLangString> =
                    { _datatypeIri = _namespace.datatype "dirLangString" }

            [<Measure>]
            type PlainLiteral =

                /// https://www.w3.org/TR/rdf-plain-literal-1/
                static member Datatype: Datatype<PlainLiteral> =
                    { _datatypeIri = _namespace.datatype "PlainLiteral" }

            [<Measure>]
            type HTML =

                static member Datatype: Datatype<HTML> = { _datatypeIri = _namespace.datatype "HTML" }

            [<Measure>]
            type JSON =

                static member Datatype: Datatype<JSON> = { _datatypeIri = _namespace.datatype "JSON" }

            [<Measure>]
            type XMLLiteral =

                static member Datatype: Datatype<XMLLiteral> =
                    { _datatypeIri = _namespace.datatype "XMLLiteral" }

        let langString = Measure.langString.Datatype
        let dirLangString = Measure.dirLangString.Datatype
        let PlainLiteral = Measure.PlainLiteral.Datatype
        let XMLLiteral = Measure.XMLLiteral.Datatype
        let HTML = Measure.HTML.Datatype
        let JSON = Measure.JSON.Datatype
        let nil = _namespace.prefix "nil"
        /// https://www.w3.org/TR/rdf-plain-literal-1/
        let type' = _namespace.prefix "type"
        let value = _namespace.prefix "value"
        let langRange = _namespace.facet "langRange"
        // https://w3c.github.io/rdf-interop/spec/#section-basicenc-definition
        let PropositionForm = _namespace.prefix "PropositionForm"
        let propositionFormSubject = _namespace.prefix "propositionFormSubject"
        let propositionFormPredicate = _namespace.prefix "propositionFormPredicate"
        let propositionFormObject = _namespace.prefix "propositionFormObject"
    // https://www.w3.org/TR/rdf12-xml/#coreSyntaxTerms

    module xhtml =
        let _namespace =
            VocabularyNamespace.PREFIX "xhtmld" "http://www.w3.org/1999/xhtml/datatypes/"

        module Measure =
            [<Measure>]
            type Length =

                static member Datatype: Datatype<Length> = { _datatypeIri = _namespace.datatype "Length" }

            [<Measure>]
            type LinkTypes =

                static member Datatype: Datatype<LinkTypes> =
                    { _datatypeIri = _namespace.datatype "LinkTypes" }

            [<Measure>]
            type MediaDesc =

                static member Datatype: Datatype<MediaDesc> =
                    { _datatypeIri = _namespace.datatype "MediaDesc" }

            [<Measure>]
            type MultiLength =

                static member Datatype: Datatype<MultiLength> =
                    { _datatypeIri = _namespace.datatype "MultiLength" }

            [<Measure>]
            type Number =

                static member Datatype: Datatype<Number> = { _datatypeIri = _namespace.datatype "Number" }

            [<Measure>]
            type Pixels =

                static member Datatype: Datatype<Pixels> = { _datatypeIri = _namespace.datatype "Pixels" }

            [<Measure>]
            type Script =

                static member Datatype: Datatype<Script> = { _datatypeIri = _namespace.datatype "Script" }

            [<Measure>]
            type Color =

                static member Datatype: Datatype<Color> = { _datatypeIri = _namespace.datatype "Color" }

            [<Measure>]
            type Text =

                static member Datatype: Datatype<Text> = { _datatypeIri = _namespace.datatype "Text" }

            [<Measure>]
            type Character =

                static member Datatype: Datatype<Character> =
                    { _datatypeIri = _namespace.datatype "Character" }

            [<Measure>]
            type Charset =

                static member Datatype: Datatype<Charset> = { _datatypeIri = _namespace.datatype "Charset" }

            [<Measure>]
            type Charsets =

                static member Datatype: Datatype<Charsets> = { _datatypeIri = _namespace.datatype "Charsets" }

            [<Measure>]
            type ContentType =

                static member Datatype: Datatype<ContentType> =
                    { _datatypeIri = _namespace.datatype "ContentType" }

            [<Measure>]
            type ContentTypes =

                static member Datatype: Datatype<ContentTypes> =
                    { _datatypeIri = _namespace.datatype "ContentTypes" }

            [<Measure>]
            type Datetime =

                static member Datatype: Datatype<Datetime> = { _datatypeIri = _namespace.datatype "Datetime" }

            [<Measure>]
            type FPI =

                static member Datatype: Datatype<FPI> = { _datatypeIri = _namespace.datatype "FPI" }

            [<Measure>]
            type FrameTarget =

                static member Datatype: Datatype<FrameTarget> =
                    { _datatypeIri = _namespace.datatype "FrameTarget" }

            [<Measure>]
            type LanguageCode =

                static member Datatype: Datatype<LanguageCode> =
                    { _datatypeIri = _namespace.datatype "LanguageCode" }

            [<Measure>]
            type LanguageCodes =

                static member Datatype: Datatype<LanguageCodes> =
                    { _datatypeIri = _namespace.datatype "LanguageCodes" }

            [<Measure>]
            type URI =

                static member Datatype: Datatype<URI> = { _datatypeIri = _namespace.datatype "URI" }

            [<Measure>]
            type URIs =

                static member Datatype: Datatype<URIs> = { _datatypeIri = _namespace.datatype "URIs" }

            [<Measure>]
            type URIREF =

                static member Datatype: Datatype<URIREF> = { _datatypeIri = _namespace.datatype "URIREF" }

            [<Measure>]
            type MultiLengths =

                static member Datatype: Datatype<MultiLengths> =
                    { _datatypeIri = _namespace.datatype "MultiLengths" }

            [<Measure>]
            type CDATA =

                static member Datatype: Datatype<CDATA> = { _datatypeIri = _namespace.datatype "CDATA" }

            [<Measure>]
            type CURIE =

                static member Datatype: Datatype<CURIE> = { _datatypeIri = _namespace.datatype "CURIE" }

            [<Measure>]
            type CURIEs =

                static member Datatype: Datatype<CURIEs> = { _datatypeIri = _namespace.datatype "CURIEs" }

            [<Measure>]
            type SafeCURIE =

                static member Datatype: Datatype<SafeCURIE> =
                    { _datatypeIri = _namespace.datatype "SafeCURIE" }

            [<Measure>]
            type SafeCURIEs =

                static member Datatype: Datatype<SafeCURIEs> =
                    { _datatypeIri = _namespace.datatype "SafeCURIEs" }

            [<Measure>]
            type URIorSafeCURIE =

                static member Datatype: Datatype<URIorSafeCURIE> =
                    { _datatypeIri = _namespace.datatype "URIorSafeCURIE" }

            [<Measure>]
            type URIorSafeCURIEs =

                static member Datatype: Datatype<URIorSafeCURIEs> =
                    { _datatypeIri = _namespace.datatype "URIorSafeCURIEs" }

            [<Measure>]
            type PREFIX =

                static member Datatype: Datatype<PREFIX> = { _datatypeIri = _namespace.datatype "PREFIX" }

            [<Measure>]
            type PREFIXes =

                static member Datatype: Datatype<PREFIXes> = { _datatypeIri = _namespace.datatype "PREFIXes" }

            [<Measure>]
            type TERM =

                static member Datatype: Datatype<TERM> = { _datatypeIri = _namespace.datatype "TERM" }

            [<Measure>]
            type CURIEorIri =

                static member Datatype: Datatype<CURIEorIri> =
                    { _datatypeIri = _namespace.datatype "CURIEorIri" }

            [<Measure>]
            type CURIEorIris =

                static member Datatype: Datatype<CURIEorIris> =
                    { _datatypeIri = _namespace.datatype "CURIEorIris" }

            [<Measure>]
            type SafeCURIEorCURIEorIri =

                static member Datatype: Datatype<SafeCURIEorCURIEorIri> =
                    { _datatypeIri = _namespace.datatype "SafeCURIEorCURIEorIri" }

            [<Measure>]
            type SafeCURIEorCURIEorIris =

                static member Datatype: Datatype<SafeCURIEorCURIEorIris> =
                    { _datatypeIri = _namespace.datatype "SafeCURIEorCURIEorIris" }

            [<Measure>]
            type AbsIri =

                static member Datatype: Datatype<AbsIri> = { _datatypeIri = _namespace.datatype "AbsIri" }

            [<Measure>]
            type TERMorCURIEorAbsIri =

                static member Datatype: Datatype<TERMorCURIEorAbsIri> =
                    { _datatypeIri = _namespace.datatype "TERMorCURIEorAbsIri" }

            [<Measure>]
            type TERMorCURIEorAbsIris =

                static member Datatype: Datatype<TERMorCURIEorAbsIris> =
                    { _datatypeIri = _namespace.datatype "TERMorCURIEorAbsIris" }

        let Length = Measure.Length.Datatype
        let LinkTypes = Measure.LinkTypes.Datatype
        let MediaDesc = Measure.MediaDesc.Datatype
        let MultiLength = Measure.MultiLength.Datatype
        let Number = Measure.Number.Datatype
        let Pixels = Measure.Pixels.Datatype
        let Script = Measure.Script.Datatype
        let Color = Measure.Color.Datatype
        let Text = Measure.Text.Datatype
        let Character = Measure.Character.Datatype
        let Charset = Measure.Charset.Datatype
        let Charsets = Measure.Charsets.Datatype
        let ContentType = Measure.ContentType.Datatype
        let ContentTypes = Measure.ContentTypes.Datatype
        let Datetime = Measure.Datetime.Datatype
        let FPI = Measure.FPI.Datatype
        let FrameTarget = Measure.FrameTarget.Datatype
        let LanguageCode = Measure.LanguageCode.Datatype
        let LanguageCodes = Measure.LanguageCodes.Datatype
        let URI = Measure.URI.Datatype
        let URIs = Measure.URIs.Datatype
        let URIREF = Measure.URIREF.Datatype
        let MultiLengths = Measure.MultiLengths.Datatype
        let CDATA = Measure.CDATA.Datatype
        let CURIE = Measure.CURIE.Datatype
        let CURIEs = Measure.CURIEs.Datatype
        let SafeCURIE = Measure.SafeCURIE.Datatype
        let SafeCURIEs = Measure.SafeCURIEs.Datatype
        let URIorSafeCURIE = Measure.URIorSafeCURIE.Datatype
        let URIorSafeCURIEs = Measure.URIorSafeCURIEs.Datatype
        let PREFIX = Measure.PREFIX.Datatype
        let PREFIXes = Measure.PREFIXes.Datatype
        let TERM = Measure.TERM.Datatype
        let CURIEorIri = Measure.CURIEorIri.Datatype
        let CURIEorIris = Measure.CURIEorIris.Datatype
        let SafeCURIEorCURIEorIri = Measure.SafeCURIEorCURIEorIri.Datatype
        let SafeCURIEorCURIEorIris = Measure.SafeCURIEorCURIEorIris.Datatype
        let AbsIri = Measure.AbsIri.Datatype
        let TERMorCURIEorAbsIri = Measure.TERMorCURIEorAbsIri.Datatype
        let TERMorCURIEorAbsIris = Measure.TERMorCURIEorAbsIris.Datatype

    module rdfa =
        let _namespace = VocabularyNamespace.PREFIX "rdfa" "http://www.w3.org/ns/rdfa#"

        open LitXml
        open FSharp.ViewEngine
        open type Html
        open BrowserApi.Css.Authoring

        type Attribute =
            private
            | RDFa of string

            member this.localName =
                let (RDFa localName) = this
                localName

            member this.Xml = attr this.localName

            member this.Html = _attr this.localName

            member this.css = AttrSelector this.localName

        let about = RDFa "about"
        let content = RDFa "content"
        let datatype = RDFa "datatype"
        let href = RDFa "href"
        let inlist = RDFa "inlist"
        let prefix = RDFa "prefix"
        let property = RDFa "property"
        let rel = RDFa "rel"
        let resource = RDFa "resource"
        let rev = RDFa "rev"
        let src = RDFa "src"
        let typeof_ = RDFa "typeof"
        let vocab = RDFa "vocab"
        let context = _namespace.prefix "context"
        let copy = _namespace.prefix "copy"
        let DocumentError = _namespace.prefix "DocumentError"
        let Error = _namespace.prefix "Error"
        let Info = _namespace.prefix "Info"
        let Pattern = _namespace.prefix "Pattern"
        let PGClass = _namespace.prefix "PGClass"
        let PrefixMapping = _namespace.prefix "PrefixMapping"
        let PrefixOrTermMapping = _namespace.prefix "PrefixOrTermMapping"
        let PrefixRedefinition = _namespace.prefix "PrefixRedefinition"
        let term = _namespace.prefix "term"
        let TermMapping = _namespace.prefix "TermMapping"
        let UnresolvedCURIE = _namespace.prefix "UnresolvedCURIE"
        let UnresolvedTerm = _namespace.prefix "UnresolvedTerm"
        let uri = _namespace.prefix "uri"
        let usesVocabulary = _namespace.prefix "usesVocabulary"
        let VocabReferenceError = _namespace.prefix "VocabReferenceError"
        let vocabulary = _namespace.prefix "vocabulary"
        let Warning = _namespace.prefix "Warning"

    module spdx =
        let _namespace =
            VocabularyNamespace.PREFIX "spdx" "https://spdx.org/rdf/3.0.1/terms/Core/"

        module Measure =
            [<Measure>]
            type MediaType =

                static member datatype: Datatype<MediaType> =
                    { _datatypeIri = _namespace.datatype "MediaType" }

        let MediaType = Measure.MediaType.datatype

    module owl =
        let _namespace = VocabularyNamespace.PREFIX "owl" "http://www.w3.org/2002/07/owl#"

        module Measure =
            [<Measure>]
            type rational =

                static member Datatype: Datatype<rational> = { _datatypeIri = _namespace.datatype "rational" }

            [<Measure>]
            type real =

                static member Datatype: Datatype<real> = { _datatypeIri = _namespace.datatype "real" }

        let rational = Measure.rational.Datatype
        let real = Measure.real.Datatype

open VocabularyNamespace
open System.Numerics
open System.Text.Json

type Uri with
    member this.xsd'anyURI = this.OriginalString ^^ xsd.anyURI

    static member literalValue(literal: string<xsd.Measure.anyURI>) : Uri = UMX.untag literal |> Uri

type Iri with
    member this.xsd'anyURI = this.lexicalForm ^^ xsd.anyURI

    static member literalValue(literal: string<xsd.Measure.anyURI>) : Iri = UMX.untag literal |> iriref

type Int16 with
    member this.xsd'short = this.ToString(CultureInfo.InvariantCulture) ^^ xsd.short

    static member literalValue(literal: string<xsd.Measure.short>) : Int16 = UMX.untag literal |> XmlConvert.ToInt16

type UInt16 with
    member this.xsd'unsignedShort =
        this.ToString(CultureInfo.InvariantCulture) ^^ xsd.unsignedShort

    static member literalValue(literal: string<xsd.Measure.unsignedShort>) : UInt16 =
        UMX.untag literal |> XmlConvert.ToUInt16

type Int32 with
    member this.xsd'int = this.ToString(CultureInfo.InvariantCulture) ^^ xsd.int

    static member literalValue(literal: string<xsd.Measure.int>) : Int32 = UMX.untag literal |> XmlConvert.ToInt32

type UInt32 with
    member this.xsd'unsignedInt =
        this.ToString(CultureInfo.InvariantCulture) ^^ xsd.unsignedInt

    static member literalValue(literal: string<xsd.Measure.unsignedInt>) : UInt32 =
        UMX.untag literal |> XmlConvert.ToUInt32

type Int64 with
    member this.xsd'long = this.ToString(CultureInfo.InvariantCulture) ^^ xsd.long

    static member literalValue(literal: string<xsd.Measure.long>) : Int64 = UMX.untag literal |> XmlConvert.ToInt64

type UInt64 with
    member this.xsd'unsignedLong =
        this.ToString(CultureInfo.InvariantCulture) ^^ xsd.unsignedLong

    static member literalValue(literal: string<xsd.Measure.unsignedLong>) : UInt64 =
        UMX.untag literal |> XmlConvert.ToUInt64

type Decimal with
    member this.xsd'decimal = this.ToString(CultureInfo.InvariantCulture) ^^ xsd.decimal

    static member literalValue(literal: string<xsd.Measure.decimal>) : Decimal =
        UMX.untag literal |> XmlConvert.ToDecimal

type Single with
    member this.xsd'float =
        let lexicalForm =
            match this.ToString("R", CultureInfo.InvariantCulture) with
            | "Infinity" -> "INF"
            | "-Infinity" -> "-INF"
            | value -> value

        lexicalForm ^^ xsd.float

    static member literalValue(literal: string<xsd.Measure.float>) : Single =
        UMX.untag literal |> XmlConvert.ToSingle

type Double with
    member this.xsd'double =
        let lexicalForm =
            match this.ToString("R", CultureInfo.InvariantCulture) with
            | "Infinity" -> "INF"
            | "-Infinity" -> "-INF"
            | value -> value

        lexicalForm ^^ xsd.double

    static member literalValue(literal: string<xsd.Measure.double>) : Double =
        UMX.untag literal |> XmlConvert.ToDouble

type DateOnly with
    member this.xsd'date =
        this.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ^^ xsd.date

    static member literalValue(literal: string<xsd.Measure.date>) : DateOnly =
        DateOnly.ParseExact(UMX.untag literal, "yyyy-MM-dd", CultureInfo.InvariantCulture)

type DateTime with
    member this.xsd'dateTime =
        this.ToString("o", CultureInfo.InvariantCulture) ^^ xsd.dateTime

    static member literalValue(literal: string<xsd.Measure.dateTime>) : DateTime =
        DateTime.Parse(UMX.untag literal, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)

type DateTimeOffset with
    member this.xsd'dateTime =
        this.ToString("o", CultureInfo.InvariantCulture) ^^ xsd.dateTime

    member this.xsd'dateTimeStamp =
        this.ToString("o", CultureInfo.InvariantCulture) ^^ xsd.dateTimeStamp

    static member literalValue'dateTime(literal: string<xsd.Measure.dateTime>) : DateTimeOffset =
        DateTimeOffset.Parse(UMX.untag literal, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)

    static member literalValue'dateTimeStamp(literal: string<xsd.Measure.dateTimeStamp>) : DateTimeOffset =
        DateTimeOffset.Parse(UMX.untag literal, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)

type TimeOnly with
    member this.xsd'time =
        this.ToString("HH:mm:ss.fffffff", CultureInfo.InvariantCulture) ^^ xsd.time

    static member literalValue(literal: string<xsd.Measure.time>) : TimeOnly =
        TimeOnly.Parse(UMX.untag literal, CultureInfo.InvariantCulture)

type Byte with
    static member xsd'base64Binary(bytes: byte array) =
        Convert.ToBase64String(bytes) ^^ xsd.base64Binary

    static member xsd'hexBinary(bytes: byte array) =
        Convert.ToHexString(bytes) ^^ xsd.hexBinary

    member this.xsd'unsignedByte =
        this.ToString(CultureInfo.InvariantCulture) ^^ xsd.unsignedByte

    static member literalValue(literal: string<xsd.Measure.unsignedByte>) : Byte =
        UMX.untag literal |> XmlConvert.ToByte

    static member literalValue'base64Binary(literal: string<xsd.Measure.base64Binary>) : byte array =
        UMX.untag literal |> Convert.FromBase64String

    static member literalValue'hexBinary(literal: string<xsd.Measure.hexBinary>) : byte array =
        UMX.untag literal |> Convert.FromHexString

type SByte with
    member this.xsd'byte = this.ToString(CultureInfo.InvariantCulture) ^^ xsd.byte

    static member literalValue(literal: string<xsd.Measure.byte>) : SByte =
        SByte.Parse(UMX.untag literal, CultureInfo.InvariantCulture)

type Boolean with
    member this.xsd'boolean =
        if this then
            "true" ^^ xsd.boolean
        else
            "false" ^^ xsd.boolean

    static member literalValue(literal: string<xsd.Measure.boolean>) : Boolean =
        UMX.untag literal |> XmlConvert.ToBoolean

type TimeSpan with
    member this.xsd'duration = XmlConvert.ToString(this) ^^ xsd.duration

    member this.xsd'dayTimeDuration = XmlConvert.ToString(this) ^^ xsd.dayTimeDuration

    static member literalValue'duration(literal: string<xsd.Measure.duration>) : TimeSpan =
        UMX.untag literal |> XmlConvert.ToTimeSpan

    static member literalValue'dayTimeDuration(literal: string<xsd.Measure.dayTimeDuration>) : TimeSpan =
        UMX.untag literal |> XmlConvert.ToTimeSpan

type BigInteger with
    member this.xsd'positiveInteger =
        if this <= BigInteger.Zero then
            invalidArg "value" "Expected a positive integer"

        this.ToString(CultureInfo.InvariantCulture) ^^ xsd.positiveInteger

    member this.xsd'nonPositiveInteger =
        if this > BigInteger.Zero then
            invalidArg "value" "Expected a non-positive integer"

        this.ToString(CultureInfo.InvariantCulture) ^^ xsd.nonPositiveInteger

    member this.xsd'negativeInteger =
        if this >= BigInteger.Zero then
            invalidArg "value" "Expected a negative integer"

        this.ToString(CultureInfo.InvariantCulture) ^^ xsd.negativeInteger

    member this.xsd'integer = this.ToString(CultureInfo.InvariantCulture) ^^ xsd.integer

    member this.xsd'nonNegativeInteger =
        if this < BigInteger.Zero then
            invalidArg "value" "Expected a non-negative integer"

        this.ToString(CultureInfo.InvariantCulture) ^^ xsd.nonNegativeInteger

    static member literalValue(literal: string<xsd.Measure.integer>) : BigInteger =
        BigInteger.Parse(UMX.untag literal, NumberStyles.Integer, CultureInfo.InvariantCulture)

    static member literalValue'positiveInteger(literal: string<xsd.Measure.positiveInteger>) : BigInteger =
        let value =
            BigInteger.Parse(UMX.untag literal, NumberStyles.Integer, CultureInfo.InvariantCulture)

        if value <= BigInteger.Zero then
            invalidArg "literal" "Expected a positive integer"

        value

    static member literalValue'nonPositiveInteger(literal: string<xsd.Measure.nonPositiveInteger>) : BigInteger =
        let value =
            BigInteger.Parse(UMX.untag literal, NumberStyles.Integer, CultureInfo.InvariantCulture)

        if value > BigInteger.Zero then
            invalidArg "literal" "Expected a non-positive integer"

        value

    static member literalValue'negativeInteger(literal: string<xsd.Measure.negativeInteger>) : BigInteger =
        let value =
            BigInteger.Parse(UMX.untag literal, NumberStyles.Integer, CultureInfo.InvariantCulture)

        if value >= BigInteger.Zero then
            invalidArg "literal" "Expected a negative integer"

        value

    static member literalValue'nonNegativeInteger(literal: string<xsd.Measure.nonNegativeInteger>) : BigInteger =
        let value =
            BigInteger.Parse(UMX.untag literal, NumberStyles.Integer, CultureInfo.InvariantCulture)

        if value < BigInteger.Zero then
            invalidArg "literal" "Expected a non-negative integer"

        value

type JsonElement with
    member this.rdf'JSON = this.GetRawText() ^^ rdf.JSON

    static member literalValue(literal: string<rdf.Measure.JSON>) : JsonElement =
        use document = JsonDocument.Parse(UMX.untag literal)
        document.RootElement.Clone()

type RDFSharp.Model.RDFNamespace with
    static member toVocabularyNamespace(rdfNamespace: RDFSharp.Model.RDFNamespace) =
        VocabularyNamespace.PREFIX rdfNamespace.NamespacePrefix rdfNamespace.NamespaceUri.OriginalString

    member this.NamespaceIri = iriref this.NamespaceUri.OriginalString

type VocabularyNamespace with
    static member ofRDFNamespace(rdfNamespace: RDFSharp.Model.RDFNamespace) =
        VocabularyNamespace.PREFIX rdfNamespace.NamespacePrefix rdfNamespace.NamespaceUri.OriginalString

    static member tryFindIri(iri: Iri) =
        let maybeNamespace = 
            match
                RDFSharp.Model.RDFNamespaceRegister.GetByUri(iri.lexicalForm, false)
                |> Option.ofObj
            with
            | Some rdfNamespace -> Some rdfNamespace
            | None ->
                match
                    RDFSharp.Model.RDFNamespaceRegister.GetByUri(iri.lexicalForm, true)
                    |> Option.ofObj
                with
                | Some rdfNamespace -> Some rdfNamespace
                | None -> None
        maybeNamespace |> Option.map VocabularyNamespace.ofRDFNamespace

    static member findIri(iri: Iri) =
        VocabularyNamespace.tryFindIri iri |> Option.get

    static member tryFindPrefix(prefix: string) =
        let maybeNamespace = 

            match RDFSharp.Model.RDFNamespaceRegister.GetByPrefix(prefix, false) |> Option.ofObj with
            | Some rdfNamespace -> Some rdfNamespace
            | None ->
                match RDFSharp.Model.RDFNamespaceRegister.GetByPrefix(prefix, true) |> Option.ofObj with
                | Some rdfNamespace -> Some rdfNamespace
                | None -> None

        maybeNamespace |> Option.map VocabularyNamespace.ofRDFNamespace
    static member findPrefix(prefix: string) =
        VocabularyNamespace.tryFindPrefix prefix |> Option.get

    static member tryAddNamespace(rdfNamespace: RDFSharp.Model.RDFNamespace) =

        RDFSharp.Model.RDFNamespaceRegister.AddNamespace rdfNamespace

        match VocabularyNamespace.tryFindIri rdfNamespace.NamespaceIri with
        | Some registeredNamespace when
            registeredNamespace.namespacePrefix = rdfNamespace.NamespacePrefix
            && registeredNamespace.namespaceIri.lexicalForm = rdfNamespace.NamespaceUri.OriginalString
            ->
            Ok registeredNamespace
        | _ ->
            match
                VocabularyNamespace.tryFindIri rdfNamespace.NamespaceIri,
                VocabularyNamespace.tryFindPrefix rdfNamespace.NamespacePrefix
            with
            | Some iriCollision, _ -> Error iriCollision
            | _, Some prefixCollision -> Error prefixCollision
            | _, _ -> Error (VocabularyNamespace.ofRDFNamespace rdfNamespace)

    static member tryAddPrefix((namespacePrefix: string), (namespaceIri: Iri), (dereferenceIri: Iri)) =
        let rdfNamespace =
            RDFSharp.Model.RDFNamespace(namespacePrefix, namespaceIri.lexicalForm)

        rdfNamespace.SetDereferenceUri(Uri dereferenceIri.lexicalForm)
        |> VocabularyNamespace.tryAddNamespace

    static member tryAddPrefix((namespacePrefix: string), (namespaceIri: Iri)) =
        RDFSharp.Model.RDFNamespace(namespacePrefix, namespaceIri.lexicalForm)
        |> VocabularyNamespace.tryAddNamespace

    static member ensurePrefix((namespacePrefix: string), (namespaceIri: Iri), (dereferenceIri: Iri)) =
        RDFSharp.Model.RDFNamespaceRegister.RemoveByUri namespaceIri.lexicalForm
        RDFSharp.Model.RDFNamespaceRegister.RemoveByPrefix namespacePrefix

        VocabularyNamespace.tryAddPrefix (namespacePrefix, namespaceIri, dereferenceIri)
        |> Result.get

    static member ensurePrefix((namespacePrefix: string), (namespaceIri: Iri)) =
        RDFSharp.Model.RDFNamespaceRegister.RemoveByUri namespaceIri.lexicalForm
        RDFSharp.Model.RDFNamespaceRegister.RemoveByPrefix namespacePrefix

        VocabularyNamespace.tryAddPrefix (namespacePrefix, namespaceIri)
        |> Result.get

    static member ensurePrefix((namespacePrefix: string), (namespaceName: string)) =
        VocabularyNamespace.ensurePrefix (namespacePrefix, iriref namespaceName)


    static member personal(namespacePrefix: string) =
        VocabularyNamespace.ensurePrefix (namespacePrefix, $"https://eristocrates.dev/ontology/{namespacePrefix}/")

type NTriples =
    static member IRIREF(iri: Iri) =

        let result = StringBuilder()

        for rune in iri.lexicalForm.EnumerateRunes() do
            let cp = rune.Value

            if
                cp <= 0x20
                || cp = 0x3C
                || cp = 0x3E
                || cp = 0x22
                || cp = 0x7B
                || cp = 0x7D
                || cp = 0x7C
                || cp = 0x5E
                || cp = 0x60
                || cp = 0x5C
            then

                if cp <= 0xFFFF then
                    result.Append($"\\u{cp:X4}") |> ignore
                else
                    result.Append($"\\U{cp:X8}") |> ignore
            else
                result.Append(rune.ToString()) |> ignore

        $"<{result.ToString()}>"


    static member BLANK_NODE_LABEL(bnode: BNode) =
        match bnode.localIdentifier with
        | Some identifier -> $"_:{identifier}"
        | None -> $"_:{bnode.identity}"
    static member STRING_LITERAL_QUOTE(literal: Literal) =
        let result = StringBuilder()

        result.Append('"') |> ignore
        let lexicalForm = literal.lexicalForm

        for rune in lexicalForm.EnumerateRunes() do
            match rune.Value with
            | 0x22 -> result.Append("\\\"") |> ignore
            | 0x5C -> result.Append("\\\\") |> ignore
            | 0x0A -> result.Append("\\n") |> ignore
            | 0x0D -> result.Append("\\r") |> ignore
            | cp when cp <= 0x1F || cp = 0x7F -> result.Append($"\\u{cp:X4}") |> ignore
            | _ -> result.Append(rune.ToString()) |> ignore

        result.Append('"') |> ignore
        result.ToString()

    static member LANG_DIR(literal: Literal) =
        let languageTag = tryLexicalText literal.language |> Option.get

        match literal.ltr with
        | Some leftToRight ->

            let baseDirection = if leftToRight then "ltr" else "rtl"

            $"@{languageTag}--{baseDirection}"
        | None -> $"@{languageTag}"
    static member literal(literal: Literal) =
        match tryIriText literal.datatype with

        | Some "http://www.w3.org/2001/XMLSchema#string" ->
            NTriples.STRING_LITERAL_QUOTE literal

        | Some "http://www.w3.org/1999/02/22-rdf-syntax-ns#langString"
        | Some "http://www.w3.org/1999/02/22-rdf-syntax-ns#dirLangString" ->

            $"{NTriples.STRING_LITERAL_QUOTE literal}{NTriples.LANG_DIR literal}"

        | _ ->
            $"{NTriples.STRING_LITERAL_QUOTE literal}^^{NTriples.IRIREF(Iri.get literal.datatype)}"

    static member subject(normativeSubject: NormativeSubject) =
        match normativeSubject with
        | IriSubject iri -> NTriples.IRIREF iri
        | BNodeSubject bnode -> NTriples.BLANK_NODE_LABEL bnode

    static member predicate(normativePredicate: NormativePredicate) =
        match normativePredicate with
        | IriPredicate iri -> NTriples.IRIREF iri

    static member object'(basicNormativeObject: BasicNormativeObject) =
        match basicNormativeObject with
        | IriObject iri -> NTriples.IRIREF iri
        | BNodeObject bnode -> NTriples.BLANK_NODE_LABEL bnode
        | LiteralObject literal -> NTriples.literal literal

    static member object_(normativeObject: NormativeObject) =
        match normativeObject with
        | BasicNormativeObject basicNormativeObject -> NTriples.object' basicNormativeObject
        | TripleTermObject tripleTerm -> NTriples.tripleTerm tripleTerm

    static member triple(triple: NormativeTriple) =
        $"{NTriples.subject triple.normativeSubject} {NTriples.predicate triple.normativePredicate} {NTriples.object_ triple.normativeObject} ."

    static member tripleTerm(tripleTerm: TripleTerm) =
        $"<<( {NTriples.subject tripleTerm.triple.normativeSubject} {NTriples.predicate tripleTerm.triple.normativePredicate} {NTriples.object_ tripleTerm.triple.normativeObject} )>>"

    static member ntriplesDoc(triples: HashSet<NormativeTriple>) = triples |> Seq.map NTriples.triple

    static member ntriplesDoc(normativeGraph: NormativeGraph) =
        normativeGraph.normativeTriples |> Seq.map NTriples.triple

and Turtle =
    static member IRIREF(iri: Iri) = NTriples.IRIREF iri

    static member iri(iri: Iri) =
        match iri.vocabularyNamespace with
        | Some vocabularyNamespace when iri.localName.Contains("#") -> $"<{iri.lexicalForm}>"
        | Some vocabularyNamespace when iri.localName.Contains("/") -> $"<{iri.lexicalForm}>"
        | Some vocabularyNamespace when iri.localName.Contains("?") -> $"<{iri.lexicalForm}>"
        | Some vocabularyNamespace -> Turtle.PrefixedName iri
        | _ -> Turtle.IRIREF iri

    static member PrefixedName(iri: Iri) =
        $"{iri.vocabularyNamespace.Value.namespacePrefix}:{iri.localName}"


    static member prefixID(iri: Iri) =
        $"@prefix {iri.vocabularyNamespace.Value.namespacePrefix}: {Turtle.IRIREF iri.vocabularyNamespace.Value.namespaceIri} ."

    static member tryPrefixID(iri: Iri) =
        match iri.vocabularyNamespace with
        | Some vocabularyNamespace -> Some(Turtle.prefixID iri)
        | _ -> None

    static member sparqlPrefix(iri: Iri) =
        $"PREFIX {iri.vocabularyNamespace.Value.namespacePrefix}: {Turtle.IRIREF iri.vocabularyNamespace.Value.namespaceIri} ."

    static member trySparqlPrefix(iri: Iri) =
        match iri.vocabularyNamespace with
        | Some vocabularyNamespace -> Some(Turtle.sparqlPrefix iri)
        | _ -> None

    static member tryBase(iri: Iri) =
        match iri.vocabularyNamespace, iri.localName with
        | Some vocabularyNamespace, localName when localName.Contains("#") ->
            Some $"@base <{vocabularyNamespace.namespaceName}> ."
        | Some vocabularyNamespace, localName when localName.Contains("/") ->
            Some $"@base <{vocabularyNamespace.namespaceName}> ."
        | Some vocabularyNamespace, localName when localName.Contains("?") ->
            Some $"@base <{vocabularyNamespace.namespaceName}> ."
        | _ -> None

    static member trySparqlBase(iri: Iri) =
        match iri.vocabularyNamespace, iri.localName with
        | Some vocabularyNamespace, localName when localName.Contains("#") ->
            Some $"BASE <{vocabularyNamespace.namespaceName}> ."
        | Some vocabularyNamespace, localName when localName.Contains("/") ->
            Some $"BASE <{vocabularyNamespace.namespaceName}> ."
        | Some vocabularyNamespace, localName when localName.Contains("?") ->
            Some $"BASE <{vocabularyNamespace.namespaceName}> ."
        | _ -> None

    static member prefixID(normativeTriple: NormativeTriple) =
        normativeTriple.PrefixedNames
        |> Array.choose Turtle.tryPrefixID
        |> Array.distinct

    static member prefixID(normativeTriples: seq<NormativeTriple>) =
        normativeTriples |> Seq.collect Turtle.prefixID |> Seq.distinct

    static member literal(literal: Literal) =
        match literal with
        | booleanLiteral when
            literal.datatypeIri.lexicalForm = "http://www.w3.org/2001/XMLSchema#boolean"
            ->
            literal.lexicalForm
        | intLiteral when
            literal.datatypeIri.lexicalForm = "http://www.w3.org/2001/XMLSchema#int"
            ->
            literal.lexicalForm
        | decimalLiteral when
            literal.datatypeIri.lexicalForm = "http://www.w3.org/2001/XMLSchema#decimal"
            && literal.lexicalForm.Contains(".")
            ->
            literal.lexicalForm
        | doubleLiteral when
            literal.datatypeIri.lexicalForm = "http://www.w3.org/2001/XMLSchema#double"
            && literal.lexicalForm.Contains(".")
            ->
            literal.lexicalForm
        | stringLiteral when
            literal.datatypeIri.lexicalForm = "http://www.w3.org/2001/XMLSchema#string"
            ->
            NTriples.STRING_LITERAL_QUOTE literal
        | languageString when
            literal.datatypeIri.lexicalForm = "http://www.w3.org/1999/02/22-rdf-syntax-ns#langString"
            ->
            $"{NTriples.STRING_LITERAL_QUOTE literal}{NTriples.LANG_DIR literal}"
        | typedLiteral -> $"{NTriples.STRING_LITERAL_QUOTE literal}^^{Turtle.iri typedLiteral.datatypeIri}"

    static member subject(normativeSubject: NormativeSubject) =
        match normativeSubject with
        | IriSubject iri -> Turtle.iri iri
        | BNodeSubject bnode -> Turtle.BLANK_NODE_LABEL bnode

    static member BLANK_NODE_LABEL(bnode: BNode) = NTriples.BLANK_NODE_LABEL bnode

    static member verb(normativePredicate: NormativePredicate) =
        match normativePredicate with
        | IriPredicate iri when
            iri.lexicalForm = "http://www.w3.org/1999/02/22-rdf-syntax-ns#type"
            ->
            "a"
        | IriPredicate iri -> Turtle.iri iri

    static member object'(basicNormativeObject: BasicNormativeObject) =
        match basicNormativeObject with
        | IriObject iri -> Turtle.iri iri
        | BNodeObject bnode -> Turtle.BLANK_NODE_LABEL bnode
        | LiteralObject literal -> Turtle.literal literal

    static member object'(normativeObject: NormativeObject) =
        match normativeObject with
        | BasicNormativeObject basicNormativeObject -> Turtle.object' basicNormativeObject
        | TripleTermObject tripleTerm -> Turtle.tripleTerm tripleTerm

    static member triple(triple: NormativeTriple) =
        $"{Turtle.subject triple.normativeSubject} {Turtle.verb triple.normativePredicate} {Turtle.object' triple.normativeObject} ."

    static member tripleTerm(tripleTerm: TripleTerm) =
        $"<<( {Turtle.subject tripleTerm.triple.normativeSubject} {Turtle.verb tripleTerm.triple.normativePredicate} {Turtle.object' tripleTerm.triple.normativeObject} )>>"

type RDFSharp.Model.RDFGraph with

    member this.ToTurtle(turtlePath: string) =
        this.ToFileAsync(RDFSharp.Model.RDFModelEnums.RDFFormats.Turtle, turtlePath)
        |> Async.AwaitTask
        |> Async.RunSynchronously

    static member ofNTriples(ntriples: seq<string>) =
        task {
            let path = Path.GetTempFileName()

            try
                use stream =
                    new FileStream(
                        path,
                        FileMode.Open,
                        FileAccess.ReadWrite,
                        FileShare.None,
                        65536,
                        FileOptions.Asynchronous
                    )

                use writer = new StreamWriter(stream, new UTF8Encoding(false), 65536, true)

                for triple in ntriples do
                    do! writer.WriteLineAsync(triple)

                do! writer.FlushAsync()

                stream.Position <- 0L

                return!
                    RDFSharp.Model.RDFGraph.FromStreamAsync(RDFSharp.Model.RDFModelEnums.RDFFormats.NTriples, stream)
            finally
                File.Delete(path)
        }
        |> fun operation -> operation.GetAwaiter().GetResult()
