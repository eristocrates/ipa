module Doxa.Aletheia.Provided

open Doxa.Aletheia
open ResourceDescriptionFramework.Terms


open System
open System.Reflection
open FSharp.Quotations
open FSharp.Reflection
open System.IO
open Microsoft.FSharp.Linq.RuntimeHelpers
open Microsoft.FSharp.Quotations

open System.Text.RegularExpressions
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


type Expr with
    member this.Evaluate<'ValueType>() =
        LeafExpressionConverter.EvaluateQuotation this |> unbox<'ValueType>


    static member collectParameters(expression: Expr) : Var list * Expr =
        match expression with
        | Patterns.Lambda(parameter, body) ->

            let subsequentParameters, finalExpression = Expr.collectParameters body

            parameter :: subsequentParameters, finalExpression

        | _ -> [], expression

type Parameter =
    { parameterName: string
      parameterType: Type }

    member this.materialize =
        ProviderImplementation.ProvidedTypes.ProvidedParameter(this.parameterName, this.parameterType)

type Constructor =
    | ErasedConstructor of ErasedConstructor
    | GenerativeConstructor of GenerativeConstructor

and ErasedConstructor =
    { parameters: Parameter list
      invokeCode: Expr list -> Expr }

    member this.materialize =
        ProviderImplementation.ProvidedTypes.ProvidedConstructor(
            parameters = (this.parameters |> List.map _.materialize),
            invokeCode = this.invokeCode
        )

and GenerativeConstructor =
    { parameters: Parameter list
      invokeCode: Expr list -> Expr

      baseConstructorCall: (Expr list -> System.Reflection.ConstructorInfo * Expr list) option

      isImplicitConstructor: bool }

type Event =
    { eventName: string
      eventHandlerType: Type
      adderCode: Expr list -> Expr
      removerCode: Expr list -> Expr
      isStatic: bool }

    member this.materialize =
        ProviderImplementation.ProvidedTypes.ProvidedEvent(
            eventName = this.eventName,
            eventHandlerType = this.eventHandlerType,
            adderCode = this.adderCode,
            removerCode = this.removerCode,
            isStatic = this.isStatic
        )

type Field =
    { fieldName: string
      fieldType: Type
      literalValue: obj }

    member this.materialize =
        ProviderImplementation.ProvidedTypes.ProvidedField.Literal(this.fieldName, this.fieldType, this.literalValue)


type Method =
    { methodName: string
      parameters: Parameter list
      returnType: Type
      invokeCode: Expr list -> Expr
      isStatic: bool }

    member this.materialize =
        ProviderImplementation.ProvidedTypes.ProvidedMethod(
            methodName = this.methodName,
            parameters = (this.parameters |> List.map _.materialize),
            returnType = this.returnType,
            invokeCode = this.invokeCode,
            isStatic = this.isStatic
        )

type Property =
    { propertyName: string
      propertyType: Type
      getterCode: Expr list -> Expr
      isStatic: bool
      indexParameters: Parameter list }

    member this.materialize =
        let indexParameters = this.indexParameters |> List.map _.materialize

        ProviderImplementation.ProvidedTypes.ProvidedProperty(
            propertyName = this.propertyName,
            propertyType = this.propertyType,
            getterCode = this.getterCode,
            isStatic = this.isStatic,
            indexParameters = indexParameters
        )
[<RequireQualifiedAccess>]
type SIType  =
    /// "The SI unit of electric current"
    | ampere of Type
    /// "The SI unit of activity referred to a radionuclide"
    | becquerel of Type
    /// "The SI unit of luminous intensity"
    | candela of Type
    /// "The SI unit of electric charge, amount of electricity"
    | coulomb of Type
    /// "The SI unit of capacitance"
    | farad of Type
    /// "The SI unit of absorbed dose"
    | gray of Type
    /// "The SI unit of inductance"
    | henry of Type
    /// "The SI unit of frequency"
    | hertz of Type
    /// "The SI unit of energy, work, amount of heat"
    | joule of Type
    /// "The SI unit of catalytic activity"
    | katal of Type
    /// "The SI unit of thermodynamic temperature"
    | kelvin of Type
    /// "The SI unit of mass"
    | kilogram of Type
    /// "The SI unit of luminous flux"
    | lumen of Type
    /// "The SI unit of illuminance"
    | lux of Type
    /// "The SI unit of length"
    | meter of Type
    /// "The SI unit of length"
    | metre of Type
    /// "The SI unit of amount of substance"
    | mole of Type
    /// "The SI unit of force"
    | newton of Type
    /// "The SI unit of electric resistance"
    | ohm of Type
    /// "The SI unit of pressure, stress"
    | pascal of Type
    /// "The SI unit of time"
    | second of Type
    /// "The SI unit of electric conductance"
    | siemens of Type
    /// "The SI unit of does equivalent"
    | sievert of Type
    /// "The SI unit of magnetic flux density"
    | tesla of Type
    /// "The SI unit of electric potential difference, electromotive force"
    | volt of Type
    /// "The SI unit of power, radiant flux"
    | watt of Type
    /// "The SI unit of magnetic flux"
    | weber of Type
    static member tryParse
        (unitName: string, baseType: System.Type)
        : SIType option =

        Microsoft.FSharp.Reflection.FSharpType.GetUnionCases(
            typeof<SIType>
        )
        |> Array.tryFind (fun unionCase ->

            System.String.Equals(
                unionCase.Name,
                unitName,
                System.StringComparison.OrdinalIgnoreCase
            ))

        |> Option.map (fun unionCase ->

            Microsoft.FSharp.Reflection.FSharpValue.MakeUnion(
                unionCase,
                [| box baseType |]
            )
            |> unbox<SIType>)
    member this.unitName =
        Microsoft.FSharp.Reflection.FSharpValue.GetUnionFields(
            this,
            typeof<SIType>
        )
        |> fst
        |> _.Name

    member this.baseType =
        Microsoft.FSharp.Reflection.FSharpValue.GetUnionFields(
            this,
            typeof<SIType>
        )
        |> snd
        |> Array.exactlyOne
        |> unbox<System.Type>

    member this.measureType =
        ProviderImplementation.ProvidedTypes.ProvidedMeasureBuilder.SI(
            this.unitName
        )

    member this.materialize =
        ProviderImplementation.ProvidedTypes.ProvidedMeasureBuilder.AnnotateType(
            this.baseType,
            [ this.measureType ]
        )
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

    member this.isNested =
        match this with
        | ErasedTypeDefinition erasedType -> erasedType.isNested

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


    member this.specializedMethods =
        match this with
        | ErasedTypeDefinition erasedType -> erasedType.specializedMethods





and ErasedType =
    { namespaceName: string
      className: string
      baseType: System.Type

      hideObjectMethods: bool
      nonNullable: bool
      isSealed: bool
      isInterface: bool
      isAbstract: bool
      isStruct: bool
      isNested: bool

      constructor: ErasedConstructor option
      fields: Field list
      constructorParameters: Property list
      properties: Property list
      methods: Method list
      events: Event list
      interfaces: System.Type list
      nestedTypes: TypeDefinition list
    }


    member this.specializedMethods: Method list =
        let staticProperties =
            this.properties
            |> List.filter (fun property -> property.isStatic && List.isEmpty property.indexParameters)

        let baseMethods =
            this.baseType.GetMethods(
                System.Reflection.BindingFlags.Public
                ||| System.Reflection.BindingFlags.Static
                ||| System.Reflection.BindingFlags.Instance
                ||| System.Reflection.BindingFlags.FlattenHierarchy
            )

        baseMethods
        |> Array.toList
        |> List.choose (fun methodInfo ->

            let parameterBindings =
                methodInfo.GetParameters()
                |> Array.toList
                |> List.map (fun parameter ->

                    let matchingProperty =
                        staticProperties
                        |> List.tryFind (fun property ->
                            property.propertyName = parameter.Name
                            && property.propertyType = parameter.ParameterType)

                    parameter, matchingProperty)

            let hasBoundParameters = parameterBindings |> List.exists (snd >> Option.isSome)

            if
                not hasBoundParameters
                || methodInfo.ContainsGenericParameters
                || methodInfo.IsSpecialName
            then

                None

            else

                let parameters =
                    parameterBindings
                    |> List.choose (fun (parameter, matchingProperty) ->
                        match matchingProperty with
                        | Some _ -> None
                        | None ->
                            Some
                                { parameterName = parameter.Name
                                  parameterType = parameter.ParameterType })

                let invokeCode (invokeArguments: Expr list) =

                    let instance, suppliedArguments =
                        if methodInfo.IsStatic then
                            None, invokeArguments
                        else
                            match invokeArguments with
                            | instance :: arguments -> Some instance, arguments
                            | [] -> invalidArg "invokeArguments" "Expected an instance expression."

                    let methodArguments, remainingArguments =
                        parameterBindings
                        |> List.mapFold
                            (fun remaining (_, matchingProperty) ->

                                match matchingProperty with
                                | Some property -> property.getterCode [], remaining

                                | None ->
                                    match remaining with
                                    | argument :: rest -> argument, rest
                                    | [] -> invalidArg "invokeArguments" "Missing method argument.")
                            suppliedArguments

                    if not (List.isEmpty remainingArguments) then
                        invalidArg "invokeArguments" "Unexpected method arguments."

                    match instance with
                    | None -> Expr.Call(methodInfo, methodArguments)

                    | Some instance ->
                        let receiver =
                            if instance.Type = methodInfo.DeclaringType then
                                instance
                            else
                                Expr.Coerce(instance, methodInfo.DeclaringType)

                        Expr.Call(receiver, methodInfo, methodArguments)

                Some
                    { methodName = methodInfo.Name
                      parameters = parameters
                      returnType = methodInfo.ReturnType
                      invokeCode = invokeCode
                      isStatic = methodInfo.IsStatic })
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
type System.Reflection.Assembly with
    member this.materializeType(typeDefinition: TypeDefinition) =
        match typeDefinition with
        | ErasedTypeDefinition erasedType ->

            let providedType =
                if typeDefinition.isNested then

                    ProviderImplementation.ProvidedTypes.ProvidedTypeDefinition(
                        erasedType.className,
                        Some erasedType.baseType,
                        hideObjectMethods = erasedType.hideObjectMethods,
                        nonNullable = erasedType.nonNullable,
                        isErased = true,
                        isSealed = erasedType.isSealed,
                        isInterface = erasedType.isInterface,
                        isAbstract = erasedType.isAbstract,
                        isStruct = erasedType.isStruct
                    )

                else

                    ProviderImplementation.ProvidedTypes.ProvidedTypeDefinition(
                        this,
                        erasedType.namespaceName,
                        erasedType.className,
                        Some erasedType.baseType,
                        hideObjectMethods = erasedType.hideObjectMethods,
                        nonNullable = erasedType.nonNullable,
                        isErased = true,
                        isSealed = erasedType.isSealed,
                        isInterface = erasedType.isInterface,
                        isAbstract = erasedType.isAbstract,
                        isStruct = erasedType.isStruct
                    )
            let materializedNestedTypes =
                erasedType.nestedTypes
                |> List.map (fun nestedType ->
                    nestedType, this.materializeType nestedType)

            providedType.AddMembers(
                materializedNestedTypes |> List.map snd
            )

            let rec specializeType (originalType: System.Type) : System.Type =

                match originalType with

                | :? ProviderImplementation.ProvidedTypes.ProvidedTypeSymbol as symbolicType
                    when symbolicType.IsFSharpUnitAnnotated
                         || symbolicType.IsFSharpTypeAbbreviation ->

                    originalType

                | _ ->

                    let matchingNestedTypes =
                        materializedNestedTypes
                        |> List.filter (fun (nestedDefinition, _) ->
                            nestedDefinition.baseType = originalType)

                    match matchingNestedTypes with

                    | [ _, materializedType ] ->
                        materializedType :> System.Type

                    | [] when originalType.IsGenericType
                              && not originalType.IsGenericTypeDefinition ->

                        let genericArguments =
                            originalType.GetGenericArguments()
                            |> Array.toList

                        let specializedArguments =
                            genericArguments
                            |> List.map specializeType

                        if List.forall2
                            (fun original specialized ->
                                System.Object.ReferenceEquals(original, specialized))
                            genericArguments
                            specializedArguments then

                            originalType

                        else
                            ProviderImplementation.ProvidedTypes.ProvidedTypeBuilder.MakeGenericType(
                                originalType.GetGenericTypeDefinition(),
                                specializedArguments
                            )

                    | [] ->
                        originalType

                    | _ ->
                        invalidOp $"Multiple nested types match {originalType}."

            let specializedProperties =
                erasedType.properties
                |> List.map (fun property ->
                    { property with
                        propertyType = specializeType property.propertyType })

            let specializedMethods =
                erasedType.specializedMethods
                |> List.map (fun methodDefinition ->
                    { methodDefinition with
                        returnType = specializeType methodDefinition.returnType })

            erasedType.constructor
            |> Option.iter (fun constructor ->
                providedType.AddMember(constructor.materialize))

            providedType.AddMembers(erasedType.fields |> List.map _.materialize)

            providedType.AddMembers(erasedType.constructorParameters |> List.map _.materialize)

            providedType.AddMembers(specializedProperties |> List.map _.materialize)

            providedType.AddMembers(erasedType.events |> List.map _.materialize)

            providedType.AddMembers(erasedType.methods |> List.map _.materialize)

            providedType.AddMembers(specializedMethods |> List.map _.materialize)

            erasedType.interfaces
            |> List.iter providedType.AddInterfaceImplementation

            providedType

    member this.materializeParameterizedType<'InstantiationType>
        ([<ReflectedDefinition(true)>] instantiationExpression: Expr<'InstantiationType>)
        =

        fun (typeDefinition: TypeDefinition) ->


            match instantiationExpression with
            | Patterns.WithValue(functionObject, functionType, definition) ->

                let parameters, finalExpression = Expr.collectParameters definition

                if List.isEmpty parameters then
                    invalidArg "instantiationExpression" "Expected at least one static parameter."

                if finalExpression.Type <> typeof<TypeDefinition> then
                    invalidArg "instantiationExpression" "Expected a function returning a TypeDefinition."

                let staticParameters =
                    parameters
                    |> List.map (fun parameter ->
                        ProviderImplementation.ProvidedTypes.ProvidedStaticParameter(parameter.Name, parameter.Type))

                let providedType = this.materializeType typeDefinition

                providedType.DefineStaticParameters(
                    parameters = staticParameters,

                    instantiationFunction =
                        (fun providedTypeName parameterValues ->

                            if parameterValues.Length <> parameters.Length then
                                invalidArg "instantiationExpression" "Unexpected number of static arguments."

                            let invocationExpression =
                                List.fold2
                                    (fun functionExpression (parameter: Var) parameterValue ->

                                        Expr.Application(
                                            functionExpression,
                                            Expr.Value(parameterValue, parameter.Type)
                                        ))

                                    (Expr.Value(functionObject, functionType))
                                    parameters
                                    (Array.toList parameterValues)

                            let (ErasedTypeDefinition instantiatedType) =
                                invocationExpression.Evaluate<TypeDefinition>()

                            { instantiatedType with
                                className = providedTypeName
                                namespaceName = typeDefinition.namespaceName }
                            |> ErasedTypeDefinition
                            |> this.materializeType)
                )

                providedType

            | _ -> invalidArg "instantiationExpression" "Expected a reflected function."


open TypeShape.Core
type TType<'ValueType> = ShapeSifter.Patterns.TType<'ValueType>
let tType<'ValueType> = ShapeSifter.Patterns.tType<'ValueType>

type ShapeSifter.Patterns.TType<'ValueType> with

    static member bool = tType<bool>

    static member uint8 = tType<uint8>
    static member byte = tType<byte>

    static member int8 = tType<int8>
    static member sbyte = tType<sbyte>

    static member int16 = tType<int16>
    static member uint16 = tType<uint16>

    static member int32 = tType<int32>
    static member int = tType<int>

    static member uint32 = tType<uint32>
    static member uint = tType<uint>

    static member int64 = tType<int64>
    static member uint64 = tType<uint64>

    static member nativeint = tType<nativeint>
    static member unativeint = tType<unativeint>

    static member decimal = tType<decimal>

    static member float = tType<float>
    static member double = tType<double>

    static member float32 = tType<float32>
    static member single = tType<single>

    static member char = tType<char>
    static member string = tType<string>
    static member unit = tType<unit>

    static member DateTime = tType<DateTime>
    static member DateOnly = tType<DateOnly>
    static member DateTimeOffset = tType<DateTimeOffset>
    static member TimeOnly = tType<TimeOnly>
    static member Uri = tType<Uri>
    static member byteArray = tType<byte array>
    static member BigInteger = tType<System.Numerics.BigInteger>
    static member Iri = tType<Iri>
    static member FileInfo = tType<FileInfo>
    static member Regex = tType<Regex>
// #r @"D:\https\com\github\eristocrates\ipa\slnx\Doxa\TypeProvider\bin\Release\net10.0\TypeProvider.dll"

let inline (|TTeq|_|) (_: 'TargetType TType) (_: 'ValueType TType) : Teq<'ValueType, 'TargetType> option =

    Teq.tryRefl<'ValueType, 'TargetType>


type Type with

    static member isSupportedConstantType(constantType: Type) =
        [ typeof<bool>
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
          typeof<unit> ]
        |> List.contains constantType

    member this.tryMethod(propertyName: string) =
        this.GetProperty(propertyName).GetGetMethod() |> Option.ofObj

    member this.coerceExpr(expression: Expr) =
        if expression.Type = this then
            expression
        else
            Expr.Coerce(expression, this)

    member this.invokeCode(constructorArguments: Expr list) : Expr =

        let representationExpression =
            match constructorArguments with
            | [] -> <@@ obj () @@>
            | [ argument ] -> argument
            | arguments -> Expr.NewTuple arguments

        this.coerceExpr representationExpression

type ConstructorInfo with
    member this.invokeCode(constructorArguments: Expr list) =
        Expr.NewObject(this, constructorArguments)

type MethodInfo with

    member this.instanceInvokeCode(invokeArguments: Expr list) : Expr =

        match invokeArguments with
        | instanceExpression :: methodArguments ->

            let representationExpression = this.DeclaringType.coerceExpr instanceExpression

            Expr.Call(representationExpression, this, methodArguments)

        | [] -> invalidArg "invokeArguments" "Expected an instance expression."

type Expr<'ValueType> with
    static member reflectDefinition([<ReflectedDefinition>] expression: Expr<'ValueType>) = expression
    static member reflectDefinitionWithValue([<ReflectedDefinition(true)>] expression: Expr<'ValueType>) = expression

    static member hasOnlySupportedConstants(expression: Expr) =
        match expression with

        | Patterns.Value(constantValue, constantType) ->

            if isNull constantValue then
                constantType = typeof<unit> || not constantType.IsValueType
            else
                Type.isSupportedConstantType constantType
                && constantValue.GetType() = constantType

        | Patterns.WithValue _ -> false

        | ExprShape.ShapeVar _ -> true

        | ExprShape.ShapeLambda(_, bodyExpression) -> Expr.hasOnlySupportedConstants bodyExpression

        | ExprShape.ShapeCombination(_, childExpressions) ->
            childExpressions |> List.forall Expr.hasOnlySupportedConstants

    static member private tryLiftWithContext
        (value: 'ValueType, activeReferences: System.Collections.Generic.HashSet<obj>, depth: int)
        : Expr<'ValueType> option =

        let valueObject = box value
        let valueType = typeof<'ValueType>
        let isTracked = not valueType.IsValueType && not (isNull valueObject)

        if depth > 64 then
            None
        elif isNull valueObject then
            if valueType = typeof<unit> || not valueType.IsValueType then
                Some(Expr.Value(valueObject, valueType) |> Expr.Cast<'ValueType>)
            else
                None
        elif isTracked && not (activeReferences.Add valueObject) then
            None
        else
            try
                let liftMembers (members: IShapeReadOnlyMember<'ValueType> array) =
                    let arguments =
                        members
                        |> Array.map (fun property ->
                            property.Accept
                                { new IReadOnlyMemberVisitor<'ValueType, Expr option> with
                                    member _.Visit<'MemberType>(memberShape: ReadOnlyMember<'ValueType, 'MemberType>) =
                                        try
                                            Expr<'MemberType>
                                                .tryLiftWithContext (
                                                    memberShape.Get value,
                                                    activeReferences,
                                                    depth + 1
                                                )
                                            |> Option.map (fun expression -> expression.Raw)
                                        with
                                        | :? OutOfMemoryException -> reraise ()
                                        | _ -> None })

                    if Array.forall Option.isSome arguments then
                        Some(arguments |> Array.choose id |> Array.toList)
                    else
                        None

                let maybeExpression: Expr option =
                    match tType<'ValueType>, shapeof<'ValueType> with
                    | TTeq TType.Regex matchedType, _ ->
                        let regex = value |> Teq.castTo matchedType
                        let pattern = regex.ToString()
                        let options = int regex.Options
                        let matchTimeoutTicks = regex.MatchTimeout.Ticks
                        Some <@@ Regex(pattern, enum<RegexOptions> options, TimeSpan(matchTimeoutTicks)) @@>
                    | TTeq TType.DateTime matchedType, _ ->
                        let dateTime = value |> Teq.castTo matchedType
                        let ticks = dateTime.Ticks
                        let kind = int dateTime.Kind
                        Some <@@ DateTime(ticks, enum<DateTimeKind> kind) @@>
                    | TTeq TType.DateTimeOffset matchedType, _ ->
                        let dateTimeOffset = value |> Teq.castTo matchedType
                        let ticks = dateTimeOffset.Ticks
                        let offsetTicks = dateTimeOffset.Offset.Ticks
                        Some <@@ DateTimeOffset(ticks, TimeSpan(offsetTicks)) @@>
                    | TTeq TType.DateOnly matchedType, _ ->
                        let dayNumber = (value |> Teq.castTo matchedType).DayNumber
                        Some <@@ DateOnly.FromDayNumber(dayNumber) @@>
                    | TTeq TType.TimeOnly matchedType, _ ->
                        let ticks = (value |> Teq.castTo matchedType).Ticks
                        Some <@@ TimeOnly(ticks) @@>
                    | TTeq TType.nativeint matchedType, _ ->
                        let integer = (value |> Teq.castTo matchedType).ToInt64()
                        Some <@@ IntPtr(integer) @@>
                    | TTeq TType.unativeint matchedType, _ ->
                        let integer = (value |> Teq.castTo matchedType).ToUInt64()
                        Some <@@ UIntPtr(integer) @@>
                    | _, _ when valueType = typeof<TimeSpan> ->
                        let ticks = (unbox<TimeSpan> valueObject).Ticks
                        Some <@@ TimeSpan(ticks) @@>
                    | _, _ when Type.isSupportedConstantType valueType -> Some(Expr.Value(valueObject, valueType))
                    | TTeq TType.Uri matchedType, _ ->
                        let uri = value |> Teq.castTo matchedType
                        let originalString = uri.OriginalString

                        let uriKind =
                            if uri.IsAbsoluteUri then
                                int UriKind.Absolute
                            else
                                int UriKind.Relative

                        Some <@@ Uri(originalString, enum<UriKind> uriKind) @@>
                    | _, Shape.Array arrayShape when valueType.IsSZArray ->
                        arrayShape.Element.Accept
                            { new ITypeVisitor<Expr option> with
                                member _.Visit<'ElementType>() =
                                    let elements = unbox<'ElementType array> valueObject

                                    let arguments =
                                        elements
                                        |> Array.map (fun element ->
                                            Expr<'ElementType>
                                                .tryLiftWithContext (element, activeReferences, depth + 1)
                                            |> Option.map (fun expression -> expression.Raw))

                                    if Array.forall Option.isSome arguments then
                                        Some(
                                            Expr.NewArray(
                                                typeof<'ElementType>,
                                                arguments |> Array.choose id |> Array.toList
                                            )
                                        )
                                    else
                                        None }
                    | _, Shape.FSharpRecord(:? ShapeFSharpRecord<'ValueType> as recordShape) ->
                        recordShape.Fields
                        |> Array.map (fun field -> field :> IShapeReadOnlyMember<'ValueType>)
                        |> liftMembers
                        |> Option.map (fun arguments -> Expr.NewRecord(valueType, arguments))
                    | _, Shape.Tuple(:? ShapeTuple<'ValueType> as tupleShape) ->
                        tupleShape.Elements
                        |> Array.map (fun element -> element :> IShapeReadOnlyMember<'ValueType>)
                        |> liftMembers
                        |> Option.map (fun arguments ->
                            if valueType.IsValueType then
                                Expr.NewStructTuple arguments
                            else
                                Expr.NewTuple arguments)
                    | _, Shape.FSharpUnion(:? ShapeFSharpUnion<'ValueType> as unionShape) ->
                        let activeCase = unionShape.UnionCases.[unionShape.GetTag value]

                        activeCase.Fields
                        |> Array.map (fun field -> field :> IShapeReadOnlyMember<'ValueType>)
                        |> liftMembers
                        |> Option.map (fun arguments -> Expr.NewUnionCase(activeCase.CaseInfo, arguments))
                    | _, Shape.Poco(:? ShapePoco<'ValueType> as shapePoco) ->
                        // Constructor/property matching is heuristic, not proof of value equivalence.
                        shapePoco.Constructors
                        |> Array.filter (fun constructor -> constructor.IsPublic)
                        |> Array.sortByDescending (fun constructor ->
                            constructor.ConstructorInfo.GetParameters().Length)
                        |> Array.tryPick (fun constructor ->
                            let parameters = constructor.ConstructorInfo.GetParameters()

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
                                        )
                                        && (match property.MemberInfo with
                                            | :? PropertyInfo as propertyInfo ->
                                                propertyInfo.GetIndexParameters().Length = 0
                                            | _ -> true)))

                            if matchedProperties.Length <> parameters.Length || parameters.Length = 0 then
                                None
                            else
                                matchedProperties
                                |> liftMembers
                                |> Option.map (fun arguments -> Expr.NewObject(constructor.ConstructorInfo, arguments)))
                    | _ -> None

                maybeExpression
                |> Option.filter (fun expression ->
                    expression.Type = valueType && Expr.hasOnlySupportedConstants expression)
                |> Option.map Expr.Cast<'ValueType>
            finally
                if isTracked then
                    activeReferences.Remove valueObject |> ignore

    static member tryLift(value: 'ValueType) : Expr<'ValueType> option =
        let activeReferences =
            System.Collections.Generic.HashSet<obj>(System.Collections.Generic.ReferenceEqualityComparer.Instance)

        try
            Expr<'ValueType>.tryLiftWithContext (value, activeReferences, 0)
        with
        | :? OutOfMemoryException -> reraise ()
        | _ -> None

    member this.Evaluate() =
        LeafExpressionConverter.EvaluateQuotation this |> unbox<'ValueType>

// A projection is a closed expression of a possibly different type, not a
// second reconstruction of the original CLR object.  The old named-tuple
// encoding and reference identifiers are retained, without the accessor wrappers.
type Projection<'ValueType> =
    { projectionSource: 'ValueType
      projectionExpression: Expr }

    member this.projectionType = this.projectionExpression.Type

    static member ofValue(value: 'ValueType) : Projection<'ValueType> =
        let references =
            System.Collections.Generic.Dictionary<obj, int>(
                System.Collections.Generic.ReferenceEqualityComparer.Instance
            )

        let namedValue (name: string) (expression: Expr) =
            Expr.NewTuple [ Expr.Value name; expression ]

        let projectedValues (expressions: Expr list) =
            match expressions with
            | [] -> Expr.Value(())
            | [ expression ] -> expression
            | expressions -> Expr.NewTuple expressions

        let rec project (declaredType: Type) (valueObject: obj) (depth: int) : Expr =
            if isNull valueObject then
                // Retain the null fact without referencing an unavailable source type.
                namedValue "$null" (Expr.Value true)
            elif depth > 64 then
                namedValue "$truncated" (Expr.Value "Maximum projection depth")
            else
                let runtimeType = valueObject.GetType()

                let maybeLifted =
                    try
                        TypeShape.FromValue(valueObject).Accept
                            { new ITypeVisitor<Expr option> with
                                member _.Visit<'RuntimeType>() =
                                    Expr<'RuntimeType>.tryLift (unbox<'RuntimeType> valueObject)
                                    |> Option.map (fun expression -> expression.Raw) }
                    with
                    | :? OutOfMemoryException -> reraise ()
                    | _ -> None

                match maybeLifted with
                | Some expression -> expression
                | None ->
                    let isReference = not runtimeType.IsValueType

                    match references.TryGetValue(valueObject) with
                    | true, referenceId when isReference -> namedValue "$ref" (Expr.Value referenceId)
                    | _ ->
                        let identity =
                            if isReference then
                                let referenceId = references.Count + 1
                                references.Add(valueObject, referenceId)
                                [ namedValue "$id" (Expr.Value referenceId) ]
                            else
                                []

                        let projectMember (name: string) (memberType: Type) (readValue: unit -> obj) =
                            try
                                namedValue name (project memberType (readValue ()) (depth + 1))
                            with
                            | :? OutOfMemoryException -> reraise ()
                            | _ -> namedValue name (namedValue "$unavailable" (Expr.Value true))

                        let structuralType =
                            if
                                FSharpType.IsUnion declaredType
                                || FSharpType.IsRecord declaredType
                                || FSharpType.IsTuple declaredType
                            then
                                declaredType
                            else
                                runtimeType

                        let members =
                            if FSharpType.IsRecord structuralType then
                                FSharpType.GetRecordFields structuralType
                                |> Array.map (fun property ->
                                    projectMember property.Name property.PropertyType (fun () ->
                                        property.GetValue(valueObject)))
                                |> Array.toList
                            elif FSharpType.IsUnion structuralType then
                                let unionCase, values = FSharpValue.GetUnionFields(valueObject, structuralType)
                                let fields = unionCase.GetFields()

                                namedValue "$case" (Expr.Value unionCase.Name)
                                :: (Array.map2
                                        (fun (field: PropertyInfo) fieldValue ->
                                            projectMember field.Name field.PropertyType (fun () -> fieldValue))
                                        fields
                                        values
                                    |> Array.toList)
                            elif FSharpType.IsTuple structuralType then
                                FSharpValue.GetTupleFields valueObject
                                |> Array.mapi (fun index fieldValue ->
                                    projectMember
                                        (string index)
                                        (FSharpType.GetTupleElements(structuralType).[index])
                                        (fun () -> fieldValue))
                                |> Array.toList
                            elif valueObject :? System.Collections.IEnumerable then
                                // Arbitrary sequences can be infinite or effectful.  Mark truncation explicitly.
                                let elements = ResizeArray<Expr>()

                                try
                                    let enumerator = (valueObject :?> System.Collections.IEnumerable).GetEnumerator()

                                    try
                                        let mutable hasNext = enumerator.MoveNext()

                                        while hasNext && elements.Count < 256 do
                                            let index = elements.Count

                                            elements.Add(
                                                projectMember (string index) typeof<obj> (fun () -> enumerator.Current)
                                            )

                                            hasNext <- enumerator.MoveNext()

                                        if hasNext then
                                            elements.Add(
                                                namedValue "$truncated" (Expr.Value "Maximum enumerable elements: 256")
                                            )
                                    finally
                                        match enumerator with
                                        | :? IDisposable as disposable -> disposable.Dispose()
                                        | _ -> ()
                                with
                                | :? OutOfMemoryException -> reraise ()
                                | _ -> elements.Add(namedValue "$unavailable" (Expr.Value "Enumeration failed"))

                                elements |> Seq.toList
                            else
                                let flags = BindingFlags.Public ||| BindingFlags.Instance

                                let properties =
                                    runtimeType.GetProperties(flags)
                                    |> Array.filter (fun property ->
                                        let getter = property.GetGetMethod()

                                        not (isNull getter)
                                        && property.GetIndexParameters().Length = 0
                                        && not property.PropertyType.IsByRef
                                        && not property.PropertyType.IsByRefLike)
                                    |> Array.map (fun property ->
                                        projectMember property.Name property.PropertyType (fun () ->
                                            property.GetValue(valueObject)))
                                    |> Array.toList

                                let fields =
                                    runtimeType.GetFields(flags)
                                    |> Array.filter (fun field ->
                                        not field.FieldType.IsByRef && not field.FieldType.IsByRefLike)
                                    |> Array.map (fun field ->
                                        projectMember field.Name field.FieldType (fun () ->
                                            field.GetValue(valueObject)))
                                    |> Array.toList

                                properties @ fields

                        projectedValues (identity @ [ namedValue "$type" (Expr.Value runtimeType.FullName) ] @ members)

        { projectionSource = value
          projectionExpression = project typeof<'ValueType> (box value) 0 }

// A reflected definition is preserved independently of whether it can be
// emitted by the type provider.  This is only a conservative preflight test.
module private QuotationRepresentation =
    let isReusable (expression: Expr) =
        Expr.hasOnlySupportedConstants expression
        && Seq.isEmpty (expression.GetFreeVars())

    let tryReflectedDefinition<'ValueType> (definition: Expr) : Expr<'ValueType> option =
        let recovered =
            match definition with
            | Patterns.PropertyGet(None, propertyInfo, []) ->
                match propertyInfo with
                | DerivedPatterns.PropertyGetterWithReflectedDefinition bindingDefinition -> bindingDefinition
                | _ -> definition
            | _ -> definition

        match recovered with
        | Patterns.Value _ -> None
        | expression -> Some(Expr.Cast<'ValueType> expression)

type Code<'ValueType> =
    | DirectQuote of DirectQuote<'ValueType>
    | IndirectQuote of projection: Projection<'ValueType> * reflectedDefinition: Expr<'ValueType> option

    member this.fsharpTypeName = FSharpLiteral.stringifyType<'ValueType>

    static member private ofCapture
        (originalValue: 'ValueType, reflectedDefinition: Expr<'ValueType> option)
        : Code<'ValueType> =
        let liftedExpression =
            match Expr<'ValueType>.tryLift originalValue with
            | Some expression -> Some expression
            | None ->
                // A value statically typed as an interface or obj may still have a
                // reconstructible concrete runtime type. Preserve the declared type.
                let valueObject = box originalValue
                let declaredType = typeof<'ValueType>

                if isNull valueObject || valueObject.GetType() = declaredType then
                    None
                elif
                    declaredType.IsValueType
                    || not (declaredType.IsAssignableFrom(valueObject.GetType()))
                then
                    None
                else
                    try
                        TypeShape.FromValue(valueObject).Accept
                            { new ITypeVisitor<Expr<'ValueType> option> with
                                member _.Visit<'RuntimeType>() =
                                    Expr<'RuntimeType>.tryLift (unbox<'RuntimeType> valueObject)
                                    |> Option.map (fun expression ->
                                        Expr.Coerce(expression.Raw, declaredType) |> Expr.Cast<'ValueType>) }
                    with
                    | :? OutOfMemoryException -> reraise ()
                    | _ -> None

        let reusableDefinition =
            reflectedDefinition
            |> Option.filter (fun expression -> QuotationRepresentation.isReusable expression.Raw)

        match reusableDefinition, liftedExpression with
        | Some _, _
        | _, Some _ ->
            DirectQuote
                { originalValue = originalValue
                  reflectedDefinition = reflectedDefinition
                  liftedExpression = liftedExpression }
        | None, None -> IndirectQuote(Projection<'ValueType>.ofValue originalValue, reflectedDefinition)

    static member ofValue(value: 'ValueType) : Code<'ValueType> =
        Code<'ValueType>.ofCapture (value, None)

    static member private reflectDefinition(quotation: Expr<'ValueType>) : Code<'ValueType> =
        match quotation with
        | Patterns.WithValue(valueObject, _, definition) ->
            Code<'ValueType>
                .ofCapture (
                    unbox<'ValueType> valueObject,
                    QuotationRepresentation.tryReflectedDefinition<'ValueType> definition
                )
        | _ -> invalidArg "quotation" "Expected a quotation with its evaluated value."

    member this.originalValue =
        match this with
        | DirectQuote quote -> quote.originalValue
        | IndirectQuote(projection, _) -> projection.projectionSource

    member this.reflectedDefinition =
        match this with
        | DirectQuote quote -> quote.reflectedDefinition
        | IndirectQuote(_, definition) -> definition

    member this.liftedExpression =
        match this with
        | DirectQuote quote -> quote.liftedExpression
        | IndirectQuote _ -> None

    // Only evaluate the original computation, not the lifted or projected value.
    member this.computedValue =
        this.reflectedDefinition |> Option.map (fun expression -> expression.Evaluate())

    member this.expression: Expr =
        match this with
        | DirectQuote quote -> quote.expression.Raw
        | IndirectQuote(projection, _) -> projection.projectionExpression

    member this.representationType = this.expression.Type

    member this.tryDirectExpression: Expr<'ValueType> option =
        match this with
        | DirectQuote quote -> Some quote.expression
        | IndirectQuote _ -> None

    static member quote([<ReflectedDefinition(true)>] quotation: Expr<'ValueType>) =
        Code<'ValueType>.reflectDefinition quotation

    static member expr([<ReflectedDefinition(true)>] quotation: Expr<'ValueType>) =
        (Code<'ValueType>.reflectDefinition quotation).expression

    static member coerce<'CoerceType>([<ReflectedDefinition(true)>] quotation: Expr<'ValueType>) =
        (Code<'ValueType>.reflectDefinition quotation).expression
        |> typeof<'CoerceType>.coerceExpr

    static member staticGetterQuote([<ReflectedDefinition(true)>] quotation: Expr<'ValueType>) =
        let expression = (Code<'ValueType>.reflectDefinition quotation).expression
        fun _ -> expression

    static member instanceGetterQuote(quotation: Expr<'RepresentationType -> 'ValueType>) : Expr list -> Expr =
        fun (thisInstanceList: Expr list) ->
            let thisInstance =
                thisInstanceList |> List.exactlyOne |> typeof<'RepresentationType>.coerceExpr

            Expr.Application(quotation.Raw, thisInstance)

    static member invokeQuote([<ReflectedDefinition(true)>] quotation: Expr<'ValueType>) =
        let code = Code<'ValueType>.reflectDefinition quotation

        match code.tryDirectExpression with
        | Some expression -> fun _ -> expression.Raw
        | None -> invalidOp "A constructor invocation requires an expression of the original value type."

    member this.expressionFor(targetContext: ProviderImplementation.ProvidedTypes.ProvidedTypesContext) : Expr =
        let candidates =
            match this with
            | DirectQuote quote ->
                [ quote.reflectedDefinition
                  |> Option.filter (fun expression -> QuotationRepresentation.isReusable expression.Raw)
                  quote.liftedExpression ]
                |> List.choose id
                |> List.map (fun expression -> expression.Raw)
            | IndirectQuote(projection, _) -> [ projection.projectionExpression ]

        let rec select (candidates: Expr list) (exceptions: exn list) =
            match candidates with
            | [] ->
                raise (
                    AggregateException(
                        "No representation could be translated to the target context.",
                        List.rev exceptions |> List.toArray
                    )
                )
            | expression :: remaining ->
                try
                    targetContext.ConvertSourceExprToTarget(expression) |> ignore
                    expression
                with exception_ ->
                    select remaining (exception_ :: exceptions)

        select candidates []

and DirectQuote<'ValueType> =
    { originalValue: 'ValueType
      reflectedDefinition: Expr<'ValueType> option
      liftedExpression: Expr<'ValueType> option }

    member this.expression: Expr<'ValueType> =
        match
            this.reflectedDefinition
            |> Option.filter (fun expression -> QuotationRepresentation.isReusable expression.Raw),
            this.liftedExpression
        with
        | Some expression, _ -> expression
        | None, Some expression -> expression
        | None, None -> invalidOp "A direct quotation requires a reusable expression of the original type."

    member this.computedValue =
        this.reflectedDefinition |> Option.map (fun expression -> expression.Evaluate())

module Field =
    let inline literalNameValue<'FieldType> (fieldName: string) (literalValue: 'FieldType) =
        { fieldName = fieldName
          fieldType = typeof<'FieldType>
          literalValue = literalValue }

module Property =
    let staticNameCode<'PropertyType> (propertyName: string) (propertyCode: Code<'PropertyType>) =
        let expression = propertyCode.expression

        { propertyName = propertyName
          propertyType = expression.Type
          getterCode = fun _ -> expression
          isStatic = true
          indexParameters = List.empty }

    let staticNameValue<'PropertyType> (propertyName: string) (propertyValue: 'PropertyType) =
        staticNameCode propertyName (Code<'PropertyType>.ofValue propertyValue)

    let instanceNameValue<'RepresentationType, 'PropertyType>
        (propertyName: string)
        (propertyGetter: Code<'RepresentationType -> 'PropertyType>)
        =
        let getterExpression =
            match propertyGetter.tryDirectExpression with
            | Some expression -> expression
            | None ->
                invalidArg
                    "propertyGetter"
                    "The instance getter must be a callable expression of the original function type."

        { propertyName = propertyName
          propertyType = typeof<'PropertyType>
          getterCode = Code<'PropertyType>.instanceGetterQuote getterExpression
          isStatic = false
          indexParameters = List.empty }

module Code =
    let parameterPropertyGetter
        (constructorParameters: Parameter list)
        (constructorParameterIndex: int)
        (representationType: Type)
        (propertyGetterArguments: Expr list)
        : Expr =

        let instanceExpression = List.exactlyOne propertyGetterArguments

        let representationExpression = representationType.coerceExpr instanceExpression

        match constructorParameters with
        | [ _ ] -> representationExpression
        | _ -> Expr.TupleGet(representationExpression, constructorParameterIndex)

    let instanceProperty<'RepresentationType, 'PropertyType>
        (propertyName: string)
        (propertyGetter: Expr<'RepresentationType -> 'PropertyType>)
        (typeDefinition: TypeDefinition)
        =

        match typeDefinition with
        | ErasedTypeDefinition erasedType ->

            { erasedType with
                properties =
                    { propertyName = propertyName
                      propertyType = typeof<'PropertyType>
                      getterCode = Code<'PropertyType>.instanceGetterQuote propertyGetter
                      isStatic = false
                      indexParameters = List.empty }
                    :: erasedType.properties }
            |> ErasedTypeDefinition

module TypeDefinition =
    let erasedType<'BaseType> (namespaceName: string) (className: string) =

        { namespaceName = namespaceName
          className = className
          baseType = typeof<'BaseType>
          hideObjectMethods = false
          nonNullable = false
          isSealed = true
          isInterface = false
          isAbstract = false
          isStruct = false
          isNested = false
          constructor = None
          fields = List.empty
          constructorParameters = List.empty
          properties = List.empty
          methods = List.empty
          events = List.empty
          interfaces = List.empty
          nestedTypes = List.empty
        }
        |> ErasedTypeDefinition

    let erasedNestedType<'BaseType> (namespaceName: string) (className: string) =
        let (ErasedTypeDefinition nestedType) = erasedType namespaceName className
        { nestedType with isNested = true } |> ErasedTypeDefinition

    let inline field<'FieldType> (fieldName: string) (literalValue: 'FieldType) (typeDefinition: TypeDefinition) =
        match typeDefinition with
        | ErasedTypeDefinition erasedType ->
            let field = Field.literalNameValue fieldName literalValue

            { erasedType with
                fields = field :: erasedType.fields }
            |> ErasedTypeDefinition

    let inline staticProperty<'PropertyType>
        (propertyName: string)
        (propertyValue: 'PropertyType)
        (typeDefinition: TypeDefinition)
        =
        match typeDefinition with
        | ErasedTypeDefinition erasedType ->
            let property = Property.staticNameValue propertyName propertyValue

            { erasedType with
                properties = property :: erasedType.properties }
            |> ErasedTypeDefinition

    let staticPropertyCode<'PropertyType>
        (propertyName: string)
        (propertyCode: Code<'PropertyType>)
        (typeDefinition: TypeDefinition)
        =
        match typeDefinition with
        | ErasedTypeDefinition erasedType ->
            let property = Property.staticNameCode propertyName propertyCode

            { erasedType with
                properties = property :: erasedType.properties }
            |> ErasedTypeDefinition

    let instanceProperty<'RepresentationType, 'PropertyType>
        (propertyName: string)
        (propertyGetter: Code<'RepresentationType -> 'PropertyType>)
        (typeDefinition: TypeDefinition)
        =

        match typeDefinition with
        | ErasedTypeDefinition erasedType ->
            let property = Property.instanceNameValue propertyName propertyGetter

            { erasedType with
                properties = property :: erasedType.properties }
            |> ErasedTypeDefinition

    let instancePropertyWithType<'RepresentationType, 'PropertyType>
        (propertyName: string)
        (propertyType: System.Type)
        (propertyGetter: Code<'RepresentationType -> 'PropertyType>)
        (typeDefinition: TypeDefinition) =

        match typeDefinition with
        | ErasedTypeDefinition erasedType ->

            let property =
                Property.instanceNameValue propertyName propertyGetter

            let typedProperty =
                { property with propertyType = propertyType }

            { erasedType with
                properties = typedProperty :: erasedType.properties }
            |> ErasedTypeDefinition
    let baseConstructor (parameters: Parameter list) (typeDefinition: TypeDefinition) =

        match typeDefinition with
        | ErasedTypeDefinition erasedType ->
            let parameterTypes = parameters |> List.map _.parameterType |> List.toArray

            let constructorInfo = erasedType.baseType.GetConstructor(parameterTypes)

            if isNull constructorInfo then
                invalidArg "parameters" "No corresponding base type constructor exists."

            let constructor =
                { parameters = parameters
                  invokeCode = constructorInfo.invokeCode }

            { erasedType with
                constructor = Some constructor }
            |> ErasedTypeDefinition


    let erasedUnitConstructor (constructorValue: 'ValueType) (typeDefinition: TypeDefinition) =

        match typeDefinition with
        | ErasedTypeDefinition erasedType ->
            let parameters =
                [ { parameterName = "unit"
                    parameterType = typeof<unit>

                  } ]

            let constructor =
                { parameters = parameters
                  invokeCode = Code.invokeQuote constructorValue }

            let parameterProperties =
                [ { propertyName = "unit"
                    propertyType = typeof<unit>
                    isStatic = false
                    indexParameters = List.empty
                    getterCode = Code.invokeQuote constructorValue

                  } ]

            { erasedType with
                constructor = Some constructor
                constructorParameters = parameterProperties }
            |> ErasedTypeDefinition
    let parameterlessConstructor<'RepresentationType>
        (constructorExpression: Expr<'RepresentationType>)
        (typeDefinition: TypeDefinition) =

        match typeDefinition with
        | ErasedTypeDefinition erasedType ->

            if not (
                erasedType.baseType.IsAssignableFrom(
                    typeof<'RepresentationType>
                )
            ) then
                invalidArg
                    "constructorExpression"
                    "The expression is incompatible with the erased type."

            let constructor: ErasedConstructor =
                {
                    parameters = List.empty

                    invokeCode =
                        function
                        | [] -> constructorExpression.Raw
                        | _ -> invalidOp "Expected no constructor arguments."
                }

            { erasedType with
                constructor = Some constructor
                constructorParameters = List.empty }
            |> ErasedTypeDefinition
    let erasedParameterizedConstructor (parameters: Parameter list) (typeDefinition: TypeDefinition) =

        match typeDefinition with
        | ErasedTypeDefinition erasedType ->

            let representationType =
                match parameters with
                | [] -> typeof<obj>

                | [ parameter ] -> parameter.parameterType

                | parameters ->
                    parameters
                    |> List.map _.parameterType
                    |> List.toArray
                    |> FSharpType.MakeTupleType

            if not (erasedType.baseType.IsAssignableFrom(representationType)) then
                invalidArg "parameters" "Representation is incompatible with the base type."



            let constructor =
                { parameters = parameters

                  invokeCode = erasedType.baseType.invokeCode }

            let parameterProperties =
                parameters
                |> List.mapi (fun index parameter ->
                    { propertyName = parameter.parameterName
                      propertyType = parameter.parameterType
                      isStatic = false
                      indexParameters = List.empty
                      getterCode = representationType |> Code.parameterPropertyGetter parameters index

                    })

            { erasedType with
                constructor = Some constructor
                constructorParameters = parameterProperties }
            |> ErasedTypeDefinition

    let instanceMethod (methodName: string) (methodInfo: MethodInfo) (typeDefinition: TypeDefinition) =

        if methodInfo.IsStatic then
            invalidArg "methodInfo" "Expected an instance method."

        match typeDefinition with
        | ErasedTypeDefinition erasedType ->

            let methodDefinition: Method =
                { methodName = methodName

                  parameters =
                    methodInfo.GetParameters()
                    |> Array.map (fun parameter ->
                        { parameterName = parameter.Name
                          parameterType = parameter.ParameterType })
                    |> Array.toList

                  returnType = methodInfo.ReturnType

                  invokeCode = methodInfo.instanceInvokeCode

                  isStatic = false }

            { erasedType with
                methods = methodDefinition :: erasedType.methods }
            |> ErasedTypeDefinition

    let nestedType (nestedTypeDefinition: TypeDefinition) (typeDefinition: TypeDefinition) =

        match typeDefinition with
        | ErasedTypeDefinition erasedType ->
            let nestedType =
                match nestedTypeDefinition with
                | ErasedTypeDefinition erasedNestedType ->
                    { erasedNestedType with
                        isNested = true }
                    |> ErasedTypeDefinition

            { erasedType with
                nestedTypes = nestedType :: erasedType.nestedTypes }
            |> ErasedTypeDefinition
