module Doxa.Aletheia.Extensions.PublicSuffix

open Doxa.Aletheia

open System
open System.Threading
open System.Threading.Tasks


open Nager.PublicSuffix

type DomainParser with
    static member RuleProvider =
        let ruleProvider = new RuleProviders.SimpleHttpRuleProvider()
        ruleProvider.BuildAsync().GetAwaiter().GetResult() |> ignore
        ruleProvider

    static member IDomainParser: IDomainParser = DomainParser(DomainParser.RuleProvider)

    static member Parse(fullyQualifiedDomainName: string) =
        DomainParser.IDomainParser.Parse fullyQualifiedDomainName

type DomainInfo with
    static member parser: IDomainParser = DomainParser(DomainParser.RuleProvider)
