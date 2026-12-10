module Doxa.Aletheia.Extensions.Text

open Doxa.Aletheia.UnitsOfMeasure
open Doxa.Aletheia.Extensions.Core
open Doxa.Aletheia.Extensions.AngleSharp

open System
open System.Collections
open TextCopy
open System.Runtime.CompilerServices
open System.Globalization
open System.Text
open Meziantou.Framework
open System.Security.Cryptography


type Encoding with
    member this.charsetName = this.WebName.ToUpperInvariant()

type Clipboard with
    member this.clip(text: string) = this.SetText text

    member this.clip(lines: #seq<string>) =
        lines |> String.concat "\n" |> this.SetText

type String with
    member this.substringFromLast(delimeter: string) =
        match this.LastIndexOf(delimeter) with
        | -1 -> None
        | index -> Some(this.Substring(index + 1))

    member this.substringFromCircumfix (prefix: string) (suffix: string) =
        match this.IndexOf(prefix) + 1, this.LastIndexOf(suffix) - 1 with
        | -1, -1 -> None
        | fromPrefix, toSuffix -> Some(this[fromPrefix..toSuffix])

    member this.substringFirstBefore(delimiter: string) =
        match this.IndexOf delimiter with
        | -1 -> None
        | delimiterIndex ->
            let to_delimiter = delimiterIndex - 1
            let substring = this[..to_delimiter]
            Some(substring)

    member this.substringFirstBeforeOrdinal(delimiter: string) =
        match this.IndexOf(delimiter, StringComparison.Ordinal) with
        | -1 -> None
        | index -> Some this[.. index - 1]

    member this.substringFirstAfterOrdinal(delimiter: string) =
        match this.IndexOf(delimiter, StringComparison.Ordinal) with
        | -1 -> None
        | index -> Some this[index + delimiter.Length ..]

    member this.substringUntilCharacter(delimiterCharacter: char) =
        this.ToCharArray()
        |> Array.takeWhile (fun character -> character <> delimiterCharacter)
        |> System.String

    member this.trimmed = this.TrimStart().TrimEnd()
    member this.rev = this.ToCharArray() |> Array.rev |> String

    member this.prepostfix (prefix: string) (postfix: string) = prefix + this + postfix
    member this.circumfix(affix: string) = this.prepostfix affix affix
    member this.prefix(affix: string) = this.prepostfix affix String.Empty
    member this.postfix(affix: string) = this.prepostfix String.Empty affix
    member this.runes = this.EnumerateRunes() |> Seq.toArray

    member this.textElements =
        let enumerator = StringInfo.GetTextElementEnumerator(this)

        seq {

            while enumerator.MoveNext() do
                let element = enumerator.GetTextElement()
                yield element
        }

    member this.graphemeClusters: string<GraphemeCluster> array =
        this.textElements
        |> Seq.map (fun textElement -> UMX.tag textElement)
        |> Seq.toArray

    member this.tryGraphemeCluster =
        match this.graphemeClusters with
        | [| graphemeCluster |] -> Some graphemeCluster
        | _ -> None

    member this.mapUtf8(spanDelegate: System.Func<System.ReadOnlySpan<byte>, 'OutputType>) =

        use byteOwner =
            DotNext.Text.EncodingExtensions.GetBytes(System.Text.Encoding.UTF8, this.AsSpan(), null)

        spanDelegate.Invoke byteOwner.Span

    member this.md5 = this.mapUtf8 (fun utf8 -> MD5.HashData(utf8))
    static member Clipboard = new Clipboard()
    member this.clip = String.Clipboard.clip this

    /// just a crumb of humor to lighten the day
    static member gnirtS(text: string) = text.rev

    member this.delimitedTokens(delimiters: char array) =
        this.Split(delimiters, StringSplitOptions.TrimEntries)
        |> Array.choose (fun segment -> Option.ofNullOrWhiteSpace segment)

    member this.delimitedTokens(delimiters: string) =
        delimiters.ToCharArray() |> this.delimitedTokens

    member this.delimitedTokens(delimiters: char list) =
        delimiters |> List.toArray |> this.delimitedTokens

type IEnumerable with
    member this.clip =
        this |> Seq.cast<obj> |> Seq.map (sprintf "%A") |> String.Clipboard.clip

type Rune with
    member this.codepoint = this.Value
    member this.hexName = sprintf "%04X" this.codepoint
    member this.UHexName = this.hexName.prefix "U+"

    member this.UnicodeCategory = CharUnicodeInfo.GetUnicodeCategory this.codepoint

type GraphemeCluster with
    static member tryHtmlName(graphemeCluster: string<GraphemeCluster>) =
        AngleSharp.Html.HtmlEntityProvider.ReverseResolver.tryName graphemeCluster
        |> Option.map (fun name -> name.TrimEnd ';')

    static member tryHtmlEntity(graphemeCluster: string<GraphemeCluster>) =
        AngleSharp.Html.HtmlEntityProvider.ReverseResolver.tryName graphemeCluster
        |> Option.map (fun name -> name.prepostfix "&" ";")

type Guid with
    member this.asString = this.ToString("N")
    member this.asHyphenatedString = this.ToString("D")
    member this.asHyphenatedBracedString = this.ToString("B")
    member this.asHyphenatedParenthesizedString = this.ToString("P")
    member this.asHexString = this.ToString("X")

    static member ensureMD5(stringValue: string) =
        match Guid.TryParse stringValue with
        | true, guid -> guid
        | false, _ -> new Guid(MD5.HashData(Encoding.UTF8.GetBytes(stringValue)))
