#load @"D:\https\com\github\eristocrates\ipa\slnx\Doxa\Aletheia\repl.fsx"

open Doxa.Aletheia
open Persistence.RocksDB
open Persistence.RocksID
open Extensions.Task
open Extensions.Text
open ResourceDescriptionFramework.Terms
open ResourceDescriptionFramework.Terms.VocabularyNamespace


open System
open System.Reflection
open FSharp.Quotations
open FSharp.Reflection
open System
open System.Collections
open System.IO
open System.Linq
open System.Reflection
open System.Runtime
open System.Runtime.CompilerServices
open System.Runtime.InteropServices
open System.Text
open System.Threading
open Microsoft.FSharp.Quotations

open System.Threading.Tasks
open System.ComponentModel
open System.ComponentModel.Design.Serialization
open System.Xml


open ShapeSifter
open TypeShape
open TypeEquality
open TypeShape.Core
open CaseConverter
open Fabulous
open Fantomas
open Fantomas.Core
open FSharp
open FSharp.Compiler.CodeAnalysis
open FSharp.Compiler.Symbols
open FSharp.Compiler.Syntax
open FSharp.Compiler.SyntaxTrivia
open FSharp.Compiler.Xml
open FSharp.Formatting.CodeFormat
open FSharp.Formatting.Literate
open FSharp.Formatting.Literate.Evaluation
open FSharp.Formatting.Markdown
open FSharp.ViewEngine
open Humanizer
open Ionide.ProjInfo
open LitXml
open Markdig.Helpers
open Markdig.Parsers
open Markdig.Renderers.Normalize
open Markdig.Syntax
open Markdig.Syntax.Inlines
open Mono.Reflection
open Spectre.Console
open VDS.RDF
open VDS.RDF.Nodes
open VDS.RDF.Parsing
open VDS.RDF.Parsing.Handlers
open FSharp.HashCollections
open Blake3
open Microsoft.FSharp.Quotations

module FSharpLiteral = FSharp.Literals.Literal
module TType = ShapeSifter.Patterns

module Provided = 

    type Code = Expr list -> Expr

    type Assembly =
        { assemblyName: AssemblyName
          assemblyFileName: string }

    type Parameter =
        { parameterName: string
          parameterType: Type
          // isOut: bool
          // optionalValue: obj 
        }

    type Constructor =
        | ErasedConstructor of ErasedConstructor 
        | GenerativeConstructor  of GenerativeConstructor 
    and ErasedConstructor =
        {
            parameters: Parameter list
            invokeCode: Expr list -> Expr
        }
    and GenerativeConstructor =
        {
            parameters: Parameter list
            invokeCode: Expr list -> Expr

            baseConstructorCall:
                (Expr list ->
                    System.Reflection.ConstructorInfo * Expr list) option

            isImplicitConstructor: bool
        }
    type Event =
        { eventName: string
          eventHandlerType: Type
          adderCode: Code
          removerCode: Code
          isStatic: bool }

    type Field =
        { fieldName: string
          fieldType: Type
          literalValue: obj }


    type Method =
        { methodName: string
          parameters: Parameter list
          returnType: Type
          invokeCode: Expr list -> Expr
          isStatic: bool }

    type Property =
        { propertyName: string
          propertyType: Type
          getterCode: Expr list -> Expr
          isStatic: bool
          indexParameters: Parameter list }

    type TypeDefinitionParameter<'ValueType> =
        { parameterName: string
          parameterType: Type
          parameterDefaultValue: 'ValueType }

    type TypeDefinition =
        | ErasedTypeDefinition of ErasedType
        // | GenerativeTypeDefinition of GenerativeType
        member this.namespaceName = 
            match this with 
            | ErasedTypeDefinition erasedType -> erasedType.namespaceName
        member this.className = 
            match this with 
            | ErasedTypeDefinition erasedType -> erasedType.className
        member this.baseType = 
            match this with 
            | ErasedTypeDefinition erasedType -> erasedType.baseType
        member this.hideObjectMethods = 
            match this with 
            | ErasedTypeDefinition erasedType -> erasedType.hideObjectMethods
        member this.nonNullable = 
            match this with 
            | ErasedTypeDefinition erasedType -> erasedType.nonNullable
        member this.isSealed = 
            match this with 
            | ErasedTypeDefinition erasedType -> erasedType.isSealed
        member this.isInterface = 
            match this with 
            | ErasedTypeDefinition erasedType -> erasedType.isInterface
        member this.isAbstract = 
            match this with 
            | ErasedTypeDefinition erasedType -> erasedType.isAbstract
        member this.isStruct = 
            match this with 
            | ErasedTypeDefinition erasedType -> erasedType.isStruct
        member this.constructor = 
            match this with 
            | ErasedTypeDefinition erasedType -> erasedType.constructor
        member this.constructorParameters = 
            match this with 
            | ErasedTypeDefinition erasedType -> erasedType.constructorParameters
        member this.fields = 
            match this with 
            | ErasedTypeDefinition erasedType -> erasedType.fields
        member this.properties = 
            match this with 
            | ErasedTypeDefinition erasedType -> erasedType.properties
        member this.methods = 
            match this with 
            | ErasedTypeDefinition erasedType -> erasedType.methods
        member this.events = 
            match this with 
            | ErasedTypeDefinition erasedType -> erasedType.events
        member this.interfaces = 
            match this with 
            | ErasedTypeDefinition erasedType -> erasedType.interfaces


    and ErasedType =
        {
            namespaceName: string
            className: string
            baseType: System.Type

            hideObjectMethods: bool
            nonNullable: bool
            isSealed: bool
            isInterface: bool
            isAbstract: bool
            isStruct: bool

            constructor: ErasedConstructor option
            fields: Field list
            constructorParameters: Property list
            properties: Property list
            methods: Method list
            events: Event list
            interfaces: System.Type list
        }
(*
    and GenerativeType =
        {
            namespaceName: string
            className: string
            baseType: System.Type option

            hideObjectMethods: bool
            nonNullable: bool
            isSealed: bool
            isInterface: bool
            isAbstract: bool
            isStruct: bool

            constructor: GenerativeConstructor 
            fields: Field list
            properties: Property list
            methods: Method list
            events: Event list

            interfaces: System.Type list
            methodOverrides: MethodOverride list
            typeInitializer: TypeInitializer option
        }


*)
open Provided
open TypeShape.Core
type TType<'ValueType> = ShapeSifter.Patterns.TType<'ValueType>
let tType<'ValueType> = ShapeSifter.Patterns.tType<'ValueType>

type ShapeSifter.Patterns.TType<'ValueType> with

    static member bool       = tType<bool>

    static member uint8      = tType<uint8>
    static member byte       = tType<byte>

    static member int8       = tType<int8>
    static member sbyte      = tType<sbyte>

    static member int16      = tType<int16>
    static member uint16     = tType<uint16>

    static member int32      = tType<int32>
    static member int        = tType<int>

    static member uint32     = tType<uint32>
    static member uint       = tType<uint>

    static member int64      = tType<int64>
    static member uint64     = tType<uint64>

    static member nativeint  = tType<nativeint>
    static member unativeint = tType<unativeint>

    static member decimal    = tType<decimal>

    static member float      = tType<float>
    static member double     = tType<double>

    static member float32    = tType<float32>
    static member single     = tType<single>

    static member char       = tType<char>
    static member string     = tType<string>
    static member unit       = tType<unit>
    
    static member DateTime = tType<DateTime>
    static member DateOnly = tType<DateOnly>
    static member DateTimeOffset = tType<DateTimeOffset>
    static member TimeOnly = tType<TimeOnly>
    static member Uri = tType<Uri>
    static member byteArray = tType<byte array>
    static member BigInteger = tType<System.Numerics.BigInteger>
    static member Iri = tType<Iri>
    static member FileInfo = tType<FileInfo>
// #r @"D:\https\com\github\eristocrates\ipa\slnx\Doxa\TypeProvider\bin\Release\net10.0\TypeProvider.dll"

type Expr<'T> with 
    static member reflectedDefinition
        ([<ReflectedDefinition>] expression: Expr<'ValueType>) = expression
    static member reflectedValue
        ([<ReflectedDefinition(true)>] expression: Expr<'ValueType>) = expression
type Type with 

    static member isSupportedConstantType (constantType: Type) =
        [
            typeof<bool>
            typeof<byte>
            typeof<sbyte>
            typeof<int16>
            typeof<uint16>
            typeof<int32>
            typeof<uint32>
            typeof<int64>
            typeof<uint64>
            typeof<float32>
            typeof<float>
            typeof<decimal>
            typeof<char>
            typeof<string>
            typeof<unit>
        ]
        |> List.contains constantType
type Expr with 

    static member hasOnlySupportedConstants (expression: Expr) =
        match expression with

        | Patterns.Value(constantValue, constantType) ->

            if isNull constantValue then
                constantType = typeof<unit>
                || not constantType.IsValueType
            else
                Type.isSupportedConstantType constantType
                && constantValue.GetType() = constantType

        | Patterns.WithValue _ ->
            false

        | ExprShape.ShapeVar _ ->
            true

        | ExprShape.ShapeLambda(_, bodyExpression) ->
            Expr.hasOnlySupportedConstants bodyExpression

        | ExprShape.ShapeCombination(_, childExpressions) ->
            childExpressions
            |> List.forall Expr.hasOnlySupportedConstants

let inline (|TTeq|_|) (_: 'TargetType TType) (_: 'ValueType TType) : Teq<'ValueType, 'TargetType> option =
    Teq.tryRefl<'ValueType, 'TargetType>
type CodeQuotation<'ValueType> =
    | DirectQuote of _value : 'ValueType * _expression : Expr<'ValueType>
//    | IndirectQuote of Projection<'ValueType>
    member this.fsharpTypeName = FSharpLiteral.stringifyType<'ValueType>
    static member private tryComputationFromQuotation
        (quotation: Expr<'ValueType>)
        : CodeQuotation<'ValueType> option =

        match quotation with
        | Patterns.WithValue(valueObject, _, definition)
            when Expr.hasOnlySupportedConstants definition ->

            Some (
                DirectQuote(
                    unbox<'ValueType> valueObject,
                    Expr.Cast<'ValueType> definition
                )
            )

        | _ -> None

    static member tryComputation
        ([<ReflectedDefinition(true)>] quotation: Expr<'ValueType>) =

        CodeQuotation<'ValueType>.tryComputationFromQuotation quotation

    static member computation
        ([<ReflectedDefinition(true)>] quotation: Expr<'ValueType>) =

        CodeQuotation<'ValueType>.tryComputationFromQuotation quotation
        |> Option.get
    static member tryEvaluation
        (value: 'ValueType)
        : CodeQuotation<'ValueType> option =
                let maybeExpression: Expr option =
                    match tType<'ValueType>, shapeof<'ValueType> with

                    // Specialized lifting

                    | TTeq TType.nativeint matchedType, _ ->
                        let integer =
                            (value |> Teq.castTo matchedType).ToInt64()

                        Some <@@ System.IntPtr(integer) @@>

                    | TTeq TType.unativeint matchedType, _ ->
                        let integer =
                            (value |> Teq.castTo matchedType).ToUInt64()

                        Some <@@ System.UIntPtr(integer) @@>

                    // Constant lifting

                    | _, Shape.Primitive
                    | _, Shape.Decimal
                    | _, Shape.String
                    | _, Shape.Unit ->
                        Some (Expr.Value value)
                    // Reconstructive lifting
                    | TTeq TType.Uri matchedType, _ ->
                        let uri = value |> Teq.castTo matchedType

                        let originalString = uri.OriginalString

                        let uriKind =
                            if uri.IsAbsoluteUri then
                                int UriKind.Absolute
                            else
                                int UriKind.Relative

                        Some <@@ Uri(originalString, enum<UriKind> uriKind) @@>
                    // Structural lifting
                    | _, Shape.Poco (:? ShapePoco<'ValueType> as shapePoco) ->

                        shapePoco.Constructors
                        |> Array.filter (fun constructor ->
                            constructor.IsPublic)
                        |> Array.tryPick (fun constructor ->

                            let parameters =
                                constructor.ConstructorInfo.GetParameters()

                            let matchedProperties =
                                parameters
                                |> Array.choose (fun parameter ->

                                    shapePoco.Properties
                                    |> Array.tryFind (fun property ->
                                        property.IsPublic
                                        && property.Member.Type = parameter.ParameterType
                                        && String.Equals(
                                            property.Label,
                                            parameter.Name,
                                            StringComparison.OrdinalIgnoreCase
                                        )))

                            if matchedProperties.Length <> parameters.Length
                               || parameters.Length = 0 then
                                None
                            else
                                let argumentExpressions =
                                    matchedProperties
                                    |> Array.map (fun property ->

                                        property.Accept
                                            { new IReadOnlyMemberVisitor<'ValueType, Expr> with

                                                member _.Visit<'MemberType>
                                                    (memberShape: ReadOnlyMember<'ValueType, 'MemberType>) =

                                                    memberShape.Get value
                                                    |> Expr.Value
                                            })
                                    |> Array.toList

                                Expr.NewObject(
                                    constructor.ConstructorInfo,
                                    argumentExpressions
                                ) |> Some)            
                    | _ -> None

                maybeExpression
                |> Option.filter Expr.hasOnlySupportedConstants
                |> Option.map (fun expression ->
                    DirectQuote(
                        value,
                        Expr.Cast<'ValueType> expression
                    ))

    member this.quoted = 
        match this with 
        | DirectQuote (value, expression) -> expression
    member this.evaluated = 
        match this with 
        | DirectQuote (value, expression) -> value


module Code = 
    let quote (value: 'ValueType) = 
        match CodeQuotation.tryComputation value  with 
        | Some (DirectQuote (value, expression)) -> expression
        | None -> 
            match CodeQuotation.tryEvaluation value with 
            | Some (DirectQuote (value, expression)) -> expression
            | None -> invalidArg "value" (sprintf "Neither a quoted computation nor quoted evaluation exists for the value %A" value ) 
    let coerceTo (targetType: Type) (expression: Expr) =
        if expression.Type = targetType then
            expression
        else
            Expr.Coerce(expression, targetType)

    let staticPropertyGetter (value: 'ValueType) : Expr list -> Expr=
        fun _ -> quote value 
    let parameterPropertyGetter
        (constructorParameters: Parameter list)
        (constructorParameterIndex: int)
        (representationType: Type)
        (propertyGetterArguments: Expr list) : Expr =

        let instanceExpression =
            List.exactlyOne propertyGetterArguments

        let representationExpression =
            instanceExpression |> coerceTo representationType

        match constructorParameters with
        | [ _ ] ->
            representationExpression
        | _ ->
            Expr.TupleGet(
                representationExpression,
                constructorParameterIndex
            )
    let instancePropertyGetter  (parameters: list<Parameter>) (parameterIndex :int) (representationType : Type) =
        fun (thisInstanceList : Expr list) -> 
            let thisInstance =
                thisInstanceList
                |> List.exactlyOne
                |> coerceTo representationType

            match parameters with
            | [ _ ] -> thisInstance
            | _ -> Expr.TupleGet(thisInstance, parameterIndex)
    let invokeConstructor
        (constructorInfo: ConstructorInfo)
        (constructorArguments: Expr list) : Expr =

        Expr.NewObject(constructorInfo, constructorArguments)
    let invokeErasedConstructor
        (baseType: Type)
        (constructorArguments: Expr list) : Expr =

        let representationExpression =
            match constructorArguments with
            | [] -> <@@ obj() @@>
            | [ argument ] -> argument
            | arguments -> Expr.NewTuple arguments

        representationExpression |> coerceTo baseType
module TypeDefinition =
    let erasedType (namespaceName: string) (className: string) (baseType: Type) =
        
            { namespaceName = namespaceName
              className = className
              baseType = baseType
              hideObjectMethods = false
              nonNullable = false
              isSealed = false
              isInterface = false
              isAbstract = false
              isStruct = false
              constructor = None
              fields = List.empty
              constructorParameters = List.empty
              properties = List.empty
              methods = List.empty
              events = List.empty 
              interfaces = List.empty
            } |> ErasedTypeDefinition

    let inline field<'FieldType> (fieldName: string) (literalValue: 'FieldType) (typeDefinition: TypeDefinition) =
        match typeDefinition with 
        | ErasedTypeDefinition erasedType -> 
            { erasedType with
                fields =
                    { fieldName = fieldName
                      fieldType = typeof<'FieldType>
                      literalValue = literalValue }
                    :: erasedType.fields } |> ErasedTypeDefinition
    let inline staticProperty<'PropertyType> (propertyName:string) (propertyValue:'PropertyType) (typeDefinition: TypeDefinition) = 
        match typeDefinition with 
        | ErasedTypeDefinition erasedType -> 

            { erasedType with
                properties =
                    {
                        propertyName = propertyName 
                        propertyType = typeof<'PropertyType>
                        getterCode = Code.staticPropertyGetter propertyValue
                        isStatic = true
                        indexParameters = List.empty
                    }
                    :: erasedType.properties } |> ErasedTypeDefinition

    let baseConstructor(parameters: Parameter list) (typeDefinition: TypeDefinition) =

        match typeDefinition with 
        | ErasedTypeDefinition erasedType -> 
            let parameterTypes =
                parameters
                |> List.map _.parameterType
                |> List.toArray

            let constructorInfo =
                erasedType.baseType.GetConstructor(parameterTypes)

            if isNull constructorInfo then
                invalidArg "parameters" "No corresponding base type constructor exists."

            let constructor =
                {
                    parameters = parameters
                    invokeCode = Code.invokeConstructor constructorInfo
                }

            { erasedType with
                constructor = Some constructor } |> ErasedTypeDefinition


    let erasedConstructor
        (parameters: Parameter list)
        (typeDefinition: TypeDefinition) =

        match typeDefinition with
        | ErasedTypeDefinition erasedType ->

            let representationType =
                match parameters with
                | [] -> typeof<obj> 

                | [ parameter ] ->
                    parameter.parameterType

                | parameters ->
                    parameters
                    |> List.map _.parameterType
                    |> List.toArray
                    |> FSharpType.MakeTupleType

            if not (erasedType.baseType.IsAssignableFrom(representationType)) then
                invalidArg "parameters" "Representation is incompatible with the base type."



            let constructor =
                {
                    parameters = parameters

                    invokeCode = Code.invokeErasedConstructor erasedType.baseType
                }

            let parameterProperties =
                parameters
                |> List.mapi (fun index parameter ->
                    {
                        propertyName = parameter.parameterName
                        propertyType = parameter.parameterType
                        isStatic = false
                        indexParameters = List.empty
                        getterCode = representationType |> Code.parameterPropertyGetter parameters index 
                        
                    })

            { erasedType with
                constructor = Some constructor
                constructorParameters = parameterProperties }
            |> ErasedTypeDefinition

let hello (text: string) = sprintf "hello %s" text

let helloCode = CodeQuotation<'ValueType>.tryReflect hello
helloCode.evaluated "world"
helloCode.quoted
let uriCode = code <| Uri("https://example.com")

uriCode.evaluated.Host
uriCode.quoted

let testUri = Uri "https://chatgpt.com/c/6b1717aa-3cfc-83ea-bd35-20dad7ec5637"
let exampleUri = Uri("https://example.com")
let exampleUriReflected = CodeQuotation.reflect(exampleUri)
let ProbeDefinition =
    typeof<obj>
    |> TypeDefinition.erasedType "Doxa.Aletheia.Provided" "Probe"
    |> TypeDefinition.field "Value" "Type provider initialized"
    |> TypeDefinition.staticProperty "Greeting" "Hello from MyType!"
let ConnectionDefinition = 
    typeof<obj>
    |> TypeDefinition.erasedType "Doxa.Aletheia.Provided" "Connection"
    |> TypeDefinition.erasedConstructor [ {parameterName = "connectionString" ; parameterType = typeof<string>} ]

ProbeDefinition.properties[0].getterCode []
ConnectionDefinition.constructorParameters[0].getterCode [ Code.quote ("hello", "world")]

module commonplace =
    let _namespace = VocabularyNamespace.personal "commonplace"
// let quotedNamespace = CodeQuotation.lift commonplace._namespace
module dbug =
    let _namespace = VocabularyNamespace.personal "dbug"
    let Alice = _namespace.prefix "Alice" |> NamedIndividualIri
    let knows = _namespace.prefix "knows" |> IriPredicate
    let Bob = _namespace.prefix "Bob" |> NamedIndividualIri

let blank = 
    AnonymousIndividualBNode {
        BNode.Mint("dbug") with localIdentifier = Some "blank"
    }
let trueBool = "true" ^^ xsd.boolean
let trueString = "true" ^^ xsd.string

let exampleGraph = 
    {
        context = Some dbug._namespace.namespaceIri
        normativeTriples = 
            seq {
                dbug.Alice --/dbug.knows/-> dbug.Bob
                blank --/dbug.knows/-> dbug.Alice
            } |> HashSet.ofSeq
    }

let ntriples = NTriples.ntriplesDoc exampleGraph
let path = Path.GetTempFileName()
File.WriteAllLines(path, ntriples)

let rdfGraph =  RDFSharp.Model.RDFGraph.FromFile (RDFSharp.Model.RDFModelEnums.RDFFormats.NTriples, path)
File.Delete(path)

rdfGraph.ToTurtle "D:\https\com\github\eristocrates\ipa\slnx\Doxa\Aletheia\scratch.ttl"
