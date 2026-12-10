module Doxa.Aletheia.Internet.ProtocolSuite


open System
open Nager.PublicSuffix
open Nager.PublicSuffix.Models
open Nager.PublicSuffix.RuleParsers
open Nager.PublicSuffix.RuleProviders


type PublicSuffix =
    | TopLevelDomainRule of TldRule

    member this.domain(label: string) =
        { topLevelDomain = this
          secondLevelDomain = label
          subdomainLabels = [] }

    static member (.+)(suffix: PublicSuffix, label: string) =
        { topLevelDomain = suffix
          secondLevelDomain = label
          subdomainLabels = [] }

    static member (+.)(label: string, suffix: PublicSuffix) =
        { topLevelDomain = suffix
          secondLevelDomain = label
          subdomainLabels = [] }

    static member ofDomainInfo(domainInfo: DomainInfo) =
        TopLevelDomainRule domainInfo.TopLevelDomainRule

    static member ofRule(rule: string) = TopLevelDomainRule(TldRule rule)

    member this.rule =
        match this with
        | TopLevelDomainRule rule -> rule

    member this.division = this.rule.Division
    member this.name = this.rule.Name
    member this.ruleType = this.rule.Type
    member this.labelCardinality = this.rule.LabelCount
    member this.labels = this.name.Split(".")
    member this.reverseName = this.labels |> Array.rev |> String.concat "."

and Domain =
    { topLevelDomain: PublicSuffix
      secondLevelDomain: string
      subdomainLabels: string list }

    member this.labels =
        Array.concat
            [ this.subdomainLabels |> List.toArray
              [| this.secondLevelDomain |]
              this.topLevelDomain.labels ]

    member this.subdomain =
        if this.subdomainLabels.Length > 0 then
            this.subdomainLabels |> String.concat "."
        else
            String.Empty

    member this.domainName =
        List.concat [ this.subdomainLabels; [ this.secondLevelDomain; this.topLevelDomain.name ] ]
        |> String.concat "."

    member this.reverseDomainName =
        List.concat
            [ [ this.topLevelDomain.name; this.secondLevelDomain ]
              this.subdomainLabels |> List.rev ]
        |> String.concat "."

    static member (+.)(domain: Domain, subdomain: string) =
        { domain with
            subdomainLabels = domain.subdomainLabels @ [ subdomain ] }

    static member (.+)(subdomain: string, domain: Domain) =
        { domain with
            subdomainLabels = domain.subdomainLabels @ [ subdomain ] }

    member this.www =
        { this with
            subdomainLabels = [ "www" ] }
