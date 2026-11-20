module Doxa.Aletheia.Authoring.Markdown

open System
open System.IO
open Markdig.Helpers
open Markdig.Parsers
open Markdig.Renderers.Normalize
open Markdig.Syntax
open Markdig.Syntax.Inlines

type ATXHeading =
    | H1
    | H2
    | H3
    | H4
    | H5
    | H6

type BulletMarker =
    | Hyphen
    | Plus
    | Asterisk

type OrderedDelimiter =
    | Period
    | Parenthesis

type ListMarker =
    | Unordered of BulletMarker
    | Ordered of int * OrderedDelimiter

type ListSpacing =
    | Tight
    | Loose

type CodeFenceMarker =
    | Backtick
    | Tilde

// Keep list items distinct from ordinary blocks.
type MarkdownListItem = private MarkdownListItem of ListItemBlock

type MarkdownListInstruction =
    | NewItem of Block
    | ExplicitItem of MarkdownListItem
    | NestedList of ListBlock


type MarkdownListBuilder(construct: MarkdownListInstruction list -> ListBlock) =

    member _.Yield(text: string) =
        let paragraph = ParagraphBlock()
        let content = ContainerInline()

        content.AppendChild(LiteralInline(text)) |> ignore
        paragraph.Inline <- content

        [ NewItem(paragraph :> Block) ]

    member _.Yield(block: Block) = [ NewItem block ]

    member _.Yield(item: MarkdownListItem) = [ ExplicitItem item ]

    member _.Yield(nested: ListBlock) = [ NestedList nested ]

    member _.Zero() = []

    member _.Combine(left, right) = left @ right

    member _.Delay(build: unit -> MarkdownListInstruction list) = build ()

    member _.Run(instructions: MarkdownListInstruction list) = construct instructions
// Reusable computation-expression infrastructure

type MarkdownChildrenBuilder<'Child, 'Result>(construct: 'Child list -> 'Result) =

    member _.Yield(child: 'Child) = [ child ]

    member _.YieldFrom(children: seq<'Child>) = List.ofSeq children

    member _.Zero() = []

    member _.Combine(left, right) = left @ right

    member _.Delay(build: unit -> 'Child list) = build ()

    member _.Run(children: 'Child list) = construct children


type MarkdownInlineBuilder<'Result>(construct: Inline list -> 'Result) =

    inherit MarkdownChildrenBuilder<Inline, 'Result>(construct)

    member _.Yield(text: string) : Inline list = [ LiteralInline(text) :> Inline ]


type MarkdownBlockBuilder<'Result>(construct: Block list -> 'Result) =

    inherit MarkdownChildrenBuilder<Block, 'Result>(construct)



// Internal Markdig construction

let private appendInlines (container: ContainerInline) (children: Inline list) =

    for child in children do
        container.AppendChild(child) |> ignore

let private inlineContainer children =
    let container = ContainerInline()
    appendInlines container children
    container

let private appendBlocks (container: ContainerBlock) (children: Block list) =

    for child in children do
        container.Add(child)

let private setRawLines (block: LeafBlock) (text: string) =
    let normalized = text.Replace("\r\n", "\n").Replace('\r', '\n')

    let parts = normalized.Split([| '\n' |], StringSplitOptions.None)

    let count =
        if normalized.EndsWith("\n", StringComparison.Ordinal) then
            parts.Length - 1
        else
            parts.Length

    let mutable lines = StringLineGroup(max 1 count)

    for index in 0 .. count - 1 do
        lines.Add(StringSlice(parts.[index]))

    block.Lines <- lines



// Headings

let heading (level: ATXHeading) =
    MarkdownInlineBuilder<Block>(fun children ->
        let node = HeadingBlock(HeadingBlockParser())

        node.Level <-
            match level with
            | H1 -> 1
            | H2 -> 2
            | H3 -> 3
            | H4 -> 4
            | H5 -> 5
            | H6 -> 6

        node.HeaderChar <- '#'
        node.Inline <- inlineContainer children
        node :> Block)

let h1 = heading H1
let h2 = heading H2
let h3 = heading H3
let h4 = heading H4
let h5 = heading H5
let h6 = heading H6


// Paragraphs

let paragraph =
    MarkdownInlineBuilder<Block>(fun children ->
        let node = ParagraphBlock()
        node.Inline <- inlineContainer children
        node :> Block)


// Emphasis

let private emphasisBuilder count =
    MarkdownInlineBuilder<Inline>(fun children ->
        let node = EmphasisInline()
        node.DelimiterChar <- '*'
        node.DelimiterCount <- count

        appendInlines node children
        node :> Inline)

let emphasis = emphasisBuilder 1
let strong = emphasisBuilder 2


// Inline leaf constructs

let codeSpan (value: string) : Inline =
    let node = CodeInline(value)
    node.Delimiter <- '`'
    node.DelimiterCount <- 1
    node :> Inline

let softBreak () : Inline =
    let node = LineBreakInline()
    node.IsHard <- false
    node :> Inline

let hardBreak () : Inline =
    let node = LineBreakInline()
    node.IsHard <- true
    node.IsBackslash <- true
    node :> Inline

let htmlInline (html: string) : Inline = HtmlInline(html) :> Inline

let autolink (url: string) : Inline = AutolinkInline(url) :> Inline

let emailLink (address: string) : Inline =
    let node = AutolinkInline(address)
    node.IsEmail <- true
    node :> Inline


// Links and images

let private linkBuilder (isImage: bool) (url: string) (title: string option) =

    MarkdownInlineBuilder<Inline>(fun children ->
        let node = LinkInline()
        node.IsImage <- isImage
        node.Url <- url

        title |> Option.iter (fun value -> node.Title <- value)

        appendInlines node children
        node :> Inline)

let link url = linkBuilder false url None
let titledLink url title = linkBuilder false url (Some title)

let image url = linkBuilder true url None
let titledImage url title = linkBuilder true url (Some title)

let referenceLink (label: string) =
    MarkdownInlineBuilder<Inline>(fun children ->
        let node = LinkInline()
        node.Label <- label
        appendInlines node children
        node :> Inline)

let referenceDefinition label url : Block =
    LinkReferenceDefinition(label, url, null) :> Block


// Block quotations

let quote =
    MarkdownBlockBuilder<Block>(fun children ->
        let node = QuoteBlock(QuoteBlockParser())
        node.QuoteChar <- '>'
        appendBlocks node children
        node :> Block)


// Thematic breaks

let thematicBreak () : Block =
    let node = ThematicBreakBlock(ThematicBreakParser())
    node.ThematicChar <- '-'
    node.ThematicCharCount <- 3
    node :> Block


// Code blocks

let fencedCodeWith marker language source : Block =
    let node = FencedCodeBlock(FencedCodeBlockParser())

    node.FencedChar <-
        match marker with
        | Backtick -> '`'
        | Tilde -> '~'

    node.OpeningFencedCharCount <- 3
    node.ClosingFencedCharCount <- 3
    node.Info <- language

    setRawLines node source
    node :> Block

let fencedCode language source = fencedCodeWith Backtick language source


// Raw HTML blocks

let htmlBlock (html: string) : Block =
    let node = HtmlBlock(HtmlBlockParser())
    setRawLines node html
    node :> Block


// Lists and list items

let listItem =
    MarkdownBlockBuilder<MarkdownListItem>(fun children ->
        let node = ListItemBlock(ListBlockParser())
        appendBlocks node children
        MarkdownListItem node)


let list (marker: ListMarker) (spacing: ListSpacing) =
    MarkdownListBuilder(fun instructions ->
        let node = ListBlock(ListBlockParser())
        node.IsLoose <- (spacing = Loose)

        match marker with
        | Unordered bullet ->
            node.IsOrdered <- false

            node.BulletType <-
                match bullet with
                | Hyphen -> '-'
                | Plus -> '+'
                | Asterisk -> '*'

        | Ordered(startNumber, delimiter) ->
            if startNumber < 0 || startNumber > 999999999 then
                invalidArg (nameof startNumber) "CommonMark list markers allow 1–9 digits."

            node.IsOrdered <- true
            node.BulletType <- '1'
            node.OrderedStart <- string startNumber
            node.DefaultOrderedStart <- "1"

            node.OrderedDelimiter <-
                match delimiter with
                | Period -> '.'
                | Parenthesis -> ')'

        let mutable currentItem: ListItemBlock option = None

        for instruction in instructions do
            match instruction with
            | NewItem block ->
                let item = ListItemBlock(ListBlockParser())
                item.Add(block)
                node.Add(item)
                currentItem <- Some item

            | ExplicitItem(MarkdownListItem item) ->
                node.Add(item)
                currentItem <- Some item

            | NestedList nested ->
                match currentItem with
                | Some item -> item.Add(nested)

                | None -> invalidOp "A nested list must follow a list item."

        node)

let bulletList = list (Unordered Hyphen) Tight
let numberedList = list (Ordered(1, Period)) Tight

let looseBulletList = list (Unordered Hyphen) Loose
let looseNumberedList = list (Ordered(1, Period)) Loose


// Document root

let markdown =
    MarkdownBlockBuilder<MarkdownDocument>(fun children ->
        let node = MarkdownDocument()
        appendBlocks node children
        node)


// Markdown serialization
type MarkdownDocument with
    member this.asString =
        use writer = new StringWriter()
        let renderer = NormalizeRenderer(writer)
        renderer.Render(this) |> ignore
        writer.ToString()
