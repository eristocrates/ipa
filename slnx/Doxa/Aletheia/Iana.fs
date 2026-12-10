module Doxa.Aletheia.Internet.Iana

open Doxa.Aletheia.UnitsOfMeasure

open Doxa.Aletheia.Extensions.Text

open Doxa.Aletheia.ResourceDescriptionFramework.Terms
open Doxa.Aletheia.ResourceDescriptionFramework.Terms.VocabularyNamespace



open System
open System.Xml
open System.Xml.Linq

open FSharp.Data
open FolkerKinzel.MimeTypes
open Nager.PublicSuffix
open Nager.PublicSuffix.Models
open Nager.PublicSuffix.RuleParsers
open Nager.PublicSuffix.RuleProviders
open System.Text


type ProtocolClass =
    | Group of int
    | Registry of int

type ProtocolRegistryEntry =
    { group: string
      name: string
      localName: string
      documentation: string
      references: string array
      comment: string }

type Status =
    | Permanent
    | Provisional
    | Historical
    | UnknownStatus of string

    static member ofString(status: string) =
        match status with
        | "Permanent" -> Permanent
        | "Provisional" -> Provisional
        | "Historical" -> Historical
        | unknown -> UnknownStatus unknown

[<RequireQualifiedAccess>]
type XRef =
    | draft of _data: string
    | person of _data: string
    | registry of _data: string
    | rfc of _data: string * _value: string option
    | uri of _data: string * _value: string option
    | unknown of _type: string * _data: string * _value: string option

    static member ofElement(_type: string, _data: string, _value: string option) =
        match _type with
        | "draft" -> XRef.draft _data
        | "person" -> XRef.person _data
        | "registry" -> XRef.registry _data
        | "rfc" -> XRef.rfc (_data, _value)
        | "uri" -> XRef.uri (_data, _value)
        | _ -> XRef.unknown (_type, _data, _value)

type ProtocolScheme =
    { name: string
      date: DateTime option
      updated: DateTime option
      fileTemplate: string option
      description: string option
      status: Status option
      cri: int option
      wellKnown: XRef option
      references: XRef array
      notes: string option }

    static member ByName =
        XmlProvider<UseOriginalNames=true, Sample= @"D:\ftp\org\iana\assignments\uri-schemes\uri-schemes.xml">
            .Load(@"D:\ftp\org\iana\assignments\uri-schemes\uri-schemes.xml")
            .registries
        |> Array.filter (fun registry -> registry.title = "Uniform Resource Identifier (URI) Schemes")
        |> Array.collect (fun schemeRegistry ->

            schemeRegistry.records
            |> Array.distinctBy (fun scheme -> scheme.value.Value.XElement.Value)
            // |> Array.Parallel.filter (fun scheme -> not (scheme.value.Value.XElement.Value.Contains("OBSOLETE")))
            |> Array.map (fun record ->

                let namespaceName = record.XElement.Name.NamespaceName
                let value = record.value.Value.XElement.Value

                let file =
                    match record.file with
                    | Some file -> file.Value
                    | None -> None

                let description =
                    if record.description.Value.Value.Value = value then
                        None
                    else
                        Some record.description.Value.Value.Value

                let wellKnown =
                    match record.``well-known`` with
                    | Some wellKnown ->
                        try
                            Some(XRef.ofElement (wellKnown.xref.``type``, wellKnown.xref.data, None))
                        with _ ->
                            None
                    | _ -> None

                let references =
                    match record.xrefs with
                    | [||] -> [||]
                    | xrefs ->
                        xrefs
                        |> Array.map (fun xref -> XRef.ofElement (xref.``type``, xref.data, xref.Value))

                let notes =
                    match record.notes with
                    | Some notes when not (String.IsNullOrWhiteSpace notes.XElement.Value) ->
                        Some notes.XElement.Value
                    | _ -> None

                { date = record.date
                  updated = record.updated
                  fileTemplate = file
                  name = value
                  description = description
                  status = Status.ofString record.status.Value |> Some
                  cri = Some record.cri.Value
                  wellKnown = wellKnown
                  references = references
                  notes = notes }
                : ProtocolScheme))
        |> Array.map (fun protocolScheme -> protocolScheme.name, protocolScheme)
        |> Map.ofArray

    static member ofString(scheme: string) =
        match ProtocolScheme.ByName.TryFind scheme with
        | Some protocolScheme -> protocolScheme
        | None ->

            { name = scheme
              date = None
              updated = None
              fileTemplate = None
              description = None
              status = None
              cri = None
              wellKnown = None
              references = [||]
              notes = None }

    static member op_Implicit(scheme: string) = ProtocolScheme.ofString scheme
    static member op_Implicit(scheme: ProtocolScheme) = scheme.name

[<RequireQualifiedAccess>]
type TopLevelMediaType =
    /// RFC 2046
    /// Application Media Types
    | application
    /// RFC 2046
    /// Audio Media Types
    | audio
    /// RFC 4735
    /// Example Media Types	no registrations, for examples only
    | example
    /// RFC 8081
    /// Font Media Types
    | font
    /// RFC 9695
    /// Haptics Media Types
    | haptics
    /// RFC 2046
    /// Image Media Types
    | image
    /// RFC 2046
    /// Message Media Types
    | message
    /// RFC 2077
    /// Model Media Types
    | model
    /// RFC 2046
    /// Multipart Media Types
    | multipart
    /// RFC 2046
    /// Text Media Types	requires CRLF for newlines
    | text
    /// RFC 2046
    /// Video Media Types
    | video
    | additional of string

    static member ofMimeType(mime: MimeType) =
        match mime.MediaType with
        | "application" -> application
        | "audio" -> audio
        | "example" -> example
        | "font" -> font
        | "haptics" -> haptics
        | "image" -> image
        | "message" -> message
        | "model" -> model
        | "multipart" -> multipart
        | "text" -> text
        | "video" -> video
        | mediaType -> additional mediaType

    member this.asString =
        match this with
        | TopLevelMediaType.application -> "application"
        | TopLevelMediaType.audio -> "audio"
        | TopLevelMediaType.example -> "example"
        | TopLevelMediaType.font -> "font"
        | TopLevelMediaType.haptics -> "haptics"
        | TopLevelMediaType.image -> "image"
        | TopLevelMediaType.message -> "message"
        | TopLevelMediaType.model -> "model"
        | TopLevelMediaType.multipart -> "multipart"
        | TopLevelMediaType.text -> "text"
        | TopLevelMediaType.video -> "video"
        | TopLevelMediaType.additional mediaType -> mediaType

/// https://www.rfc-editor.org/info/rfc6838/#section-3
[<RequireQualifiedAccess>]
type RegistrationTree =
    /// https://www.rfc-editor.org/info/rfc6838/#section-3.1
    | Standards
    /// https://www.rfc-editor.org/info/rfc6838/#section-3.2
    | Vendor
    /// https://www.rfc-editor.org/info/rfc6838/#section-3.3
    | Personal
    /// https://www.rfc-editor.org/info/rfc6838/#section-3.4
    | Unregistered
    | Additional of string

    static member ofMimeType(mime: MimeType) =
        match mime.SubType.IndexOf(".") with
        | -1 -> Standards
        | dotIndex ->
            match mime.SubType[..dotIndex] with
            | "vnd." -> Vendor
            | "prs." -> Personal
            | "x." -> Unregistered
            | tree -> Additional tree

/// https://www.rfc-editor.org/info/rfc6838/#section-4.2.8
type StructuredSyntaxNameSuffix =
    | NameSuffix of string

    static member tryMimeType(mime: MimeType) =
        match mime.SubType.IndexOf("+") with
        | -1 -> None
        | plusIndex -> Some(NameSuffix mime.SubType[plusIndex + 1 ..])

and InternetMediaType =
    { topLevelMediaType: TopLevelMediaType
      registrationTree: RegistrationTree
      mime: MimeType
      suffix: StructuredSyntaxNameSuffix option
      references: XRef array
      extension: string

    }

    static member ofMimeType(mime: MimeType) =
        { topLevelMediaType = TopLevelMediaType.ofMimeType mime
          registrationTree = RegistrationTree.ofMimeType mime
          mime = mime
          suffix = StructuredSyntaxNameSuffix.tryMimeType mime
          references = [||]
          extension = mime.GetFileTypeExtension false }

    static member ofExtension(extension: string) =
        MimeType.FromFileName extension |> InternetMediaType.ofMimeType

    static member ofContentType(contentType: string) =
        MimeType.Parse contentType |> InternetMediaType.ofMimeType

    static member ofRegistryRecord(contentType: string, references: XRef array) =
        { InternetMediaType.ofContentType contentType with
            references = references }

    member this.contentType = this.mime.ToString()
    member this.dotExtension = "." + this.extension

    member this.tokens =
        let contentType = this.contentType
        let tokens = contentType.delimitedTokens [| '-'; '.'; '+'; '/'; '#' |]

        match contentType[contentType.Length - 1] with
        | terminal when Char.IsLetterOrDigit terminal -> tokens
        | '+' -> Array.append tokens [| "plus" |]
        | terminal -> Array.append tokens [| $"U{int terminal:X4}" |]

    member this.spdx'MediaType = this.contentType ^^ spdx.MediaType

    static member literalValue(literal: string<spdx.Measure.MediaType>) : InternetMediaType =
        UMX.untag literal |> InternetMediaType.ofContentType

    member this.dataIri(base64Data: byte array) =
        Universal.Common.DataUriBuilder().SetBase64(true).SetData(base64Data).SetMediaType(this.contentType).DataUri

    member this.dataIri(stringData: string) =
        Universal.Common.DataUriBuilder().SetBase64(false).SetData(stringData).SetMediaType(this.contentType).DataUri

    member this.dataIri(charset: Encoding) =
        fun (stringData: string) ->
            Universal.Common
                .DataUriBuilder()
                .SetBase64(false)
                .SetData(stringData)
                .SetMediaType(this.contentType)
                .AddParameter("charset", charset.charsetName)
                .DataUri

type Universal.Common.DataUri with
    member this.InternetMediaType =
        InternetMediaType.ofContentType <| this.MediaType.ToString()
