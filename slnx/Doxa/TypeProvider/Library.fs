namespace Doxa.Aletheia.TypeProviderImplementation
open System
open System.IO
open System.Text.RegularExpressions
open Doxa.Aletheia.Provided
type CsvFile(filename) =
    // Cache the sequence of all data lines (all lines but the first)
    let header = File.ReadAllLines(filename) |> Seq.item 0 |> _.Split(',')
    let data =
        seq {
            for line in File.ReadAllLines(filename) |> Seq.skip 1 ->
                line.Split(',') |> Array.map float
        }
        |> Seq.cache
    member _.Header = header
    member _.Data = data

[<Microsoft.FSharp.Core.CompilerServices.TypeProvider>]
type AletheiaTypeProvider(config: Microsoft.FSharp.Core.CompilerServices.TypeProviderConfig) as this =

    inherit ProviderImplementation.ProvidedTypes.TypeProviderForNamespaces(config, addDefaultProbingLocation = true)

    let assembly = System.Reflection.Assembly.GetExecutingAssembly()

    let namespaceName = "Doxa.Aletheia.Provided"

    let ProbeDefinition =
        TypeDefinition.erasedType<obj> namespaceName "Probe"
        |> TypeDefinition.field "Value" "Type provider initialized"
        |> TypeDefinition.staticProperty "Greeting" "Hello from MyType!"

    let ConnectionDefinition =
        TypeDefinition.erasedType<obj> namespaceName "Connection"
        |> TypeDefinition.erasedParameterizedConstructor
            [ { parameterName = "connectionString"
                parameterType = typeof<string> } ]

    let NestedTypeDefinition =
        let (ErasedTypeDefinition nestedType) =
            TypeDefinition.erasedType<obj> "Samples.HelloWorldTypeProvider" "NestedType"

        let staticPropsInNestedType =
            [ for i in 1..100 ->
                  let valueOfTheProperty = "I am string " + string i

                  Property.staticNameValue $"StaticProperty{i}" valueOfTheProperty ]

        { nestedType with
            properties = staticPropsInNestedType }
        |> ErasedTypeDefinition
        |> TypeDefinition.staticProperty "Message" "Nested type initialized"

    let Type10Definition =
        TypeDefinition.erasedType<obj> namespaceName "Type10"

        |> TypeDefinition.staticProperty "StaticProperty" "Hello!"

        |> TypeDefinition.erasedParameterizedConstructor
            [ { parameterName = "data"
                parameterType = typeof<string> } ]

        |> TypeDefinition.instanceProperty "InstanceProperty" (Code.quote (fun (data: string) -> data.Length))

        |> TypeDefinition.instanceMethod "InstanceMethod" (typeof<string>.tryMethod("Chars").Value)

        |> TypeDefinition.nestedType NestedTypeDefinition

    let RegexDefinition = TypeDefinition.erasedType<Regex> namespaceName "RegexTyped"

    [<ReflectedDefinition(true)>]
    let RegexParameters (typeName: string) (pattern: string) =

        let regex = Regex(pattern)

        let MatchDefinition =

            regex.GetGroupNames()
            |> Array.filter (fun groupName -> groupName <> "0")
            |> Array.fold
                (fun typeDefinition groupName ->

                    typeDefinition
                    |> TypeDefinition.instanceProperty
                        groupName
                        (Code.quote (fun (matched: Match) -> matched.Groups[groupName].Value)))

                (TypeDefinition.erasedType<Match> namespaceName typeName)

        RegexDefinition
        |> TypeDefinition.staticProperty "typeName" typeName
        |> TypeDefinition.staticProperty "pattern" pattern
        |> TypeDefinition.erasedUnitConstructor regex
        |> TypeDefinition.staticProperty "GroupCount" (regex.GetGroupNames().Length - 1)
        |> TypeDefinition.nestedType MatchDefinition

    let RowDefinition =
        TypeDefinition.erasedType<float array>
            namespaceName
            "Row"

    let MiniCsvDefinition =
        TypeDefinition.erasedType<obj>
            namespaceName
            "MiniCsv"
    [<ReflectedDefinition(true)>]
    let MiniCsvParameters (fileName: string) =

        let resolvedFilename =
            Path.Combine(config.ResolutionFolder, fileName)

        let headerLine =
            File.ReadLines(resolvedFilename) |> Seq.head

        let rowDefinition =

            headerLine.Split(',')
            |> Array.indexed
            |> Array.fold
                (fun typeDefinition (columnIndex, headerText) ->
                        

                    let headerMatch =
                        Regex.Match(
                            headerText.Trim().Trim('"').Trim(),
                            @"^(?<field>.+) \((?<unit>.+)\)$"
                        )

                    let propertyName, propertyType =

                        if headerMatch.Success then

                            let fieldName =
                                headerMatch.Groups["field"].Value.Trim()

                            let unitName =
                                headerMatch.Groups["unit"].Value.Trim()

                            let measure =
                                ProviderImplementation.ProvidedTypes.ProvidedMeasureBuilder.SI
                                    unitName

                            let measuredType =
                                ProviderImplementation.ProvidedTypes.ProvidedMeasureBuilder.AnnotateType(
                                    typeof<float>,
                                    [ measure ]
                                )

                            fieldName, measuredType

                        else
                            headerText.Trim(), typeof<float>

                    typeDefinition
                    |> TypeDefinition.instancePropertyWithType
                        propertyName
                        propertyType
                        (Code.quote(
                            fun (row: float array) ->
                                row[columnIndex]
                        )))

                RowDefinition

        MiniCsvDefinition
        |> TypeDefinition.nestedType rowDefinition
        |> TypeDefinition.staticPropertyCode
            "Data"
            (Code.quote(CsvFile(fileName).Data))
    do
        this.AddNamespace(
            namespaceName,
            [ assembly.materializeType ProbeDefinition
              assembly.materializeType ConnectionDefinition
              assembly.materializeType Type10Definition
              assembly.materializeParameterizedType RegexParameters RegexDefinition
              assembly.materializeParameterizedType MiniCsvParameters MiniCsvDefinition
              ]
        )

[<assembly: Microsoft.FSharp.Core.CompilerServices.TypeProviderAssembly>]
do ()
