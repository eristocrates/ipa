namespace Doxa.Aletheia.TypeProviderImplementation

open System.Text.RegularExpressions
open Doxa.Aletheia.Provided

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
        |> TypeDefinition.staticProperty "Regex" regex
        |> TypeDefinition.staticProperty "GroupCount" (regex.GetGroupNames().Length - 1)
        |> TypeDefinition.nestedType MatchDefinition

    do
        this.AddNamespace(
            namespaceName,
            [ assembly.materializeType ProbeDefinition
              assembly.materializeType ConnectionDefinition
              assembly.materializeType Type10Definition
              assembly.materializeParameterizedType RegexParameters RegexDefinition ]
        )

[<assembly: Microsoft.FSharp.Core.CompilerServices.TypeProviderAssembly>]
do ()
