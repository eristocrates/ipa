module Doxa.Aletheia.Metaprogramming

open Doxa.Aletheia.UnitsOfMeasure
open Doxa.Aletheia.Internet.Iana
open Doxa.Aletheia.ResourceDescriptionFramework.Terms
open Doxa.Aletheia.ResourceDescriptionFramework.Terms.VocabularyNamespace
open System
open System.IO
open System.Text
open System.Text.Json
open System.Text.Json.Serialization
open System.Collections


open System
open System.Globalization
open System.Numerics
open System.Text.Json
open System.Xml


open Microsoft.FSharp.Quotations
open System.Reflection
open FSharp.SystemTextJson
open ShapeSifter
open TypeShape
open TypeEquality
open TypeShape.Core
open HCollections
open Nager.PublicSuffix.Models
open FolkerKinzel.MimeTypes
open Microsoft.FSharp.Linq.RuntimeHelpers
open Microsoft.FSharp.Reflection

module FSharpLiteral = FSharp.Literals.Literal

type FSharpRecord<'RecordType> =
    private
    | FSharpRecord of 'RecordType

    member this.value =
        let (FSharpRecord value) = this
        value

    static member Parse(value: 'RecordType) : FSharpRecord<'RecordType> =
        match shapeof<'RecordType> with
        | Shape.FSharpRecord(:? ShapeFSharpRecord<'RecordType>) ->
            FSharpRecord value
        | _ ->
            invalidArg (nameof value) $"{typeof<'RecordType>.FullName} is not an F# record."
    member this.fieldStrings: (string * string) list =

        let value = this.value

        match shapeof<'RecordType> with

        | Shape.FSharpRecord(:? ShapeFSharpRecord<'RecordType> as recordShape) ->

            recordShape.Fields
            |> Array.map (fun field ->

                field.Accept
                    { new IReadOnlyMemberVisitor<'RecordType, string * string> with

                        member _.Visit<'FieldType>(field: ReadOnlyMember<'RecordType, 'FieldType>) =

                            let fieldValue: 'FieldType = field.Get value

                            let fieldString =
                                if
                                    typeof<'FieldType>.IsGenericType
                                    && typeof<'FieldType>.GetGenericTypeDefinition() = typedefof<list<_>>
                                then

                                    fieldValue
                                    |> box
                                    |> unbox<System.Collections.IEnumerable>
                                    |> Seq.cast<obj>
                                    |> Seq.map string
                                    |> String.concat ","

                                else
                                    string fieldValue

                            field.Label, fieldString })
            |> Array.toList

        | _ -> invalidOp $"FSharpRecord<{typeof<'RecordType>.FullName}> contains a non-record value."

    member this.jsonString =
        let jsonSerializerOptions = JsonFSharpOptions.Default().ToJsonSerializerOptions()
        jsonSerializerOptions.NumberHandling <- JsonNumberHandling.AllowNamedFloatingPointLiterals
        jsonSerializerOptions.ReferenceHandler <- ReferenceHandler.Preserve

        JsonSerializer.Serialize(this.value, jsonSerializerOptions)



// -----------------------------------------------------------------------------
// Projected structural values
//
// Projection<'ValueType> distinguishes the structural category.
//
// Each structural category has:
//
//     ProjectedRecord<'RecordType, 'Fields>
//         The actual typed structural representation.
//
//     RecordProjection
//         The non-generic boundary through which an arbitrary
//         ProjectedRecord<'RecordType, 'Fields> can be stored.
//
//     RecordAccessor<'OutputType>
//         The mechanism through which code can access the actual projected
//         record while recovering its hidden generic parameters.
//
// The same arrangement is used for POCOs, tuples, unions, and enumerables.
// -----------------------------------------------------------------------------

type RecordAccessor<'OutputType> =

    abstract Access<'RecordType, 'Fields> : ProjectedRecord<'RecordType, 'Fields> -> 'OutputType

and RecordProjection =

    abstract Access<'OutputType> : RecordAccessor<'OutputType> -> 'OutputType

and ProjectedRecord<'RecordType, 'Fields> =
    { source: 'RecordType
      fieldData: RecordTypeField list
      fieldTypes: TypeList<'Fields>
      fieldValues: 'Fields HList }

    interface RecordProjection with

        member this.Access<'OutputType>(accessor: RecordAccessor<'OutputType>) =

            accessor.Access<'RecordType, 'Fields> this

// -----------------------------------------------------------------------------
// Projected POCOs
// -----------------------------------------------------------------------------

type PocoAccessor<'OutputType> =

    abstract Access<'SourceType> : ProjectedPoco<'SourceType> -> 'OutputType

and PocoProjection =

    abstract Access<'OutputType> : PocoAccessor<'OutputType> -> 'OutputType

and ProjectedPoco<'SourceType> =
    { source: 'SourceType
      members: IShapeReadOnlyMember<'SourceType> array }

    interface PocoProjection with

        member this.Access<'OutputType>(accessor: PocoAccessor<'OutputType>) =

            accessor.Access<'SourceType> this

// -----------------------------------------------------------------------------
// Projected tuples
// -----------------------------------------------------------------------------

type TupleAccessor<'OutputType> =

    abstract Access<'TupleType, 'Fields> : ProjectedTuple<'TupleType, 'Fields> -> 'OutputType

and TupleProjection =

    abstract Access<'OutputType> : TupleAccessor<'OutputType> -> 'OutputType

and ProjectedTuple<'TupleType, 'Fields> =
    { source: 'TupleType
      fieldTypes: TypeList<'Fields>
      fieldValues: 'Fields HList }

    interface TupleProjection with

        member this.Access<'OutputType>(accessor: TupleAccessor<'OutputType>) =

            accessor.Access<'TupleType, 'Fields> this

// -----------------------------------------------------------------------------
// Projected discriminated unions
// -----------------------------------------------------------------------------

type UnionAccessor<'OutputType> =

    abstract Access<'UnionType, 'Cases> : ProjectedUnion<'UnionType, 'Cases> -> 'OutputType

and UnionProjection =

    abstract Access<'OutputType> : UnionAccessor<'OutputType> -> 'OutputType

and ProjectedUnion<'UnionType, 'Cases> =
    { source: 'UnionType
      caseData: UnionTypeField list
      caseTypes: TypeList<'Cases>
      unionValue: 'Cases HUnion }

    interface UnionProjection with

        member this.Access<'OutputType>(accessor: UnionAccessor<'OutputType>) =

            accessor.Access<'UnionType, 'Cases> this

// -----------------------------------------------------------------------------
// Projected homogeneous enumerables
// -----------------------------------------------------------------------------

type EnumerableAccessor<'OutputType> =

    abstract Access<'Enumerable, 'Element when 'Enumerable :> seq<'Element>> :
        ProjectedEnumerable<'Enumerable, 'Element> -> 'OutputType

and EnumerableProjection =

    abstract Access<'OutputType> : EnumerableAccessor<'OutputType> -> 'OutputType

and ProjectedEnumerable<'Enumerable, 'Element when 'Enumerable :> seq<'Element>> =
    { enumerableValue: 'Enumerable }

    interface EnumerableProjection with

        member this.Access<'OutputType>(accessor: EnumerableAccessor<'OutputType>) =

            accessor.Access<'Enumerable, 'Element> this

// -----------------------------------------------------------------------------
// Additional type patterns
// -----------------------------------------------------------------------------

type TType<'ValueType> = ShapeSifter.Patterns.TType<'ValueType>

let tType<'ValueType> = ShapeSifter.Patterns.tType<'ValueType>

module TType = ShapeSifter.Patterns

type ShapeSifter.Patterns.TType<'ValueType> with

    static member TldRule = tType<TldRule>
    static member MimeType = tType<MimeType>
    static member byte = tType<byte>
    static member sbyte = tType<sbyte>
    static member int16 = tType<int16>
    static member uint16 = tType<uint16>
    static member uint32 = tType<uint32>
    static member uint64 = tType<uint64>
    static member single = tType<single>
    static member decimal = tType<decimal>
    static member DateOnly = tType<DateOnly>
    static member DateTimeOffset = tType<DateTimeOffset>
    static member TimeOnly = tType<TimeOnly>
    static member Uri = tType<Uri>
    static member byteArray = tType<byte array>
    static member BigInteger = tType<System.Numerics.BigInteger>
    static member Iri = tType<Iri>
    static member InternetMediaType = tType<InternetMediaType>
    static member FileInfo = tType<FileInfo>

let inline (|TType'Enum|_|) (_: TType<'ValueType>) =

    if typeof<'ValueType>.IsEnum then Some() else None

let inline (|TTeq|_|) (_: 'TargetType TType) (_: 'ValueType TType) : Teq<'ValueType, 'TargetType> option =
    Teq.tryRefl<'ValueType, 'TargetType>


type InternetMediaType with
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

type Literal with

    static member inline autotyped<'ValueType, [<Measure>] 'Datatype>(value: 'ValueType) =
        match tType<'ValueType> with

        | TType.Bool equality -> (Teq.castTo equality value).xsd'boolean.literal

        | TTeq TType.byte equality -> (Teq.castTo equality value).xsd'unsignedByte.literal

        | TTeq TType.sbyte equality -> (Teq.castTo equality value).xsd'byte.literal

        | TTeq TType.int16 equality -> (Teq.castTo equality value).xsd'short.literal

        | TType.Int equality -> (Teq.castTo equality value).xsd'int.literal

        | TType.Int64 equality -> (Teq.castTo equality value).xsd'long.literal

        | TTeq TType.uint16 equality -> (Teq.castTo equality value).xsd'unsignedShort.literal

        | TTeq TType.uint32 equality -> (Teq.castTo equality value).xsd'unsignedInt.literal

        | TTeq TType.uint64 equality -> (Teq.castTo equality value).xsd'unsignedLong.literal


        | TTeq TType.single equality -> (Teq.castTo equality value).xsd'float.literal

        | TType.Float equality -> (Teq.castTo equality value).xsd'double.literal

        | TTeq TType.decimal equality -> (Teq.castTo equality value).xsd'decimal.literal

        | TTeq TType.DateOnly equality -> (Teq.castTo equality value).xsd'date.literal

        | TType.DateTime equality -> (Teq.castTo equality value).xsd'dateTime.literal

        | TTeq TType.DateTimeOffset equality -> (Teq.castTo equality value).xsd'dateTimeStamp.literal


        | TTeq TType.TimeOnly equality -> (Teq.castTo equality value).xsd'time.literal

        | TType.TimeSpan equality -> (Teq.castTo equality value).xsd'duration.literal

        | TTeq TType.BigInteger equality -> (Teq.castTo equality value).xsd'integer.literal

        | TTeq TType.byteArray equality -> Teq.castTo equality value |> Byte.xsd'base64Binary |> _.literal


        | TTeq TType.Uri equality -> (Teq.castTo equality value).xsd'anyURI.literal


        | TTeq TType.Iri equality -> (Teq.castTo equality value).xsd'anyURI.literal


        | TTeq TType.InternetMediaType equality -> (Teq.castTo equality value).spdx'MediaType.literal

        | TType.String equality -> (Teq.castTo equality value) ^^ xsd.string |> _.literal

        | _ -> value.ToString() ^^ xsd.string |> _.literal


// -----------------------------------------------------------------------------
// Projection context
//
// obj is used only for CLR reference identity. It is not used as the stored
// representation of projected values.
// -----------------------------------------------------------------------------

type ProjectionContext =
    { references: (obj * int) list
      nextReferenceId: int }

    static member empty = { references = []; nextReferenceId = 1 }

// -----------------------------------------------------------------------------
// Projection references
// -----------------------------------------------------------------------------

type ProjectionReference =

    | Untracked
    | FirstOccurrence of referenceId: int
    | RepeatedOccurrence of referenceId: int

module ProjectionContext =

    let classify<'ValueType>
        (value: 'ValueType)
        (context: ProjectionContext)
        : ProjectionReference * ProjectionContext =

        if typeof<'ValueType>.IsValueType then

            ProjectionReference.Untracked, context

        else

            let valueObject = box value

            if isNull valueObject then

                ProjectionReference.Untracked, context

            else

                match
                    context.references
                    |> List.tryFind (fun (knownObject, _) -> obj.ReferenceEquals(knownObject, valueObject))
                with

                | Some(_, referenceId) ->

                    ProjectionReference.RepeatedOccurrence referenceId, context

                | None ->

                    let referenceId = context.nextReferenceId

                    ProjectionReference.FirstOccurrence referenceId,
                    { references = (valueObject, referenceId) :: context.references

                      nextReferenceId = referenceId + 1 }

// -----------------------------------------------------------------------------
// Projection
// -----------------------------------------------------------------------------

type Projection<'ValueType> =

    | NullProjection of projectionSource: 'ValueType

    | RecordProjection of RecordProjection

    | PocoProjection of PocoProjection

    | TupleProjection of TupleProjection

    | UnionProjection of UnionProjection

    | EnumerableProjection of EnumerableProjection

    | RuntimeProjection of projectionSource: 'ValueType

    static member projectionSourceType = typeof<'ValueType>

    // -------------------------------------------------------------------------
    // Expression representation
    // -------------------------------------------------------------------------

    static member private namedValue (name: string) (valueExpression: Expr) : Expr =

        Expr.NewTuple [ Expr.Value name; valueExpression ]

    static member private projectedValues(expressions: Expr list) : Expr =

        match expressions with

        | [] -> Expr.Value(())

        | [ expression ] -> expression

        | expressions -> Expr.NewTuple expressions

    static member private referenceExpression(referenceId: int) : Expr =

        Projection<'ValueType>.namedValue "$ref" (Expr.Value referenceId)

    static member private identifiedProjectedValues (referenceId: int option) (expressions: Expr list) : Expr =

        let expressions =

            match referenceId with

            | Some referenceId ->

                Projection<'ValueType>.namedValue "$id" (Expr.Value referenceId) :: expressions

            | None -> expressions

        Projection<'ValueType>.projectedValues expressions

    // -------------------------------------------------------------------------
    // Reference-aware projection
    // -------------------------------------------------------------------------

    static member private projectReference<'SourceType>
        (context: ProjectionContext)
        (projectionSource: 'SourceType)
        (projection: int option -> ProjectionContext -> Expr * ProjectionContext)
        : Expr * ProjectionContext =

        let projectionReference, context =

            ProjectionContext.classify projectionSource context

        match projectionReference with

        | ProjectionReference.RepeatedOccurrence referenceId ->

            Projection<'ValueType>.referenceExpression referenceId, context

        | ProjectionReference.Untracked ->

            projection None context

        | ProjectionReference.FirstOccurrence referenceId ->

            projection (Some referenceId) context

    // -------------------------------------------------------------------------
    // Structural members
    // -------------------------------------------------------------------------

    static member usableMember(memberShape: IShapeReadOnlyMember<'SourceType>) : bool =

        memberShape.IsPublic
        && match memberShape.MemberInfo with

           | :? PropertyInfo as propertyInfo -> propertyInfo.GetIndexParameters().Length = 0

           | _ -> true

    // -------------------------------------------------------------------------
    // Expression projection
    // -------------------------------------------------------------------------

    static member private projectMemberValue
        (context: ProjectionContext)
        (projectionSource: 'SourceType)
        (memberShape: IShapeReadOnlyMember<'SourceType>)
        : Expr * ProjectionContext =

        memberShape.Accept
            { new IReadOnlyMemberVisitor<'SourceType, Expr * ProjectionContext> with

                member _.Visit<'MemberType>(memberShape: ReadOnlyMember<'SourceType, 'MemberType>) =

                    let memberValueResult: Result<'MemberType, exn> =

                        try
                            memberShape.Get projectionSource |> Ok

                        with exception_ ->
                            Error exception_

                    match memberValueResult with

                    | Error _ ->

                        let noneExpression: Expr<'MemberType option> = <@ None @>

                        noneExpression :> Expr, context

                    | Ok memberValue when obj.ReferenceEquals(box memberValue, null) ->

                        let noneExpression: Expr<'MemberType option> = <@ None @>

                        noneExpression :> Expr, context

                    | Ok memberValue ->

                        CodeQuotation<'MemberType>.expressionWithProjectionContext context memberValue }

    static member private projectMember
        (context: ProjectionContext)
        (projectionSource: 'SourceType)
        (memberShape: IShapeReadOnlyMember<'SourceType>)
        : Expr * ProjectionContext =

        let memberExpression, context =

            Projection<'ValueType>.projectMemberValue context projectionSource memberShape

        Projection<'ValueType>.namedValue memberShape.Label memberExpression, context

    static member private projectMembers
        (context: ProjectionContext)
        (referenceId: int option)
        (projectionSource: 'SourceType)
        (members: IShapeReadOnlyMember<'SourceType> array)
        : Expr * ProjectionContext =

        let expressions, context =

            members
            |> Array.filter Projection<'ValueType>.usableMember
            |> Array.fold
                (fun (expressions, context) memberShape ->

                    let memberExpression, context =

                        Projection<'ValueType>.projectMember context projectionSource memberShape

                    memberExpression :: expressions, context)
                ([], context)

        let expression =

            expressions
            |> List.rev
            |> Projection<'ValueType>.identifiedProjectedValues referenceId

        expression, context

    static member private projectTupleElements
        (context: ProjectionContext)
        (referenceId: int option)
        (projectionSource: 'SourceType)
        (elements: IShapeReadOnlyMember<'SourceType> array)
        : Expr * ProjectionContext =

        let expressions, context =

            elements
            |> Array.fold
                (fun (expressions, context) elementShape ->

                    let elementExpression, context =

                        Projection<'ValueType>.projectMemberValue context projectionSource elementShape

                    elementExpression :: expressions, context)
                ([], context)

        let expression =

            expressions
            |> List.rev
            |> Projection<'ValueType>.identifiedProjectedValues referenceId

        expression, context

    // -------------------------------------------------------------------------
    // Named path traversal
    // -------------------------------------------------------------------------

    static member private tryNamedPathExpression<'SourceType>
        (projectionSource: 'SourceType)
        (path: string list)
        : Expr option =

        if obj.ReferenceEquals(box projectionSource, null) then

            match path with

            | [] ->

                let noneExpression: Expr<'SourceType option> = <@ None @>

                noneExpression :> Expr |> Some

            | _ -> None

        else

            match path with

            | [] ->

                projectionSource
                |> CodeQuotation<'SourceType>.lift
                |> CodeQuotation<'SourceType>.lower
                |> Some

            | memberName :: remainingPath ->

                let tryMember (members: IShapeReadOnlyMember<'SourceType> array) =

                    members
                    |> Array.filter Projection<'SourceType>.usableMember
                    |> Array.tryFind (fun memberShape -> memberShape.Label = memberName)
                    |> Option.bind (fun memberShape ->

                        memberShape.Accept
                            { new IReadOnlyMemberVisitor<'SourceType, Expr option> with

                                member _.Visit<'MemberType>(memberShape: ReadOnlyMember<'SourceType, 'MemberType>) =

                                    let memberValueResult: Result<'MemberType, exn> =

                                        try
                                            memberShape.Get projectionSource |> Ok

                                        with exception_ ->
                                            Error exception_

                                    match memberValueResult with

                                    | Error _ ->

                                        match remainingPath with

                                        | [] ->

                                            let noneExpression: Expr<'MemberType option> = <@ None @>

                                            noneExpression :> Expr |> Some

                                        | _ -> None

                                    | Ok memberValue when obj.ReferenceEquals(box memberValue, null) ->

                                        match remainingPath with

                                        | [] ->

                                            let noneExpression: Expr<'MemberType option> = <@ None @>

                                            noneExpression :> Expr |> Some

                                        | _ -> None

                                    | Ok memberValue ->

                                        Projection<'MemberType>.tryNamedPathExpression memberValue remainingPath })

                match shapeof<'SourceType> with

                | Shape.FSharpRecord(:? ShapeFSharpRecord<'SourceType> as recordShape) ->

                    recordShape.Fields
                    |> Array.map (fun field -> field :> IShapeReadOnlyMember<'SourceType>)
                    |> tryMember

                | Shape.Poco(:? ShapePoco<'SourceType> as pocoShape) ->

                    let publicFields: IShapeReadOnlyMember<'SourceType> array =

                        pocoShape.Fields
                        |> Array.map (fun field -> field :> IShapeReadOnlyMember<'SourceType>)

                    let properties: IShapeReadOnlyMember<'SourceType> array =

                        pocoShape.Properties

                    Array.append publicFields properties |> tryMember

                | Shape.Tuple(:? ShapeTuple<'SourceType> as tupleShape) ->

                    tupleShape.Elements
                    |> Array.map (fun element -> element :> IShapeReadOnlyMember<'SourceType>)
                    |> tryMember

                | Shape.FSharpUnion(:? ShapeFSharpUnion<'SourceType> as unionShape) ->

                    let caseIndex = unionShape.GetTag projectionSource

                    let activeCase = unionShape.UnionCases.[caseIndex]

                    if memberName = "$case" then

                        match remainingPath with

                        | [] ->

                            Expr.Value activeCase.CaseInfo.Name |> Some

                        | _ -> None

                    else

                        activeCase.Fields
                        |> Array.map (fun field -> field :> IShapeReadOnlyMember<'SourceType>)
                        |> tryMember

                | _ ->

                    let valueObject = box projectionSource

                    let runtimeType = valueObject.GetType()

                    if runtimeType <> typeof<'SourceType> then

                        TypeShape.FromValue(valueObject).Accept
                            { new ITypeVisitor<Expr option> with

                                member _.Visit<'RuntimeType>() =

                                    let runtimeValue: 'RuntimeType =

                                        valueObject |> unbox<'RuntimeType>

                                    Projection<'RuntimeType>.tryNamedPathExpression runtimeValue path }

                    else
                        None

    // -------------------------------------------------------------------------
    // Expression materialization
    // -------------------------------------------------------------------------

    member internal this.expressionWithContext(context: ProjectionContext) : Expr * ProjectionContext =

        match this with

        | NullProjection _ ->

            let noneExpression: Expr<'ValueType option> = <@ None @>

            noneExpression :> Expr, context

        | RuntimeProjection projectionSource ->

            TypeShape.FromValue(box projectionSource).Accept
                { new ITypeVisitor<Expr * ProjectionContext> with

                    member _.Visit<'RuntimeType>() =

                        let runtimeValue: 'RuntimeType =

                            projectionSource |> box |> unbox<'RuntimeType>

                        CodeQuotation<'RuntimeType>.expressionWithProjectionContext context runtimeValue }

        | RecordProjection recordProjection ->

            recordProjection.Access
                { new RecordAccessor<Expr * ProjectionContext> with

                    member _.Access<'RecordType, 'Fields>(projectedRecord: ProjectedRecord<'RecordType, 'Fields>) =

                        Projection<'ValueType>.projectReference
                            context
                            projectedRecord.source
                            (fun referenceId context ->

                                match shapeof<'RecordType> with

                                | Shape.FSharpRecord(:? ShapeFSharpRecord<'RecordType> as recordShape) ->

                                    recordShape.Fields
                                    |> Array.map (fun field -> field :> IShapeReadOnlyMember<'RecordType>)
                                    |> Projection<'ValueType>.projectMembers context referenceId projectedRecord.source

                                | _ ->

                                    invalidOp $"Projection expected {typeof<'RecordType>.FullName} to be an F# record.") }

        | PocoProjection pocoProjection ->

            pocoProjection.Access
                { new PocoAccessor<Expr * ProjectionContext> with

                    member _.Access<'SourceType>(projectedPoco: ProjectedPoco<'SourceType>) =

                        Projection<'ValueType>.projectReference context projectedPoco.source (fun referenceId context ->

                            projectedPoco.members
                            |> Projection<'ValueType>.projectMembers context referenceId projectedPoco.source) }

        | TupleProjection tupleProjection ->

            tupleProjection.Access
                { new TupleAccessor<Expr * ProjectionContext> with

                    member _.Access<'TupleType, 'Fields>(projectedTuple: ProjectedTuple<'TupleType, 'Fields>) =

                        Projection<'ValueType>.projectReference
                            context
                            projectedTuple.source
                            (fun referenceId context ->

                                match shapeof<'TupleType> with

                                | Shape.Tuple(:? ShapeTuple<'TupleType> as tupleShape) ->

                                    tupleShape.Elements
                                    |> Array.map (fun element -> element :> IShapeReadOnlyMember<'TupleType>)
                                    |> Projection<'ValueType>.projectTupleElements
                                        context
                                        referenceId
                                        projectedTuple.source

                                | _ ->

                                    invalidOp $"Projection expected {typeof<'TupleType>.FullName} to be a tuple.") }

        | UnionProjection unionProjection ->

            unionProjection.Access
                { new UnionAccessor<Expr * ProjectionContext> with

                    member _.Access<'UnionType, 'Cases>(projectedUnion: ProjectedUnion<'UnionType, 'Cases>) =

                        Projection<'ValueType>.projectReference
                            context
                            projectedUnion.source
                            (fun referenceId context ->

                                match shapeof<'UnionType> with

                                | Shape.FSharpUnion(:? ShapeFSharpUnion<'UnionType> as unionShape) ->

                                    let caseIndex = unionShape.GetTag projectedUnion.source

                                    let activeCase = unionShape.UnionCases.[caseIndex]

                                    let caseExpression =

                                        Projection<'ValueType>.namedValue "$case" (Expr.Value activeCase.CaseInfo.Name)

                                    let fieldExpressions, context =

                                        activeCase.Fields
                                        |> Array.map (fun field -> field :> IShapeReadOnlyMember<'UnionType>)
                                        |> Array.filter Projection<'ValueType>.usableMember
                                        |> Array.fold
                                            (fun (expressions, context) fieldShape ->

                                                let fieldExpression, context =

                                                    Projection<'ValueType>.projectMember
                                                        context
                                                        projectedUnion.source
                                                        fieldShape

                                                fieldExpression :: expressions, context)
                                            ([], context)

                                    let expression =

                                        caseExpression :: List.rev fieldExpressions
                                        |> Projection<'ValueType>.identifiedProjectedValues referenceId

                                    expression, context

                                | _ ->

                                    invalidOp $"Projection expected {typeof<'UnionType>.FullName} to be an F# union.") }

        | EnumerableProjection enumerableProjection ->

            enumerableProjection.Access
                { new EnumerableAccessor<Expr * ProjectionContext> with

                    member _.Access<'Enumerable, 'Element when 'Enumerable :> seq<'Element>>
                        (projectedEnumerable: ProjectedEnumerable<'Enumerable, 'Element>)
                        =

                        Projection<'ValueType>.projectReference
                            context
                            projectedEnumerable.enumerableValue
                            (fun referenceId context ->

                                let expressions, context =

                                    projectedEnumerable.enumerableValue
                                    |> Seq.fold
                                        (fun (expressions, context) element ->

                                            let elementExpression, context =

                                                CodeQuotation<'Element>.expressionWithProjectionContext
                                                    context
                                                    element

                                            elementExpression :: expressions, context)
                                        ([], context)

                                let expression =

                                    expressions
                                    |> List.rev
                                    |> Projection<'ValueType>.identifiedProjectedValues referenceId

                                expression, context) }

    member this.projectionExpression: Expr =

        let expression, _ =

            this.expressionWithContext ProjectionContext.empty

        expression

    member this.projectionType = this.projectionExpression.Type

    // -------------------------------------------------------------------------
    // Projection metadata
    // -------------------------------------------------------------------------

    member this.projectionMemberNames: string list =

        match this with

        | NullProjection _ -> []

        | RuntimeProjection projectionSource ->

            TypeShape.FromValue(box projectionSource).Accept
                { new ITypeVisitor<string list> with

                    member _.Visit<'RuntimeType>() =

                        let runtimeValue: 'RuntimeType =

                            projectionSource |> box |> unbox<'RuntimeType>

                        match CodeQuotation<'RuntimeType>.lift runtimeValue with

                        | DirectQuote _ -> []

                        | IndirectQuote projection -> projection.projectionMemberNames }

        | RecordProjection recordProjection ->

            recordProjection.Access
                { new RecordAccessor<string list> with

                    member _.Access<'RecordType, 'Fields>(_projectedRecord: ProjectedRecord<'RecordType, 'Fields>) =

                        match shapeof<'RecordType> with

                        | Shape.FSharpRecord(:? ShapeFSharpRecord<'RecordType> as recordShape) ->

                            recordShape.Fields
                            |> Array.map (fun field -> field :> IShapeReadOnlyMember<'RecordType>)
                            |> Array.filter Projection<'ValueType>.usableMember
                            |> Array.map _.Label
                            |> Array.toList

                        | _ -> [] }

        | PocoProjection pocoProjection ->

            pocoProjection.Access
                { new PocoAccessor<string list> with

                    member _.Access<'SourceType>(projectedPoco: ProjectedPoco<'SourceType>) =

                        projectedPoco.members
                        |> Array.filter Projection<'ValueType>.usableMember
                        |> Array.map _.Label
                        |> Array.toList }

        | TupleProjection _ -> []

        | UnionProjection unionProjection ->

            unionProjection.Access
                { new UnionAccessor<string list> with

                    member _.Access<'UnionType, 'Cases>(projectedUnion: ProjectedUnion<'UnionType, 'Cases>) =

                        match shapeof<'UnionType> with

                        | Shape.FSharpUnion(:? ShapeFSharpUnion<'UnionType> as unionShape) ->

                            let activeCase =

                                unionShape.UnionCases.[unionShape.GetTag projectedUnion.source]

                            "$case"
                            :: (activeCase.Fields
                                |> Array.map (fun field -> field :> IShapeReadOnlyMember<'UnionType>)
                                |> Array.filter Projection<'ValueType>.usableMember
                                |> Array.map _.Label
                                |> Array.toList)

                        | _ -> [] }

        | EnumerableProjection _ -> []

    // -------------------------------------------------------------------------
    // Projection path access
    // -------------------------------------------------------------------------

    member this.tryPathExpression(path: string list) : Expr option =

        match path with

        | [] -> Some this.projectionExpression

        | path ->

            match this with

            | NullProjection projectionSource ->

                Projection<'ValueType>.tryNamedPathExpression projectionSource path

            | RuntimeProjection projectionSource ->

                Projection<'ValueType>.tryNamedPathExpression projectionSource path

            | RecordProjection recordProjection ->

                recordProjection.Access
                    { new RecordAccessor<Expr option> with

                        member _.Access<'RecordType, 'Fields>(projectedRecord: ProjectedRecord<'RecordType, 'Fields>) =

                            Projection<'RecordType>.tryNamedPathExpression projectedRecord.source path }

            | PocoProjection pocoProjection ->

                pocoProjection.Access
                    { new PocoAccessor<Expr option> with

                        member _.Access<'SourceType>(projectedPoco: ProjectedPoco<'SourceType>) =

                            Projection<'SourceType>.tryNamedPathExpression projectedPoco.source path }

            | TupleProjection tupleProjection ->

                tupleProjection.Access
                    { new TupleAccessor<Expr option> with

                        member _.Access<'TupleType, 'Fields>(projectedTuple: ProjectedTuple<'TupleType, 'Fields>) =

                            Projection<'TupleType>.tryNamedPathExpression projectedTuple.source path }

            | UnionProjection unionProjection ->

                unionProjection.Access
                    { new UnionAccessor<Expr option> with

                        member _.Access<'UnionType, 'Cases>(projectedUnion: ProjectedUnion<'UnionType, 'Cases>) =

                            Projection<'UnionType>.tryNamedPathExpression projectedUnion.source path }

            | EnumerableProjection _ -> None

    member this.tryMemberExpression(memberName: string) : Expr option =

        this.tryPathExpression [ memberName ]

    member this.tryPathValueObject(path: string list) : obj option =

        this.tryPathExpression path
        |> Option.bind (fun expression ->

            expression |> LeafExpressionConverter.EvaluateQuotation |> Option.ofObj)

    member this.tryMemberValueObject(memberName: string) : obj option =

        this.tryPathValueObject [ memberName ]

    // -------------------------------------------------------------------------
    // Projection construction
    //
    // The structural representation is created here. There is no later
    // SemiStatic materialization pass.
    // -------------------------------------------------------------------------

    static member ofValue(projectionSource: 'ValueType) : Projection<'ValueType> =

        let valueObject = box projectionSource

        if isNull valueObject then

            NullProjection projectionSource

        else

            match tType<'ValueType> with

            | TType.Record record ->

                { new RecordConvEvaluator<'ValueType, Projection<'ValueType>> with

                    member _.Eval<'RecordFields>
                        (fieldData: RecordTypeField list)
                        (fieldTypes: TypeList<'RecordFields>)
                        (conversion: Conv<'ValueType, 'RecordFields HList>)
                        =

                        let fieldValues: 'RecordFields HList = conversion.To projectionSource

                        let projectedRecord: RecordProjection =

                            ({ source = projectionSource
                               fieldData = fieldData
                               fieldTypes = fieldTypes
                               fieldValues = fieldValues }
                            : ProjectedRecord<'ValueType, 'RecordFields>)
                            :> RecordProjection

                        RecordProjection projectedRecord }
                |> record.Apply

            | TType.Tuple tuple ->

                { new TupleConvEvaluator<'ValueType, Projection<'ValueType>> with

                    member _.Eval<'TupleFields>
                        (fieldTypes: TypeList<'TupleFields>)
                        (conversion: Conv<'ValueType, 'TupleFields HList>)
                        =

                        let fieldValues: 'TupleFields HList = conversion.To projectionSource

                        let projectedTuple: TupleProjection =

                            ({ source = projectionSource
                               fieldTypes = fieldTypes
                               fieldValues = fieldValues }
                            : ProjectedTuple<'ValueType, 'TupleFields>)
                            :> TupleProjection

                        TupleProjection projectedTuple }
                |> tuple.Apply

            | TType.Union union ->

                { new UnionConvEvaluator<'ValueType, Projection<'ValueType>> with

                    member _.Eval<'Cases>
                        (caseData: UnionTypeField list)
                        (caseTypes: TypeList<'Cases>)
                        (conversion: Conv<'ValueType, 'Cases HUnion>)
                        =

                        let unionValue: 'Cases HUnion = conversion.To projectionSource

                        let projectedUnion: UnionProjection =

                            ({ source = projectionSource
                               caseData = caseData
                               caseTypes = caseTypes
                               unionValue = unionValue }
                            : ProjectedUnion<'ValueType, 'Cases>)
                            :> UnionProjection

                        UnionProjection projectedUnion }
                |> union.Apply

            | _ ->

                match shapeof<'ValueType> with

                | Shape.Poco(:? ShapePoco<'ValueType> as pocoShape) ->

                    let publicFields: IShapeReadOnlyMember<'ValueType> array =

                        pocoShape.Fields
                        |> Array.map (fun field -> field :> IShapeReadOnlyMember<'ValueType>)

                    let properties: IShapeReadOnlyMember<'ValueType> array =

                        pocoShape.Properties

                    let members =

                        Array.append publicFields properties
                        |> Array.filter Projection<'ValueType>.usableMember

                    let projectedPoco: PocoProjection =

                        ({ source = projectionSource
                           members = members }
                        : ProjectedPoco<'ValueType>)
                        :> PocoProjection

                    PocoProjection projectedPoco

                | Shape.Enumerable enumerableShape ->

                    enumerableShape.Accept
                        { new IEnumerableVisitor<Projection<'ValueType>> with

                            member _.Visit<'Enumerable, 'Element when 'Enumerable :> seq<'Element>>() =

                                let enumerableValue: 'Enumerable =

                                    projectionSource |> box |> unbox<'Enumerable>

                                let projectedEnumerable: EnumerableProjection =

                                    ({ enumerableValue = enumerableValue }: ProjectedEnumerable<'Enumerable, 'Element>)
                                    :> EnumerableProjection

                                EnumerableProjection projectedEnumerable }

                | shape ->

                    let runtimeType = valueObject.GetType()

                    if runtimeType <> typeof<'ValueType> then

                        RuntimeProjection projectionSource

                    else

                        invalidOp $"Projection does not yet support {shape.Type.FullName}"

    member this.tryAccessor<'OutputType>(recordAccessor: RecordAccessor<'OutputType>) : 'OutputType option =
        match this with
        | RecordProjection projection -> Some(projection.Access recordAccessor)
        | _ -> None

    member this.tryAccessor<'OutputType>(pocoAccessor: PocoAccessor<'OutputType>) : 'OutputType option =
        match this with
        | PocoProjection projection -> Some(projection.Access pocoAccessor)
        | _ -> None

    member this.tryAccessor<'OutputType>(tupleAccessor: TupleAccessor<'OutputType>) : 'OutputType option =
        match this with
        | TupleProjection projection -> Some(projection.Access tupleAccessor)
        | _ -> None

    member this.tryAccessor<'OutputType>(unionAccessor: UnionAccessor<'OutputType>) : 'OutputType option =
        match this with
        | UnionProjection projection -> Some(projection.Access unionAccessor)
        | _ -> None

    member this.tryAccessor<'OutputType>(enumerableAccessor: EnumerableAccessor<'OutputType>) : 'OutputType option =
        match this with
        | EnumerableProjection projection -> Some(projection.Access enumerableAccessor)
        | _ -> None
// -----------------------------------------------------------------------------
// CodeQuotation
// -----------------------------------------------------------------------------

and CodeQuotation<'ValueType> =

    | DirectQuote of Expr<'ValueType>

    | IndirectQuote of Projection<'ValueType>

    member this.fsharpTypeName = FSharpLiteral.stringifyType<'ValueType>

    static member lift(value: 'ValueType) : CodeQuotation<'ValueType> =

        CodeQuotation<'ValueType>.ofValue value

    static member lower(quote: CodeQuotation<'ValueType>) : Expr =

        match quote with

        | DirectQuote expression -> expression :> Expr

        | IndirectQuote projection -> projection.projectionExpression

    static member expression(value: 'ValueType) : Expr =

        value |> CodeQuotation<'ValueType>.lift |> CodeQuotation<'ValueType>.lower

    static member internal expressionWithProjectionContext
        (context: ProjectionContext)
        (value: 'ValueType)
        : Expr * ProjectionContext =

        if obj.ReferenceEquals(box value, null) then

            let noneExpression: Expr<'ValueType option> = <@ None @>

            noneExpression :> Expr, context

        else

            match CodeQuotation<'ValueType>.tryDirect value with

            | Some expression ->

                expression :> Expr, context

            | None ->

                let projection = Projection<'ValueType>.ofValue value

                projection.expressionWithContext context

    static member inline tryValue(quote: CodeQuotation<'ValueType>) : 'ValueType option =

        match quote with

        | DirectQuote expression ->

            let value =

                LeafExpressionConverter.EvaluateQuotation(expression) :?> 'ValueType

            if obj.ReferenceEquals(box value, null) then
                None
            else
                Some value

        | IndirectQuote _ -> None

    static member tryProject(quote: CodeQuotation<'ValueType>) : Projection<'ValueType> option =

        match quote with

        | DirectQuote _ -> None

        | IndirectQuote projection -> Some projection

    static member project(quote: CodeQuotation<'ValueType>) : Projection<'ValueType> =

        match quote with

        | DirectQuote _ ->

            invalidOp
                $"CodeQuotation<{typeof<'ValueType>.FullName}> is direct and therefore has no structural projection."

        | IndirectQuote projection -> projection

    member this.lowered = CodeQuotation.lower this

    member this.tryEvaluate = CodeQuotation.tryValue this

    member this.tryProjected = CodeQuotation.tryProject this

    member this.projected = CodeQuotation.project this

    // -------------------------------------------------------------------------
    // Generic option traversal
    // -------------------------------------------------------------------------

    static member private traverse<'Input, 'Output>
        (values: seq<'Input>)
        (mapping: 'Input -> 'Output option)
        : 'Output list option =

        values
        |> Seq.fold
            (fun state value ->

                match state with

                | None -> None

                | Some results ->

                    match mapping value with

                    | Some result ->

                        Some(result :: results)

                    | None -> None)
            (Some [])
        |> Option.map List.rev

    // -------------------------------------------------------------------------
    // Homogeneous structural values
    // -------------------------------------------------------------------------

    static member private ofHomogeneousElements<'Element>(elements: seq<'Element>) : Expr<'Element array> option =

        CodeQuotation<'ValueType>.traverse elements (fun element ->

            CodeQuotation<'Element>.tryDirect element
            |> Option.map (fun expression -> expression :> Expr))
        |> Option.map (fun elementExpressions ->

            Expr.NewArray(typeof<'Element>, elementExpressions) |> Expr.Cast<'Element array>)

    // -------------------------------------------------------------------------
    // HList
    // -------------------------------------------------------------------------

    static member private ofHeterogenousList<'Fields>(fieldValues: 'Fields HList) : Expr list option =

        let folder =

            { new HListFolder<Expr list option> with

                member _.Folder<'FieldType> (expressions: Expr list option) (fieldValue: 'FieldType) =

                    match expressions with

                    | None -> None

                    | Some expressions ->

                        match CodeQuotation<'FieldType>.tryDirect fieldValue with

                        | Some fieldExpression ->

                            Some((fieldExpression :> Expr) :: expressions)

                        | None -> None }

        fieldValues |> HList.fold folder (Some []) |> Option.map List.rev

    // -------------------------------------------------------------------------
    // Union case arguments
    // -------------------------------------------------------------------------

    static member private unionCaseArguments<'Payload>
        (caseInfo: UnionCaseInfo)
        (payload: 'Payload)
        : Expr list option =

        let fields = caseInfo.GetFields()

        match fields.Length with

        | 0 -> Some []

        | 1 ->

            CodeQuotation<'Payload>.tryDirect payload
            |> Option.map (fun expression -> [ expression :> Expr ])

        | _ ->

            match tType<'Payload> with

            | TType.Tuple tuple ->

                { new TupleConvEvaluator<'Payload, Expr list option> with

                    member _.Eval<'UnionCaseFields>
                        (_fieldTypes: TypeList<'UnionCaseFields>)
                        (conversion: Conv<'Payload, 'UnionCaseFields HList>)
                        =

                        let fieldValues: 'UnionCaseFields HList = conversion.To payload

                        CodeQuotation<'Payload>.ofHeterogenousList fieldValues }
                |> tuple.Apply

            | _ ->

                invalidOp $"Expected the payload of union case {caseInfo.Name} to be a tuple."

    // -------------------------------------------------------------------------
    // HUnion
    // -------------------------------------------------------------------------

    static member private ofHeterogenousUnion<'Cases>
        (caseIndex: int)
        (caseData: UnionTypeField list)
        (unionValue: 'Cases HUnion)
        : Expr option =

        match unionValue |> HUnion.toTypeList |> TypeList.split with

        | Choice1Of2 _ ->

            invalidOp "A discriminated union cannot have zero cases."

        | Choice2Of2 cons ->

            { new TypeListConsEvaluator<'Cases, Expr option> with

                member _.Eval<'Payload, 'Tail>
                    (_tailTypes: 'Tail TypeList)
                    (typeEquality: Teq<'Cases, 'Payload -> 'Tail>)
                    =

                    let expandedUnion: ('Payload -> 'Tail) HUnion =

                        unionValue |> Teq.castTo (HUnion.cong typeEquality)

                    match HUnion.split expandedUnion with

                    | Choice1Of2 payload ->

                        let caseInfo =

                            caseData |> List.item caseIndex |> (fun case -> case.RawCase)

                        CodeQuotation<'ValueType>.unionCaseArguments caseInfo payload
                        |> Option.map (fun arguments ->

                            Expr.NewUnionCase(caseInfo, arguments))

                    | Choice2Of2 tail ->

                        CodeQuotation<'ValueType>.ofHeterogenousUnion (caseIndex + 1) caseData tail }
            |> cons.Apply

    // -------------------------------------------------------------------------
    // Direct quotation
    //
    // This remains the same logic you already had.
    // ------------------------------------------------------------------Teq TType.MimeType typeEquality ->
                let typeValue: MimeType =

                    value |> Teq.castTo typeEquality

                match CodeQuotation<string>.tryDirect (typeValue.ToString()) with

                | Some stringExpression ->

                    <@ MimeType.Parse %stringExpression @> :> Expr |> Some

                | None -> None

            | TType.Teq TType.TldRule typeEquality ->

                let typeValue: TldRule =

                    value |> Teq.castTo typeEquality

                let valueString =

                    match typeValue.Type with

                    | TldRuleType.WildcardException -> "!" + typeValue.Name

                    | _ -> typeValue.Name

                match
                    CodeQuotation<string>.tryDirect valueString,
                    CodeQuotation<TldRuleDivision>.tryDirect typeValue.Division
                with

                | Some ruleDataExpression, Some divisionExpression ->

                    <@ TldRule(%ruleDataExpression, %divisionExpression) @> :> Expr |> Some

                | _ -> None

            | TType'Enum ->

                Expr.Value(box value, typeof<'ValueType>) |> Some

            | TTeq TType.byte typeEquality -> value |> Teq.castTo typeEquality |> Expr.Value |> Some
            | TTeq TType.byte typeEquality -> value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TTeq TType.sbyte typeEquality -> value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TTeq TType.int16 typeEquality -> value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TTeq TType.uint16 typeEquality -> value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TTeq TType.uint32 typeEquality -> value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TTeq TType.uint64 typeEquality -> value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TTeq TType.single typeEquality -> value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TTeq TType.decimal typeEquality -> value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TTeq TType.DateOnly typeEquality -> value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TTeq TType.DateTimeOffset typeEquality -> value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TTeq TType.TimeOnly typeEquality -> value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TType.Bool typeEquality -> value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TType.Int typeEquality ->

                value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TType.Int64 typeEquality ->

                value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TType.Float typeEquality ->

                value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TType.String typeEquality -> value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TType.Unit typeEquality ->

                value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TType.DateTime typeEquality ->

                value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TType.TimeSpan typeEquality ->

                value |> Teq.castTo typeEquality |> Expr.Value |> Some

            | TType.Array array ->

                { new ArrayTeqEvaluator<'ValueType, Expr option> with

                    member _.Eval<'Element>(typeEquality: Teq<'ValueType, 'Element array>) =

                        let arrayValue: 'Element array =

                            value |> Teq.castTo typeEquality

                        CodeQuotation<'ValueType>.ofHomogeneousElements arrayValue
                        |> Option.map (fun expression -> expression :> Expr) }
                |> array.Apply

            | TType.Seq sequence ->

                { new SeqTeqEvaluator<'ValueType, Expr option> with

                    member _.Eval<'Element>(typeEquality: Teq<'ValueType, 'Element seq>) =

                        let sequenceValue: 'Element seq =

                            value |> Teq.castTo typeEquality

                        CodeQuotation<'ValueType>.ofHomogeneousElements sequenceValue
                        |> Option.map (fun arrayExpression ->

                            Expr.Coerce(arrayExpression, typeof<'Element seq>)) }
                |> sequence.Apply

            | TType.ResizeArray resizeArray ->

                { new ResizeArrayTeqEvaluator<'ValueType, Expr option> with

                    member _.Eval<'Element>(typeEquality: Teq<'ValueType, 'Element ResizeArray>) =

                        let resizeArrayValue: 'Element ResizeArray =

                            value |> Teq.castTo typeEquality

                        CodeQuotation<'ValueType>.ofHomogeneousElements resizeArrayValue
                        |> Option.map (fun arrayExpression ->

                            let sequenceExpression: Expr =

                                Expr.Coerce(arrayExpression, typeof<'Element seq>)

                            let constructor =

                                typeof<ResizeArray<'Element>>.GetConstructor([| typeof<'Element seq> |])

                            Expr.NewObject(constructor, [ sequenceExpression ])) }
                |> resizeArray.Apply

            | TType.Set set ->

                { new SetTeqEvaluator<'ValueType, Expr option> with

                    member _.Eval<'Element when 'Element: comparison>(typeEquality: Teq<'ValueType, 'Element Set>) =

                        let setValue: 'Element Set =

                            value |> Teq.castTo typeEquality

                        CodeQuotation<'ValueType>.ofHomogeneousElements setValue
                        |> Option.map (fun arrayExpression ->

                            let sequenceExpression: Expr =

                                Expr.Coerce(arrayExpression, typeof<'Element seq>)

                            let constructor =

                                typeof<Set<'Element>>.GetConstructor([| typeof<'Element seq> |])

                            Expr.NewObject(constructor, [ sequenceExpression ])) }
                |> set.Apply

            | TType.Map map ->

                { new MapTeqEvaluator<'ValueType, Expr option> with

                    member _.Eval<'Key, 'Value when 'Key: comparison>
                        (typeEquality: Teq<'ValueType, Map<'Key, 'Value>>)
                        =

                        let mapValue: Map<'Key, 'Value> =

                            value |> Teq.castTo typeEquality

                        let pairExpressions =

                            CodeQuotation<'ValueType>.traverse mapValue (fun pair ->

                                match
                                    CodeQuotation<'Key>.tryDirect pair.Key, CodeQuotation<'Value>.tryDirect pair.Value
                                with

                                | Some keyExpression, Some valueExpression ->

                                    Expr.NewTuple([ keyExpression :> Expr; valueExpression :> Expr ]) |> Some

                                | _ -> None)

                        pairExpressions
                        |> Option.map (fun pairExpressions ->

                            let pairType = typeof<'Key * 'Value>

                            let arrayExpression =

                                Expr.NewArray(pairType, pairExpressions)

                            let sequenceExpression =

                                Expr.Coerce(arrayExpression, typeof<seq<'Key * 'Value>>)

                            let constructor =

                                typeof<Map<'Key, 'Value>>.GetConstructor([| typeof<seq<'Key * 'Value>> |])

                            Expr.NewObject(constructor, [ sequenceExpression ])) }
                |> map.Apply

            | TType.Dictionary dictionary ->

                { new DictionaryTeqEvaluator<'ValueType, Expr option> with

                    member _.Eval<'Key, 'Value>(typeEquality: Teq<'ValueType, Generic.Dictionary<'Key, 'Value>>) =

                        let dictionaryValue: Generic.Dictionary<'Key, 'Value> =

                            value |> Teq.castTo typeEquality

                        if
                            not (obj.ReferenceEquals(dictionaryValue.Comparer, Generic.EqualityComparer<'Key>.Default))
                        then

                            invalidOp
                                $"CodeQuotation of Dictionary<{typeof<'Key>.FullName}, {typeof<'Value>.FullName}> with a custom comparer is not yet supported."

                        let keyValuePairConstructor =

                            typeof<Generic.KeyValuePair<'Key, 'Value>>
                                .GetConstructor([| typeof<'Key>; typeof<'Value> |])

                        let pairExpressions =

                            CodeQuotation<'ValueType>.traverse dictionaryValue (fun pair ->

                                match
                                    CodeQuotation<'Key>.tryDirect pair.Key, CodeQuotation<'Value>.tryDirect pair.Value
                                with

                                | Some keyExpression, Some valueExpression ->

                                    Expr.NewObject(
                                        keyValuePairConstructor,
                                        [ keyExpression :> Expr; valueExpression :> Expr ]
                                    )
                                    |> Some

                                | _ -> None)

                        pairExpressions
                        |> Option.map (fun pairExpressions ->

                            let pairType = typeof<Generic.KeyValuePair<'Key, 'Value>>

                            let arrayExpression =

                                Expr.NewArray(pairType, pairExpressions)

                            let sequenceType = typeof<seq<Generic.KeyValuePair<'Key, 'Value>>>

                            let sequenceExpression =

                                Expr.Coerce(arrayExpression, sequenceType)

                            let constructor =

                                typeof<Generic.Dictionary<'Key, 'Value>>.GetConstructor([| sequenceType |])

                            Expr.NewObject(constructor, [ sequenceExpression ])) }
                |> dictionary.Apply

            | TType.Tuple tuple ->

                { new TupleConvEvaluator<'ValueType, Expr option> with

                    member _.Eval<'TupleFields>
                        (_fieldTypes: TypeList<'TupleFields>)
                        (conversion: Conv<'ValueType, 'TupleFields HList>)
                        =

                        let fieldValues: 'TupleFields HList = conversion.To value

                        CodeQuotation<'ValueType>.ofHeterogenousList fieldValues
                        |> Option.map Expr.NewTuple }
                |> tuple.Apply

            | TType.Record record ->

                { new RecordConvEvaluator<'ValueType, Expr option> with

                    member _.Eval<'RecordFields>
                        (_fieldData: RecordTypeField list)
                        (_fieldTypes: TypeList<'RecordFields>)
                        (conversion: Conv<'ValueType, 'RecordFields HList>)
                        =

                        let fieldValues: 'RecordFields HList = conversion.To value

                        CodeQuotation<'ValueType>.ofHeterogenousList fieldValues
                        |> Option.map (fun fieldExpressions ->

                            Expr.NewRecord(typeof<'ValueType>, fieldExpressions)) }
                |> record.Apply

            | TType.Union union ->

                { new UnionConvEvaluator<'ValueType, Expr option> with

                    member _.Eval<'Cases>
                        (caseData: UnionTypeField list)
                        (_caseTypes: TypeList<'Cases>)
                        (conversion: Conv<'ValueType, 'Cases HUnion>)
                        =

                        let unionValue: 'Cases HUnion = conversion.To value

                        CodeQuotation<'ValueType>.ofHeterogenousUnion 0 caseData unionValue }
                |> union.Apply

            | _ -> None

        expression |> Option.map (fun expression -> Expr.Cast<'ValueType> expression)

    // -------------------------------------------------------------------------
    // Public quotation operation
    // -------------------------------------------------------------------------

    static member ofValue(value: 'ValueType) : CodeQuotation<'ValueType> =

        match CodeQuotation<'ValueType>.tryDirect value with

        | Some expression ->

            DirectQuote expression

        | None ->

            value |> Projection<'ValueType>.ofValue |> IndirectQuote

type Type with

    member this.fsharpName = FSharpLiteral.stringifyTypeDynamic this

type TypeShape<'StaticType> with

    member this.staticType = this.Type

    member this.runtimeShape(value: 'StaticType) =

        TypeShape.FromValue(box value)

    member this.runtimeType(value: 'StaticType) =

        this.runtimeShape(value).Type
