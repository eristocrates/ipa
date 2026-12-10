module Doxa.Aletheia.Extensions.AngleSharp

open Doxa.Aletheia.UnitsOfMeasure

open System
open System.Collections
open TextCopy
open System.Runtime.CompilerServices
open System.Globalization
open System.Text
open Meziantou.Framework

type AngleSharp.Dom.IReverseEntityProvider with
    member this.tryName(graphemeCluster: string<GraphemeCluster>) : string option =
        AngleSharp.Html.HtmlEntityProvider.ReverseResolver.GetName(UMX.untag graphemeCluster)
        |> Option.ofObj
