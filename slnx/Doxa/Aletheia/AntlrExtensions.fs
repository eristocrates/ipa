module Doxa.Aletheia.Extensions.Antlr

open Doxa.Aletheia
open Doxa.Aletheia.UnitsOfMeasure

open System
open System.IO
open System.Text
open System.Collections

open Antlr4.Runtime
open Antlr4.Runtime.Misc
open GCore.Antlr.Grammers.Iri


type ParserRuleContext with

    member this.CharacterRange = struct (this.Start.StartIndex, this.Stop.StopIndex)

    member this.CharacterInterval = Interval.Of(this.Start.StartIndex, this.Stop.StopIndex)

    member this.LexicalForm =
        if String.IsNullOrEmpty(this.GetText()) then
            String.Empty
        else
            this.Start.InputStream.GetText(this.CharacterInterval)


type IRIParser.IriContext with

    member this.HierarchicalPart = this.ihier_part ()
    member this.Scheme = this.scheme ()

    member this.tryAuthority = this.HierarchicalPart.iauthority () |> Option.ofObj

    member this.tryHost =
        this.tryAuthority |> Option.bind (fun x -> x.ihost () |> Option.ofObj)

    member this.tryRegisteredName =
        this.tryHost |> Option.bind (fun x -> x.ireg_name () |> Option.ofObj)

    member this.tryUserInfo =
        this.tryAuthority |> Option.bind (fun x -> x.iuserinfo () |> Option.ofObj)

    member this.tryPort =
        this.tryAuthority |> Option.bind (fun x -> x.port () |> Option.ofObj)

    member this.tryIPLiteral =
        this.tryHost |> Option.bind (fun x -> x.ip_literal () |> Option.ofObj)

    member this.tryIPvFuture =
        this.tryIPLiteral |> Option.bind (fun x -> x.ip_v_future () |> Option.ofObj)

    member this.tryIPv6Address =
        this.tryIPLiteral |> Option.bind (fun x -> x.ip_v6_address () |> Option.ofObj)

    member this.tryIPv4Address =
        this.tryHost |> Option.bind (fun x -> x.ip_v4_address () |> Option.ofObj)

    member this.tryAbemptyPath = this.HierarchicalPart.ipath_abempty () |> Option.ofObj
    member this.tryAbsolutePath = this.HierarchicalPart.ipath_absolute () |> Option.ofObj
    member this.tryRootlessPath = this.HierarchicalPart.ipath_rootless () |> Option.ofObj
    member this.tryEmptyPath = this.HierarchicalPart.ipath_empty () |> Option.ofObj
    member this.tryQuery = this.iquery () |> Option.ofObj
    member this.tryFragment = this.ifragment () |> Option.ofObj
