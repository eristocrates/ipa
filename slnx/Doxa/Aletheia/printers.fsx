#load "repl.fsx"



open Doxa.Aletheia
open Persistence.RocksDB
open Persistence.RocksID

open ResourceDescriptionFramework.Terms
open ResourceDescriptionFramework.Terms.VocabularyNamespace
open Doxa.Aletheia
open Persistence.RocksDB
open Persistence.RocksID

open ResourceDescriptionFramework.Terms
open ResourceDescriptionFramework.Terms.VocabularyNamespace


fsi.AddPrintTransformer<Iri>(fun iri ->
    iri.curie,
    box
        {|
           _0'VocabularyNamespace = iri.vocabularyNamespace
           // AbemptyPath = iri.AbemptyPath
           // AbsolutePath = iri.AbsolutePath
           // Authority = iri.Authority
           // AuthorityID = iri.AuthorityID
           // DomainName = iri.DomainName
           // EmptyPath = iri.EmptyPath
           _8'Fragment = iri.Fragment
           // Host = iri.Host
           // HostID = iri.HostID
           // IPLiteral = iri.IPLiteral
           // IPv4Address = iri.IPv4Address
           // IPv6Address = iri.IPv6Address
           // IPvFuture = iri.IPvFuture
           // LexicalForm = iri.LexicalForm
           _9'LocalPart = iri.LocalPart
           // Origin = iri.Origin
           // Path = iri.Path
           // PathKind = iri.PathKind
           // PathSegmentIDs = iri.PathSegmentIDs
           _6'PathSegments = iri.PathSegments
           // PathValue = iri.PathValue
           _5'Port = iri.Port
           _4'PublicSuffixLabels = iri.PublicSuffixLabels
           // Query = iri.Query
           _7'QueryParameters = iri.QueryParameters
           // RegisteredName = iri.RegisteredName
           // RegisteredNameLabels = iri.RegisteredNameLabels
           _3'RegistrableLabel = iri.RegistrableLabel
           // RegistrableLabelID = iri.RegistrableLabelID
           // RootlessPath = iri.RootlessPath
           _1'Scheme = iri.Scheme
           _2'SubdomainLabels = iri.SubdomainLabels
        // UserInfo = iri.UserInfo
        |})


fsi.AddPrinter<StaticTypedLiteral<_>>(fun typedLiteral ->
    if typedLiteral.datatype.Iri.vocabularyNamespace.IsSome then 
            sprintf
                "\"%s\"^^%s"
                typedLiteral.literal.lexicalForm
                typedLiteral.datatype.Iri.curie
        else 
            sprintf
                "\"%s\"^^<%s>"
                typedLiteral.literal.lexicalForm
                typedLiteral.datatype.Iri.lexicalForm)


fsi.AddPrinter<VocabularyNamespace>(fun vocabNamespace ->
    sprintf "@prefix %s: <%s>" vocabNamespace.namespacePrefix vocabNamespace.namespaceIri.lexicalForm)
