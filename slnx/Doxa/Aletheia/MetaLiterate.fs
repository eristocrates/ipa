(**
# MetaLiterate

<blockquote cite="http://literateprogramming.com/"><p>Let us change our traditional attitude to the construction of programs: Instead of imagining that our main task is to instruct a computer what to do, let us concentrate rather on explaining to human beings what we want a computer to do.</p></blockquote>
<p>Donald Knuth, <cite>&quot;Literate Programming (1984)&quot; in Literate Programming. CSLI, 1992, pg. 99.</cite></p>
this is a paragraph test
*)
(*** define: opens ***)
module Doxa.Aletheia.MetaLiterate



open System
open System.Collections
open System.IO
open System.Linq
open System.Runtime
open System.Runtime.CompilerServices
open System.Runtime.InteropServices
open System.Text
open System.Threading.Tasks
open System.Xml



open Fabulous.AST
open Fantomas.Core
open Fantomas.Core.SyntaxOak
open FSharp.Compiler.CodeAnalysis
open FSharp.Compiler.Symbols
open FSharp.Compiler.Syntax
open FSharp.Compiler.SyntaxTrivia
open FSharp.Compiler.Text
open FSharp.Compiler.Xml
open FSharp.Formatting.CodeFormat
open FSharp.Formatting.Literate
open FSharp.Formatting.Literate.Evaluation
open FSharp.Formatting.Markdown
open Humanizer
open Ionide.ProjInfo
open LitXml
open Markdig.Helpers
open Markdig.Parsers
open Markdig.Renderers.Normalize
open Markdig.Syntax
open Markdig.Syntax.Inlines
open Mono.Reflection
open FSharp.ViewEngine

(*** define: Function-QualifiedIdentifier-consolew ***)
/// <summary>Writes text to the console.</summary>
/// <remarks>
///     <c>Console.Write</c> alias with a name inspired by printf.</remarks>
/// <param name="text">The text to write to the console.</param>
let consolew (text: string) = Console.Write text

(*** define: Function-QualifiedIdentifier-consolewl ***)
let consolewl (line: string) = Console.WriteLine line

module xmlDocumentation =

    // Content categories. LitXml remains responsible for XML serialization.
    (*** define: Union-QualifiedIdentifier-InlinePart ***)
    type InlinePart = private InlinePart of XmlPart
    (*** define: Union-QualifiedIdentifier-FlowPart ***)
    type FlowPart = private FlowPart of XmlPart
    (*** define: Union-QualifiedIdentifier-SectionPart ***)
    type SectionPart = private SectionPart of XmlPart
    (*** define: Union-QualifiedIdentifier-ListFieldPart ***)
    type ListFieldPart = private ListFieldPart of XmlPart
    (*** define: Union-QualifiedIdentifier-ListEntryPart ***)
    type ListEntryPart = private ListEntryPart of XmlPart

    (*** define: Union-QualifiedIdentifier-ListKind ***)
    type ListKind =
        | Bullet
        | Number
        | Table

    (*** define: Union-QualifiedIdentifier-ListTypeAttribute ***)
    type ListTypeAttribute = private ListTypeAttribute of ListKind
    (*** define: Union-QualifiedIdentifier-CrefAttribute ***)
    type CrefAttribute = private CrefAttribute of string
    (*** define: Union-QualifiedIdentifier-HrefAttribute ***)
    type HrefAttribute = private HrefAttribute of string
    (*** define: Union-QualifiedIdentifier-LangwordAttribute ***)
    type LangwordAttribute = private LangwordAttribute of string
    (*** define: Union-QualifiedIdentifier-PathAttribute ***)
    type PathAttribute = private PathAttribute of string
    (*** define: Union-QualifiedIdentifier-IndexAttribute ***)
    type IndexAttribute = private IndexAttribute of int

    // Explicit attributes only where the element has attribute choices.
    (*** define: Function-QualifiedIdentifier-_type ***)
    let _type kind = ListTypeAttribute kind
    (*** define: Function-QualifiedIdentifier-_cref ***)
    let _cref identifier = CrefAttribute identifier
    (*** define: Function-QualifiedIdentifier-_href ***)
    let _href url = HrefAttribute url
    (*** define: Function-QualifiedIdentifier-_langword ***)
    let _langword keyword = LangwordAttribute keyword
    (*** define: Function-QualifiedIdentifier-_path ***)
    let _path xpath = PathAttribute xpath
    (*** define: Function-QualifiedIdentifier-_index ***)
    let _index index = IndexAttribute index

    (*** define: Value-QualifiedIdentifier-combiner ***)
    let private combiner = ElementBuilder("__combine__")

    (*** define: Function-QualifiedIdentifier-combineParts ***)
    let private combineParts (parts: seq<XmlPart>) : XmlPart =
        parts
        |> Seq.fold (fun state part -> combiner.Combine(state, part)) ElementBuilder.Empty

    (*** define: Function-QualifiedIdentifier-element ***)
    let private element (name: string) (attributes: XmlPart list) (content: XmlPart) : XmlPart =
        (*** define: Value-QualifiedIdentifier-builder ***)
        let builder = DSL.elem name

        (*** define: Value-QualifiedIdentifier-children ***)
        let children =
            seq {
                yield! attributes
                yield content
            }
            |> combineParts

        builder.Run(children)

    (*** define: Function-QualifiedIdentifier-emptyElement ***)
    let private emptyElement name = element name [] ElementBuilder.Empty

    // Shared computation-expression operations.
    (*** define: Class-QualifiedIdentifier-PartsBuilder ***)
    (*** define: ImplicitConstructor-QualifiedIdentifier-``.ctor`` ***)
    type PartsBuilder<'Result>(finish: XmlPart -> 'Result) =
        (*** define: Function-SingleText-Zero ***)
        member _.Zero() : XmlPart = ElementBuilder.Empty
        (*** define: Function-SingleText-Combine ***)
        (*** define: Value-TuplePattern-left ***)
        member _.Combine(left: XmlPart, right: XmlPart) = combiner.Combine(left, right)
        (*** define: Function-SingleText-Delay ***)
        member _.Delay(build: unit -> XmlPart) = build ()
        (*** define: Function-SingleText-Run ***)
        member _.Run(content: XmlPart) : 'Result = finish content
        (*** define: Function-SingleText-For ***)
        (*** define: Value-TuplePattern-values ***)
        member _.For(values: seq<'T>, body: 'T -> XmlPart) = values |> Seq.map body |> combineParts

    (*** define: Class-QualifiedIdentifier-TextBuilder ***)
    (*** define: ImplicitConstructor-QualifiedIdentifier-``.ctor`` ***)
    type TextBuilder<'Result>(finish: XmlPart -> 'Result) =
        inherit PartsBuilder<'Result>(finish)
        (*** define: Function-SingleText-Yield ***)
        member _.Yield(text: string) : XmlPart = DSL.value text

        (*** define: Function-SingleText-YieldFrom ***)
        member _.YieldFrom(lines: seq<string>) =
            lines |> Seq.map (fun line -> DSL.value line) |> combineParts

    (*** define: Class-QualifiedIdentifier-InlineBuilder ***)
    (*** define: ImplicitConstructor-QualifiedIdentifier-``.ctor`` ***)
    type InlineBuilder<'Result>(finish: XmlPart -> 'Result) =
        inherit TextBuilder<'Result>(finish)
        (*** define: Function-SingleText-Yield ***)
        member _.Yield(InlinePart content) : XmlPart = content

        (*** define: Function-SingleText-YieldFrom ***)
        member _.YieldFrom(parts: seq<InlinePart>) =
            parts |> Seq.map (fun (InlinePart part) -> part) |> combineParts

    (*** define: Class-QualifiedIdentifier-FlowBuilder ***)
    (*** define: ImplicitConstructor-QualifiedIdentifier-``.ctor`` ***)
    type FlowBuilder<'Result>(finish: XmlPart -> 'Result) =
        inherit InlineBuilder<'Result>(finish)
        (*** define: Function-SingleText-Yield ***)
        member _.Yield(FlowPart content) : XmlPart = content

        (*** define: Function-SingleText-YieldFrom ***)
        member _.YieldFrom(parts: seq<FlowPart>) =
            parts |> Seq.map (fun (FlowPart part) -> part) |> combineParts

    (*** define: Class-QualifiedIdentifier-DocumentationBuilder ***)
    (*** define: ImplicitConstructor-QualifiedIdentifier-``.ctor`` ***)
    type DocumentationBuilder<'Result>(finish: XmlPart -> 'Result) =
        inherit PartsBuilder<'Result>(finish)
        (*** define: Function-SingleText-Yield ***)
        member _.Yield(SectionPart content) : XmlPart = content

        (*** define: Function-SingleText-YieldFrom ***)
        member _.YieldFrom(parts: seq<SectionPart>) =
            parts |> Seq.map (fun (SectionPart part) -> part) |> combineParts

    (*** define: Function-QualifiedIdentifier-inlineElement ***)
    let private inlineElement name =
        InlineBuilder(fun content -> InlinePart(element name [] content))

    (*** define: Function-QualifiedIdentifier-flowElement ***)
    let private flowElement name =
        InlineBuilder(fun content -> FlowPart(element name [] content))

    (*** define: Function-QualifiedIdentifier-section ***)
    let private section name =
        FlowBuilder(fun content -> SectionPart(element name [] content))

    (*** define: Function-QualifiedIdentifier-namedSection ***)
    let private namedSection elementName name =
        FlowBuilder(fun content -> SectionPart(element elementName [ DSL.attr "name" name ] content))

    (*** define: Function-QualifiedIdentifier-namedInline ***)
    let private namedInline elementName name =
        InlinePart(element elementName [ DSL.attr "name" name ] ElementBuilder.Empty)

    // Top-level XML documentation fragment.
    (*** define: Value-QualifiedIdentifier-comment ***)
    let comment = DocumentationBuilder<XmlPart>(id)
    (*** define: Function-QualifiedIdentifier-single ***)
    let single (SectionPart content) : XmlPart = content

    // General documentation; member and parameter documentation.
    (*** define: Value-QualifiedIdentifier-summary ***)
    let summary = section "summary"
    (*** define: Value-QualifiedIdentifier-remarks ***)
    let remarks = section "remarks"
    (*** define: Value-QualifiedIdentifier-returns ***)
    let returns = section "returns"
    (*** define: Function-QualifiedIdentifier-param ***)
    let param name = namedSection "param" name
    (*** define: Function-QualifiedIdentifier-paramref ***)
    let paramref name = namedInline "paramref" name

    (*** define: Function-QualifiedIdentifier-exception' ***)
    let exception' cref =
        FlowBuilder(fun content -> SectionPart(element "exception" [ DSL.attr "cref" cref ] content))

    (*** define: Value-QualifiedIdentifier-value ***)
    let value = section "value"

    // Inline and block formatting.
    (*** define: Value-QualifiedIdentifier-para ***)
    let para = flowElement "para"
    (*** define: Value-QualifiedIdentifier-c ***)
    let c = inlineElement "c"
    (*** define: Value-QualifiedIdentifier-tt ***)
    let tt = inlineElement "tt"
    (*** define: Value-QualifiedIdentifier-b ***)
    let b = inlineElement "b"
    (*** define: Value-QualifiedIdentifier-i ***)
    let i = inlineElement "i"
    (*** define: Value-QualifiedIdentifier-u ***)
    let u = inlineElement "u"
    (*** define: Value-QualifiedIdentifier-br ***)
    let br = InlinePart(emptyElement "br")
    (*** define: Value-QualifiedIdentifier-code ***)
    let code = TextBuilder(fun content -> FlowPart(element "code" [] content))
    (*** define: Value-QualifiedIdentifier-example ***)
    let example = section "example"

    // Lists. Strings become <item><description>...</description></item>.
    (*** define: Function-QualifiedIdentifier-describedItem ***)
    let private describedItem content =
        element "item" [] (element "description" [] content)

    (*** define: Union-QualifiedIdentifier-ListPiece ***)
    type ListPiece =
        private
        | ListKindSelection of ListKind
        | ListContent of XmlPart

    (*** define: Class-QualifiedIdentifier-ListBuilder ***)
    (*** define: ImplicitConstructor-QualifiedIdentifier-``.ctor`` ***)
    type ListBuilder(fixedKind: ListKind option) =
        (*** define: Function-SingleText-Zero ***)
        member _.Zero() : ListPiece list = []
        (*** define: Function-SingleText-Combine ***)
        (*** define: Value-TuplePattern-left ***)
        member _.Combine(left: ListPiece list, right: ListPiece list) = left @ right
        (*** define: Function-SingleText-Delay ***)
        member _.Delay(build: unit -> ListPiece list) = build ()
        (*** define: Function-SingleText-Yield ***)
        member _.Yield(ListTypeAttribute kind) = [ ListKindSelection kind ]

        (*** define: Function-SingleText-Yield ***)
        member _.Yield(text: string) =
            [ ListContent(describedItem (DSL.value text)) ]

        (*** define: Function-SingleText-Yield ***)
        member _.Yield(InlinePart content) = [ ListContent(describedItem content) ]
        (*** define: Function-SingleText-Yield ***)
        member _.Yield(FlowPart content) = [ ListContent(describedItem content) ]
        (*** define: Function-SingleText-Yield ***)
        member _.Yield(ListEntryPart content) = [ ListContent content ]

        (*** define: Function-SingleText-YieldFrom ***)
        member _.YieldFrom(entries: seq<ListEntryPart>) =
            entries
            |> Seq.map (fun (ListEntryPart content) -> ListContent content)
            |> Seq.toList

        (*** define: Function-SingleText-For ***)
        (*** define: Value-TuplePattern-values ***)
        member _.For(values: seq<'T>, body: 'T -> ListPiece list) =
            values |> Seq.collect body |> Seq.toList

        (*** define: Function-SingleText-Run ***)
        member _.Run(pieces: ListPiece list) : FlowPart =
            (*** define: Value-QualifiedIdentifier-selections ***)
            let selections =
                pieces
                |> List.choose (function
                    | ListKindSelection kind -> Some kind
                    | _ -> None)

            (*** define: Value-QualifiedIdentifier-kind ***)
            let kind =
                match fixedKind, selections with
                | Some kind, [] -> kind
                | Some _, _ -> invalidOp "The list kind is already fixed by its builder."
                | None, [ kind ] -> kind
                | None, [] -> invalidOp "list' requires an _type attribute."
                | None, _ -> invalidOp "A list must have exactly one _type attribute."

            (*** define: Value-QualifiedIdentifier-kindText ***)
            let kindText =
                match kind with
                | Bullet -> "bullet"
                | Number -> "number"
                | Table -> "table"

            (*** define: Value-QualifiedIdentifier-content ***)
            let content =
                pieces
                |> List.choose (function
                    | ListContent part -> Some part
                    | _ -> None)
                |> combineParts

            FlowPart(element "list" [ DSL.attr "type" kindText ] content)

    (*** define: Class-QualifiedIdentifier-ListEntryBuilder ***)
    (*** define: ImplicitConstructor-QualifiedIdentifier-``.ctor`` ***)
    type ListEntryBuilder(elementName: string) =
        inherit PartsBuilder<ListEntryPart>(fun content -> ListEntryPart(element elementName [] content))
        (*** define: Function-SingleText-Yield ***)
        member _.Yield(ListFieldPart content) : XmlPart = content

        (*** define: Function-SingleText-Yield ***)
        member _.Yield(text: string) : XmlPart =
            element "description" [] (DSL.value text)

        (*** define: Function-SingleText-Yield ***)
        member _.Yield(InlinePart content) : XmlPart = element "description" [] content
        (*** define: Function-SingleText-Yield ***)
        member _.Yield(FlowPart content) : XmlPart = element "description" [] content

        (*** define: Function-SingleText-YieldFrom ***)
        member _.YieldFrom(fields: seq<ListFieldPart>) =
            fields |> Seq.map (fun (ListFieldPart part) -> part) |> combineParts

    (*** define: Function-QualifiedIdentifier-listField ***)
    let private listField elementName =
        FlowBuilder(fun content -> ListFieldPart(element elementName [] content))

    (*** define: Value-QualifiedIdentifier-list' ***)
    let list' = ListBuilder(None)
    (*** define: Value-QualifiedIdentifier-bulletList ***)
    let bulletList = ListBuilder(Some Bullet)
    (*** define: Value-QualifiedIdentifier-numberedList ***)
    let numberedList = ListBuilder(Some Number)
    (*** define: Value-QualifiedIdentifier-tableList ***)
    let tableList = ListBuilder(Some Table)
    (*** define: Value-QualifiedIdentifier-listheader ***)
    let listheader = ListEntryBuilder("listheader")
    (*** define: Value-QualifiedIdentifier-item ***)
    let item = ListEntryBuilder("item")
    (*** define: Value-QualifiedIdentifier-term ***)
    let term = listField "term"
    (*** define: Value-QualifiedIdentifier-description ***)
    let description = listField "description"

    // References. Only a single _href, _cref, or (for see) _langword is accepted.
    (*** define: Union-QualifiedIdentifier-ReferenceKind ***)
    type ReferenceKind =
        private
        | CodeReference of string
        | WebReference of string
        | KeywordReference of string

    (*** define: Union-QualifiedIdentifier-ReferencePiece ***)
    type ReferencePiece =
        private
        | ReferenceTarget of ReferenceKind
        | ReferenceContent of XmlPart

    (*** define: Class-QualifiedIdentifier-ReferenceBuilder ***)
    (*** define: ImplicitConstructor-QualifiedIdentifier-``.ctor`` ***)
    type ReferenceBuilder<'Result>(elementName: string, finish: XmlPart -> 'Result) =
        (*** define: Function-SingleText-Zero ***)
        member _.Zero() : ReferencePiece list = []
        (*** define: Function-SingleText-Combine ***)
        (*** define: Value-TuplePattern-left ***)
        member _.Combine(left: ReferencePiece list, right: ReferencePiece list) = left @ right
        (*** define: Function-SingleText-Delay ***)
        member _.Delay(build: unit -> ReferencePiece list) = build ()

        (*** define: Function-SingleText-Yield ***)
        member _.Yield(CrefAttribute reference) =
            [ ReferenceTarget(CodeReference reference) ]

        (*** define: Function-SingleText-Yield ***)
        member _.Yield(HrefAttribute reference) =
            [ ReferenceTarget(WebReference reference) ]

        (*** define: Function-SingleText-Yield ***)
        member _.Yield(text: string) = [ ReferenceContent(DSL.value text) ]
        (*** define: Function-SingleText-Yield ***)
        member _.Yield(InlinePart content) = [ ReferenceContent content ]

        (*** define: Function-SingleText-YieldFrom ***)
        member _.YieldFrom(parts: seq<InlinePart>) =
            parts |> Seq.map (fun (InlinePart part) -> ReferenceContent part) |> Seq.toList

        (*** define: Function-SingleText-For ***)
        (*** define: Value-TuplePattern-values ***)
        member _.For(values: seq<'T>, body: 'T -> ReferencePiece list) =
            values |> Seq.collect body |> Seq.toList

        (*** define: Function-SingleText-Run ***)
        member _.Run(pieces: ReferencePiece list) : 'Result =
            (*** define: Value-QualifiedIdentifier-references ***)
            let references =
                pieces
                |> List.choose (function
                    | ReferenceTarget reference -> Some reference
                    | _ -> None)

            (*** define: Value-QualifiedIdentifier-reference ***)
            let reference =
                match references with
                | [ reference ] -> reference
                | [] -> invalidOp $"{elementName} requires exactly one reference attribute."
                | _ -> invalidOp $"{elementName} cannot contain multiple reference attributes."

            (*** define: Value-QualifiedIdentifier-attribute ***)
            let attribute =
                match reference with
                | CodeReference value -> DSL.attr "cref" value
                | WebReference value -> DSL.attr "href" value
                | KeywordReference value -> DSL.attr "langword" value

            (*** define: Value-QualifiedIdentifier-content ***)
            let content =
                pieces
                |> List.choose (function
                    | ReferenceContent part -> Some part
                    | _ -> None)
                |> combineParts

            finish (element elementName [ attribute ] content)

    (*** define: Class-QualifiedIdentifier-SeeBuilder ***)
    (*** define: ImplicitConstructor-QualifiedIdentifier-``.ctor`` ***)
    type SeeBuilder() =
        inherit ReferenceBuilder<InlinePart>("see", InlinePart)

        (*** define: Function-SingleText-Yield ***)
        member _.Yield(LangwordAttribute keyword) =
            [ ReferenceTarget(KeywordReference keyword) ]

    (*** define: Class-QualifiedIdentifier-SeeAlsoBuilder ***)
    (*** define: ImplicitConstructor-QualifiedIdentifier-``.ctor`` ***)
    type SeeAlsoBuilder() =
        inherit ReferenceBuilder<SectionPart>("seealso", SectionPart)

    (*** define: Value-QualifiedIdentifier-see ***)
    let see = SeeBuilder()
    (*** define: Value-QualifiedIdentifier-seealso ***)
    let seealso = SeeAlsoBuilder()

    (*** define: Function-QualifiedIdentifier-a ***)
    let a href =
        InlineBuilder(fun content -> InlinePart(element "a" [ DSL.attr "href" href ] content))

    // Documentation reuse.
    (*** define: Union-QualifiedIdentifier-InheritdocPiece ***)
    type InheritdocPiece =
        private
        | InheritdocReference of string
        | InheritdocPath of string

    (*** define: Class-QualifiedIdentifier-InheritdocBuilder ***)
    (*** define: ImplicitConstructor-QualifiedIdentifier-``.ctor`` ***)
    type InheritdocBuilder() =
        (*** define: Function-SingleText-Zero ***)
        member _.Zero() : InheritdocPiece list = []
        (*** define: Function-SingleText-Combine ***)
        (*** define: Value-TuplePattern-left ***)
        member _.Combine(left: InheritdocPiece list, right: InheritdocPiece list) = left @ right
        (*** define: Function-SingleText-Delay ***)
        member _.Delay(build: unit -> InheritdocPiece list) = build ()
        (*** define: Function-SingleText-Yield ***)
        member _.Yield(CrefAttribute reference) = [ InheritdocReference reference ]
        (*** define: Function-SingleText-Yield ***)
        member _.Yield(PathAttribute path) = [ InheritdocPath path ]

        (*** define: Function-SingleText-Run ***)
        member _.Run(pieces: InheritdocPiece list) : SectionPart =
            (*** define: Value-QualifiedIdentifier-references ***)
            let references =
                pieces
                |> List.choose (function
                    | InheritdocReference value -> Some value
                    | _ -> None)

            (*** define: Value-QualifiedIdentifier-paths ***)
            let paths =
                pieces
                |> List.choose (function
                    | InheritdocPath value -> Some value
                    | _ -> None)

            if List.length references > 1 || List.length paths > 1 then
                invalidOp "inheritdoc accepts at most one _cref and one _path."

            (*** define: Value-QualifiedIdentifier-attributes ***)
            let attributes =
                [ for value in references do
                      yield DSL.attr "cref" value
                  for value in paths do
                      yield DSL.attr "path" value ]

            SectionPart(element "inheritdoc" attributes ElementBuilder.Empty)

    (*** define: Value-QualifiedIdentifier-inheritdoc ***)
    let inheritdoc = InheritdocBuilder()

    (*** define: Function-QualifiedIdentifier-include' ***)
    let include' file path =
        SectionPart(element "include" [ DSL.attr "file" file; DSL.attr "path" path ] ElementBuilder.Empty)

    // Generic parameters and other .NET tags.
    (*** define: Function-QualifiedIdentifier-typeparam ***)
    let typeparam name = namedSection "typeparam" name
    (*** define: Function-QualifiedIdentifier-typeparamref ***)
    let typeparamref name = namedInline "typeparamref" name

    (*** define: Function-QualifiedIdentifier-permission ***)
    let permission cref =
        FlowBuilder(fun content -> SectionPart(element "permission" [ DSL.attr "cref" cref ] content))

    (*** define: Value-QualifiedIdentifier-safety ***)
    let safety = section "safety"

    // FSharp.Formatting extensions.
    (*** define: Value-QualifiedIdentifier-namespacedoc ***)
    let namespacedoc =
        DocumentationBuilder(fun content -> SectionPart(element "namespacedoc" [] content))

    (*** define: Value-QualifiedIdentifier-exclude ***)
    let exclude = SectionPart(emptyElement "exclude")

    (*** define: Union-QualifiedIdentifier-CategoryPiece ***)
    type CategoryPiece =
        private
        | CategoryIndex of int
        | CategoryContent of XmlPart

    (*** define: Class-QualifiedIdentifier-CategoryBuilder ***)
    (*** define: ImplicitConstructor-QualifiedIdentifier-``.ctor`` ***)
    type CategoryBuilder() =
        (*** define: Function-SingleText-Zero ***)
        member _.Zero() : CategoryPiece list = []
        (*** define: Function-SingleText-Combine ***)
        (*** define: Value-TuplePattern-left ***)
        member _.Combine(left: CategoryPiece list, right: CategoryPiece list) = left @ right
        (*** define: Function-SingleText-Delay ***)
        member _.Delay(build: unit -> CategoryPiece list) = build ()
        (*** define: Function-SingleText-Yield ***)
        member _.Yield(IndexAttribute index) = [ CategoryIndex index ]
        (*** define: Function-SingleText-Yield ***)
        member _.Yield(text: string) = [ CategoryContent(DSL.value text) ]
        (*** define: Function-SingleText-Yield ***)
        member _.Yield(InlinePart content) = [ CategoryContent content ]

        (*** define: Function-SingleText-Run ***)
        member _.Run(pieces: CategoryPiece list) : SectionPart =
            (*** define: Value-QualifiedIdentifier-indexes ***)
            let indexes =
                pieces
                |> List.choose (function
                    | CategoryIndex value -> Some value
                    | _ -> None)

            (*** define: Value-QualifiedIdentifier-attributes ***)
            let attributes =
                match indexes with
                | [] -> []
                | [ index ] -> [ DSL.attr "index" index ]
                | _ -> invalidOp "category accepts at most one _index attribute."

            (*** define: Value-QualifiedIdentifier-content ***)
            let content =
                pieces
                |> List.choose (function
                    | CategoryContent part -> Some part
                    | _ -> None)
                |> combineParts

            SectionPart(element "category" attributes content)

    (*** define: Value-QualifiedIdentifier-category ***)
    let category = CategoryBuilder()

module markdownAuthoring =
    (*** define: Union-QualifiedIdentifier-ATXHeading ***)
    type ATXHeading =
        | H1
        | H2
        | H3
        | H4
        | H5
        | H6

    (*** define: Union-QualifiedIdentifier-BulletMarker ***)
    type BulletMarker =
        | Hyphen
        | Plus
        | Asterisk

    (*** define: Union-QualifiedIdentifier-OrderedDelimiter ***)
    type OrderedDelimiter =
        | Period
        | Parenthesis

    (*** define: Union-QualifiedIdentifier-ListMarker ***)
    type ListMarker =
        | Unordered of BulletMarker
        | Ordered of int * OrderedDelimiter

    (*** define: Union-QualifiedIdentifier-ListSpacing ***)
    type ListSpacing =
        | Tight
        | Loose

    (*** define: Union-QualifiedIdentifier-CodeFenceMarker ***)
    type CodeFenceMarker =
        | Backtick
        | Tilde

    // Keep list items distinct from ordinary blocks.
    (*** define: Union-QualifiedIdentifier-MarkdownListItem ***)
    type MarkdownListItem = private MarkdownListItem of ListItemBlock

    (*** define: Union-QualifiedIdentifier-MarkdownListInstruction ***)
    type MarkdownListInstruction =
        | NewItem of Block
        | ExplicitItem of MarkdownListItem
        | NestedList of ListBlock


    (*** define: Class-QualifiedIdentifier-MarkdownListBuilder ***)
    (*** define: ImplicitConstructor-QualifiedIdentifier-``.ctor`` ***)
    type MarkdownListBuilder(construct: MarkdownListInstruction list -> ListBlock) =

        (*** define: Function-SingleText-Yield ***)
        member _.Yield(text: string) =
            (*** define: Value-QualifiedIdentifier-paragraph ***)
            let paragraph = ParagraphBlock()
            (*** define: Value-QualifiedIdentifier-content ***)
            let content = ContainerInline()

            content.AppendChild(LiteralInline(text)) |> ignore
            paragraph.Inline <- content

            [ NewItem(paragraph :> Block) ]

        (*** define: Function-SingleText-Yield ***)
        member _.Yield(block: Block) = [ NewItem block ]

        (*** define: Function-SingleText-Yield ***)
        member _.Yield(item: MarkdownListItem) = [ ExplicitItem item ]

        (*** define: Function-SingleText-Yield ***)
        member _.Yield(nested: ListBlock) = [ NestedList nested ]

        (*** define: Function-SingleText-Zero ***)
        member _.Zero() = []

        (*** define: Function-SingleText-Combine ***)
        (*** define: Value-TuplePattern-left ***)
        member _.Combine(left, right) = left @ right

        (*** define: Function-SingleText-Delay ***)
        member _.Delay(build: unit -> MarkdownListInstruction list) = build ()

        (*** define: Function-SingleText-Run ***)
        member _.Run(instructions: MarkdownListInstruction list) = construct instructions
    // Reusable computation-expression infrastructure

    (*** define: Class-QualifiedIdentifier-MarkdownChildrenBuilder ***)
    (*** define: ImplicitConstructor-QualifiedIdentifier-``.ctor`` ***)
    type MarkdownChildrenBuilder<'Child, 'Result>(construct: 'Child list -> 'Result) =

        (*** define: Function-SingleText-Yield ***)
        member _.Yield(child: 'Child) = [ child ]

        (*** define: Function-SingleText-YieldFrom ***)
        member _.YieldFrom(children: seq<'Child>) = List.ofSeq children

        (*** define: Function-SingleText-Zero ***)
        member _.Zero() = []

        (*** define: Function-SingleText-Combine ***)
        (*** define: Value-TuplePattern-left ***)
        member _.Combine(left, right) = left @ right

        (*** define: Function-SingleText-Delay ***)
        member _.Delay(build: unit -> 'Child list) = build ()

        (*** define: Function-SingleText-Run ***)
        member _.Run(children: 'Child list) = construct children


    (*** define: Class-QualifiedIdentifier-MarkdownInlineBuilder ***)
    (*** define: ImplicitConstructor-QualifiedIdentifier-``.ctor`` ***)
    type MarkdownInlineBuilder<'Result>(construct: Inline list -> 'Result) =

        inherit MarkdownChildrenBuilder<Inline, 'Result>(construct)

        (*** define: Function-SingleText-Yield ***)
        member _.Yield(text: string) : Inline list = [ LiteralInline(text) :> Inline ]


    (*** define: Class-QualifiedIdentifier-MarkdownBlockBuilder ***)
    (*** define: ImplicitConstructor-QualifiedIdentifier-``.ctor`` ***)
    type MarkdownBlockBuilder<'Result>(construct: Block list -> 'Result) =

        inherit MarkdownChildrenBuilder<Block, 'Result>(construct)

    module markdownDocumentation =

        // Internal Markdig construction

        (*** define: Function-QualifiedIdentifier-appendInlines ***)
        let private appendInlines (container: ContainerInline) (children: Inline list) =

            for child in children do
                container.AppendChild(child) |> ignore

        (*** define: Function-QualifiedIdentifier-inlineContainer ***)
        let private inlineContainer children =
            (*** define: Value-QualifiedIdentifier-container ***)
            let container = ContainerInline()
            appendInlines container children
            container

        (*** define: Function-QualifiedIdentifier-appendBlocks ***)
        let private appendBlocks (container: ContainerBlock) (children: Block list) =

            for child in children do
                container.Add(child)

        (*** define: Function-QualifiedIdentifier-setRawLines ***)
        let private setRawLines (block: LeafBlock) (text: string) =
            (*** define: Value-QualifiedIdentifier-normalized ***)
            let normalized = text.Replace("\r\n", "\n").Replace('\r', '\n')

            (*** define: Value-QualifiedIdentifier-parts ***)
            let parts = normalized.Split([| '\n' |], StringSplitOptions.None)

            (*** define: Value-QualifiedIdentifier-count ***)
            let count =
                if normalized.EndsWith("\n", StringComparison.Ordinal) then
                    parts.Length - 1
                else
                    parts.Length

            (*** define: Value-QualifiedIdentifier-lines ***)
            let mutable lines = StringLineGroup(max 1 count)

            for index in 0 .. count - 1 do
                lines.Add(StringSlice(parts.[index]))

            block.Lines <- lines



        // Headings

        (*** define: Function-QualifiedIdentifier-heading ***)
        let heading (level: ATXHeading) =
            MarkdownInlineBuilder<Block>(fun children ->
                (*** define: Value-QualifiedIdentifier-node ***)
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

        (*** define: Value-QualifiedIdentifier-h1 ***)
        let h1 = heading H1
        (*** define: Value-QualifiedIdentifier-h2 ***)
        let h2 = heading H2
        (*** define: Value-QualifiedIdentifier-h3 ***)
        let h3 = heading H3
        (*** define: Value-QualifiedIdentifier-h4 ***)
        let h4 = heading H4
        (*** define: Value-QualifiedIdentifier-h5 ***)
        let h5 = heading H5
        (*** define: Value-QualifiedIdentifier-h6 ***)
        let h6 = heading H6


        // Paragraphs

        (*** define: Value-QualifiedIdentifier-paragraph ***)
        let paragraph =
            MarkdownInlineBuilder<Block>(fun children ->
                (*** define: Value-QualifiedIdentifier-node ***)
                let node = ParagraphBlock()
                node.Inline <- inlineContainer children
                node :> Block)


        // Emphasis

        (*** define: Function-QualifiedIdentifier-emphasisBuilder ***)
        let private emphasisBuilder count =
            MarkdownInlineBuilder<Inline>(fun children ->
                (*** define: Value-QualifiedIdentifier-node ***)
                let node = EmphasisInline()
                node.DelimiterChar <- '*'
                node.DelimiterCount <- count

                appendInlines node children
                node :> Inline)

        (*** define: Value-QualifiedIdentifier-emphasis ***)
        let emphasis = emphasisBuilder 1
        (*** define: Value-QualifiedIdentifier-strong ***)
        let strong = emphasisBuilder 2


        // Inline leaf constructs

        (*** define: Function-QualifiedIdentifier-codeSpan ***)
        let codeSpan (value: string) : Inline =
            (*** define: Value-QualifiedIdentifier-node ***)
            let node = CodeInline(value)
            node.Delimiter <- '`'
            node.DelimiterCount <- 1
            node :> Inline

        (*** define: Function-QualifiedIdentifier-softBreak ***)
        let softBreak () : Inline =
            (*** define: Value-QualifiedIdentifier-node ***)
            let node = LineBreakInline()
            node.IsHard <- false
            node :> Inline

        (*** define: Function-QualifiedIdentifier-hardBreak ***)
        let hardBreak () : Inline =
            (*** define: Value-QualifiedIdentifier-node ***)
            let node = LineBreakInline()
            node.IsHard <- true
            node.IsBackslash <- true
            node :> Inline

        (*** define: Function-QualifiedIdentifier-htmlInlineText ***)
        let htmlInlineText (html: string) : Inline = HtmlInline(html) :> Inline


        (*** define: Value-QualifiedIdentifier-htmlInline ***)
        let htmlInline =
            MarkdownChildrenBuilder<FSharp.ViewEngine.HtmlElement, Inline>(fun elements ->
                elements
                |> List.map FSharp.ViewEngine.Render.toString
                |> String.concat ""
                |> htmlInlineText)

        (*** define: Function-QualifiedIdentifier-autolink ***)
        let autolink (url: string) : Inline = AutolinkInline(url) :> Inline

        (*** define: Function-QualifiedIdentifier-emailLink ***)
        let emailLink (address: string) : Inline =
            (*** define: Value-QualifiedIdentifier-node ***)
            let node = AutolinkInline(address)
            node.IsEmail <- true
            node :> Inline


        // Links and images

        (*** define: Function-QualifiedIdentifier-linkBuilder ***)
        let private linkBuilder (isImage: bool) (url: string) (title: string option) =

            MarkdownInlineBuilder<Inline>(fun children ->
                (*** define: Value-QualifiedIdentifier-node ***)
                let node = LinkInline()
                node.IsImage <- isImage
                node.Url <- url

                title |> Option.iter (fun value -> node.Title <- value)

                appendInlines node children
                node :> Inline)

        (*** define: Function-QualifiedIdentifier-link ***)
        let link url = linkBuilder false url None
        (*** define: Function-QualifiedIdentifier-titledLink ***)
        let titledLink url title = linkBuilder false url (Some title)

        (*** define: Function-QualifiedIdentifier-image ***)
        let image url = linkBuilder true url None
        (*** define: Function-QualifiedIdentifier-titledImage ***)
        let titledImage url title = linkBuilder true url (Some title)

        (*** define: Function-QualifiedIdentifier-referenceLink ***)
        let referenceLink (label: string) =
            MarkdownInlineBuilder<Inline>(fun children ->
                (*** define: Value-QualifiedIdentifier-node ***)
                let node = LinkInline()
                node.Label <- label
                appendInlines node children
                node :> Inline)

        (*** define: Function-QualifiedIdentifier-referenceDefinition ***)
        let referenceDefinition label url : Block =
            LinkReferenceDefinition(label, url, null) :> Block


        // Block quotations

        (*** define: Value-QualifiedIdentifier-quote ***)
        let quote =
            MarkdownBlockBuilder<Block>(fun children ->
                (*** define: Value-QualifiedIdentifier-node ***)
                let node = QuoteBlock(QuoteBlockParser())
                node.QuoteChar <- '>'
                appendBlocks node children
                node :> Block)


        // Thematic breaks

        (*** define: Function-QualifiedIdentifier-thematicBreak ***)
        let thematicBreak () : Block =
            (*** define: Value-QualifiedIdentifier-node ***)
            let node = ThematicBreakBlock(ThematicBreakParser())
            node.ThematicChar <- '-'
            node.ThematicCharCount <- 3
            node :> Block


        // Code blocks

        (*** define: Function-QualifiedIdentifier-fencedCodeWith ***)
        let fencedCodeWith marker language source : Block =
            (*** define: Value-QualifiedIdentifier-node ***)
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

        (*** define: Function-QualifiedIdentifier-fencedCode ***)
        let fencedCode language source = fencedCodeWith Backtick language source


        // Raw HTML blocks

        (*** define: Function-QualifiedIdentifier-htmlBlockText ***)
        let htmlBlockText (html: string) : Block =
            (*** define: Value-QualifiedIdentifier-node ***)
            let node = HtmlBlock(HtmlBlockParser())
            setRawLines node html
            node :> Block

        (*** define: Value-QualifiedIdentifier-htmlBlock ***)
        let htmlBlock =
            MarkdownChildrenBuilder<FSharp.ViewEngine.HtmlElement, Block>(fun elements ->
                elements
                |> List.map FSharp.ViewEngine.Render.toString
                |> String.concat "\n"
                |> htmlBlockText)
        // Lists and list items

        (*** define: Value-QualifiedIdentifier-listItem ***)
        let listItem =
            MarkdownBlockBuilder<MarkdownListItem>(fun children ->
                (*** define: Value-QualifiedIdentifier-node ***)
                let node = ListItemBlock(ListBlockParser())
                appendBlocks node children
                MarkdownListItem node)


        (*** define: Function-QualifiedIdentifier-list ***)
        (*** define: Value-TuplePattern-startNumber ***)
        let list (marker: ListMarker) (spacing: ListSpacing) =
            MarkdownListBuilder(fun instructions ->
                (*** define: Value-QualifiedIdentifier-node ***)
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

                (*** define: Value-QualifiedIdentifier-currentItem ***)
                let mutable currentItem: ListItemBlock option = None

                for instruction in instructions do
                    match instruction with
                    | NewItem block ->
                        (*** define: Value-QualifiedIdentifier-item ***)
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

        (*** define: Value-QualifiedIdentifier-bulletList ***)
        let bulletList = list (Unordered Hyphen) Tight
        (*** define: Value-QualifiedIdentifier-numberedList ***)
        let numberedList = list (Ordered(1, Period)) Tight

        (*** define: Value-QualifiedIdentifier-looseBulletList ***)
        let looseBulletList = list (Unordered Hyphen) Loose
        (*** define: Value-QualifiedIdentifier-looseNumberedList ***)
        let looseNumberedList = list (Ordered(1, Period)) Loose


        // Document root

        (*** define: Value-QualifiedIdentifier-document ***)
        let document =
            MarkdownBlockBuilder<MarkdownDocument>(fun children ->
                (*** define: Value-QualifiedIdentifier-node ***)
                let node = MarkdownDocument()
                appendBlocks node children
                node)



(*** define: Class-QualifiedIdentifier-MarkdownDocument ***)
type MarkdownDocument with
    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-asString ***)
    member this.asString =
        (*** define: Value-QualifiedIdentifier-writer ***)
        use writer = new StringWriter()
        (*** define: Value-QualifiedIdentifier-renderer ***)
        let renderer = NormalizeRenderer(writer)
        renderer.Render(this) |> ignore
        writer.ToString()

module FSharpSource =
    (*** define: Value-QualifiedIdentifier-TypeChecker ***)
    let TypeChecker = FSharpChecker.Create(keepAssemblyContents = true)

(*** define: Class-QualifiedIdentifier-Oak ***)
type Oak with

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-fantomasText ***)
    member this.fantomasText = CodeFormatter.FormatOakAsync(this) |> Async.RunSynchronously

(*** define: Interface-QualifiedIdentifier-Node ***)
type SyntaxOak.Node with
    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-DescendantsAndSelf ***)
    member this.DescendantsAndSelf =
        seq {
            yield this

            for child in this.Children do
                yield! child.DescendantsAndSelf
        }
        |> Seq.distinct

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-hasXmlDocProperty ***)
    member this.hasXmlDocProperty =
        (this.GetType().GetProperty("XmlDoc") |> Option.ofObj).IsSome

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-hasPrecedingComment ***)
    member this.hasPrecedingComment =
        this.ContentBefore
        |> Seq.exists (fun trivia ->
            match trivia.Content with
            | TriviaContent.BlockComment _
            | TriviaContent.CommentOnSingleLine _
            | TriviaContent.CommentOnSingleLineWithLeadingNewlines _ -> true
            | _ -> false)

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-hasXmlDocumentation ***)
    member this.hasXmlDocumentation =
        match this.GetType().GetProperty("XmlDoc") with
        | null -> false
        | property -> not (isNull (property.GetValue(this)))

(*** define: Record-QualifiedIdentifier-SymbolOccurrence ***)
type SymbolOccurrence =
    {
      (*** define: RecordField-Field-symbolNode ***)
      symbolNode: SyntaxOak.Node
      (*** define: RecordField-Field-symbolUse ***)
      symbolUse: FSharpSymbolUse
      (*** define: RecordField-Field-semanticReferent ***)
      semanticReferent: SemanticReferent
      (*** define: RecordField-Field-pragmaticContext ***)
      pragmaticContext: PragmaticContext
      (*** define: RecordField-Field-syntacticRole ***)
      syntacticRole: SyntacticRole }

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-range ***)
    member this.range = this.symbolUse.Range
    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-symbol ***)
    member this.symbol = this.symbolUse.Symbol
    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-displayName ***)
    member this.displayName = this.symbol.DisplayName

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-commandName ***)
    member this.commandName =
        $"{this.semanticReferent.ToString()}-{this.syntacticRole.ToString()}-{this.displayName}"

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryXmlDocSig ***)
    member this.tryXmlDocSig =
        match this.symbol with
        | :? FSharpEntity as symbol when not (String.IsNullOrWhiteSpace symbol.XmlDocSig) -> Some symbol.XmlDocSig
        | :? FSharpUnionCase as symbol when not (String.IsNullOrWhiteSpace symbol.XmlDocSig) -> Some symbol.XmlDocSig
        | :? FSharpField as symbol when not (String.IsNullOrWhiteSpace symbol.XmlDocSig) -> Some symbol.XmlDocSig
        | :? FSharpMemberOrFunctionOrValue as symbol when not (String.IsNullOrWhiteSpace symbol.XmlDocSig) ->
            Some symbol.XmlDocSig
        | :? FSharpParameter as symbol -> None // symbol.XmlDocSig
        | :? FSharpGenericParameter as symbol -> None // symbol.XmlDocSig
        | :? FSharpStaticParameter as symbol -> None // symbol.XmlDocSig
        | :? FSharpGenericParameterMemberConstraint as symbol -> None // symbol.XmlDocSig
        | :? FSharpActivePatternCase as symbol when not (String.IsNullOrWhiteSpace symbol.XmlDocSig) ->
            Some symbol.XmlDocSig
        | _ -> None


    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryEntity ***)
    member this.tryEntity =
        try
            Some(this.symbol :?> FSharpEntity)
        with _ ->
            None

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryMember ***)
    member this.tryMember =
        match this.symbol with
        | :? FSharpMemberOrFunctionOrValue as memberSymbol when memberSymbol.IsMember -> Some memberSymbol
        | _ -> None

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryFunction ***)
    member this.tryFunction =
        match this.symbol with
        | :? FSharpMemberOrFunctionOrValue as functionSymbol when functionSymbol.IsFunction -> Some functionSymbol
        | _ -> None

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryValue ***)
    member this.tryValue =
        match this.symbol with
        | :? FSharpMemberOrFunctionOrValue as valueSymbol when valueSymbol.IsValue -> Some valueSymbol
        | _ -> None

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryMembers ***)
    member this.tryMembers =
        match this.tryEntity with
        | Some entity ->
            entity.MembersFunctionsAndValues
            |> Seq.cast<FSharpMemberOrFunctionOrValue>
            |> Seq.filter (fun symbol -> symbol.IsMember)
        | None -> Seq.empty

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryInstanceMembers ***)
    member this.tryInstanceMembers =
        this.tryMembers |> Seq.filter (fun symbol -> symbol.IsInstanceMember)

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryStaticMembers ***)
    member this.tryStaticMembers =
        this.tryMembers |> Seq.filter (fun symbol -> not symbol.IsInstanceMember)

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryConstructors ***)
    member this.tryConstructors =
        this.tryMembers |> Seq.filter (fun symbol -> symbol.IsConstructor)

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryImplicitConstructors ***)
    member this.tryImplicitConstructors =
        this.tryConstructors |> Seq.filter (fun symbol -> symbol.IsImplicitConstructor)

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryImplicitConstructor ***)
    member this.tryImplicitConstructor =
        if this.tryImplicitConstructors.Count() = 0 then
            None
        else
            this.tryImplicitConstructors |> Seq.head |> Some

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryParameters ***)
    member this.tryParameters =
        match this.symbol with
        | :? FSharpMemberOrFunctionOrValue as functionOrMember ->
            functionOrMember.CurriedParameterGroups |> Seq.collect id
        | _ -> Seq.empty

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryFunctions ***)
    member this.tryFunctions =
        match this.tryEntity with
        | Some entity ->
            entity.MembersFunctionsAndValues
            |> Seq.cast<FSharpMemberOrFunctionOrValue>
            |> Seq.filter (fun symbol -> symbol.IsFunction)
        | None -> Seq.empty

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryValues ***)
    member this.tryValues =
        match this.tryEntity with
        | Some entity ->
            entity.MembersFunctionsAndValues
            |> Seq.cast<FSharpMemberOrFunctionOrValue>
            |> Seq.filter (fun symbol -> symbol.IsValue)
        | None -> Seq.empty

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryProperties ***)
    member this.tryProperties =
        match this.tryEntity with
        | Some entity ->
            entity.MembersFunctionsAndValues
            |> Seq.cast<FSharpMemberOrFunctionOrValue>
            |> Seq.filter (fun symbol -> symbol.IsProperty)
        | None -> Seq.empty

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryMethods ***)
    member this.tryMethods =
        match this.tryEntity with
        | Some entity ->
            entity.MembersFunctionsAndValues
            |> Seq.cast<FSharpMemberOrFunctionOrValue>
            |> Seq.filter (fun symbol -> symbol.IsMethod)
        | None -> Seq.empty

(*** define: Union-QualifiedIdentifier-PragmaticContext ***)
and [<RequireQualifiedAccess>] PragmaticContext =
    | Use
    | Attribute
    | ComputationExpression
    | BindingDefinition
    | DispatchSlotImplementation
    | OpenStatement
    | Pattern
    | UseInType
    | Unknown

    (*** define: Function-QualifiedIdentifier-ofSymbolUse ***)
    static member ofSymbolUse(symbolUse: FSharpSymbolUse) =
        match symbolUse with
        | _ when symbolUse.IsFromAttribute -> PragmaticContext.Attribute
        | _ when symbolUse.IsFromComputationExpression -> PragmaticContext.ComputationExpression
        | _ when symbolUse.IsFromDefinition -> PragmaticContext.BindingDefinition
        | _ when symbolUse.IsFromDispatchSlotImplementation -> PragmaticContext.DispatchSlotImplementation
        | _ when symbolUse.IsFromOpenStatement -> PragmaticContext.OpenStatement
        | _ when symbolUse.IsFromPattern -> PragmaticContext.Pattern
        | _ when symbolUse.IsFromType -> PragmaticContext.UseInType
        | _ when symbolUse.IsFromUse -> PragmaticContext.Use
        | _ -> PragmaticContext.Unknown

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-chooser ***)
    member this.chooser(occurrence: SymbolOccurrence) =
        if occurrence.pragmaticContext = this then
            Some occurrence
        else
            None

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-chooser ***)
    member this.chooser(symbolUse: FSharpSymbolUse) =
        match this with
        | PragmaticContext.Attribute when symbolUse.IsFromAttribute -> Some symbolUse
        | PragmaticContext.ComputationExpression when symbolUse.IsFromComputationExpression -> Some symbolUse
        | PragmaticContext.BindingDefinition when symbolUse.IsFromDefinition -> Some symbolUse
        | PragmaticContext.DispatchSlotImplementation when symbolUse.IsFromDispatchSlotImplementation -> Some symbolUse
        | PragmaticContext.OpenStatement when symbolUse.IsFromOpenStatement -> Some symbolUse
        | PragmaticContext.Pattern when symbolUse.IsFromPattern -> Some symbolUse
        | PragmaticContext.UseInType when symbolUse.IsFromType -> Some symbolUse
        | PragmaticContext.Use when symbolUse.IsFromUse -> Some symbolUse
        | _ -> None


(*** define: Union-QualifiedIdentifier-SemanticReferent ***)
and [<RequireQualifiedAccess>] SemanticReferent =

    // Namespaces and modules
    | Namespace
    | Module

    // Type declarations
    | Class
    | Struct
    | Interface
    | Record
    | Union
    | Enum
    | Delegate
    | Exception
    | TypeAbbreviation
    | Measure
    | OtherEntity

    // Discriminated union cases
    | UnionCase

    // Fields
    | Field
    | RecordField
    | AnonymousRecordField
    | UnionCaseField
    | EnumCase

    // Constructors
    | Constructor
    | ImplicitConstructor

    // Members
    | Member
    | Method
    | Property
    | Event
    | ExtensionMethod
    | ExtensionProperty

    // Functions and values
    | Function
    | Value
    | ActivePattern
    | OtherMember

    // Parameters
    | Parameter
    | GenericParameter
    | StaticallyResolvedTypeParameter
    | MeasureParameter
    | StaticParameter

    // Generic constraints
    | GenericMemberConstraint

    // Active pattern cases
    | ActivePatternCase

    // Unrecognized compiler symbols
    | Other

    (*** define: Function-QualifiedIdentifier-ofSymbol ***)
    static member ofSymbol(symbol: FSharpSymbol) =
        match symbol with
        | :? FSharpEntity as entity when entity.IsNamespace -> SemanticReferent.Namespace
        | :? FSharpEntity as entity when entity.IsFSharpModule -> SemanticReferent.Module
        | :? FSharpEntity as entity when entity.IsFSharpExceptionDeclaration -> SemanticReferent.Exception
        | :? FSharpEntity as entity when entity.IsMeasure -> SemanticReferent.Measure
        | :? FSharpEntity as entity when entity.IsFSharpAbbreviation -> SemanticReferent.TypeAbbreviation
        | :? FSharpEntity as entity when entity.IsFSharpRecord -> SemanticReferent.Record
        | :? FSharpEntity as entity when entity.IsFSharpUnion -> SemanticReferent.Union
        | :? FSharpEntity as entity when entity.IsEnum -> SemanticReferent.Enum
        | :? FSharpEntity as entity when entity.IsDelegate -> SemanticReferent.Delegate
        | :? FSharpEntity as entity when entity.IsInterface -> SemanticReferent.Interface
        | :? FSharpEntity as entity when entity.IsValueType -> SemanticReferent.Struct
        | :? FSharpEntity as entity when entity.IsClass -> SemanticReferent.Class
        | :? FSharpEntity as entity -> SemanticReferent.OtherEntity

        | :? FSharpUnionCase as unionCase -> SemanticReferent.UnionCase

        | :? FSharpField as field when field.IsAnonRecordField -> SemanticReferent.AnonymousRecordField
        | :? FSharpField as field when field.IsUnionCaseField -> SemanticReferent.UnionCaseField
        | :? FSharpField as field when field.DeclaringEntity |> Option.exists (fun entity -> entity.IsEnum) ->
            SemanticReferent.EnumCase
        | :? FSharpField as field when field.DeclaringEntity |> Option.exists (fun entity -> entity.IsFSharpRecord) ->
            SemanticReferent.RecordField
        | :? FSharpField as field -> SemanticReferent.Field

        | :? FSharpMemberOrFunctionOrValue as memberOrFunctionOrValue when memberOrFunctionOrValue.IsImplicitConstructor ->
            SemanticReferent.ImplicitConstructor
        | :? FSharpMemberOrFunctionOrValue as memberOrFunctionOrValue when memberOrFunctionOrValue.IsConstructor ->
            SemanticReferent.Constructor
        | :? FSharpMemberOrFunctionOrValue as memberOrFunctionOrValue when memberOrFunctionOrValue.IsEvent ->
            SemanticReferent.Event
        | :? FSharpMemberOrFunctionOrValue as memberOrFunctionOrValue when
            memberOrFunctionOrValue.IsExtensionMember && memberOrFunctionOrValue.IsProperty
            ->
            SemanticReferent.ExtensionProperty
        | :? FSharpMemberOrFunctionOrValue as memberOrFunctionOrValue when
            memberOrFunctionOrValue.IsExtensionMember && memberOrFunctionOrValue.IsMethod
            ->
            SemanticReferent.ExtensionMethod
        | :? FSharpMemberOrFunctionOrValue as memberOrFunctionOrValue when memberOrFunctionOrValue.IsProperty ->
            SemanticReferent.Property
        | :? FSharpMemberOrFunctionOrValue as memberOrFunctionOrValue when memberOrFunctionOrValue.IsMethod ->
            SemanticReferent.Method
        | :? FSharpMemberOrFunctionOrValue as memberOrFunctionOrValue when memberOrFunctionOrValue.IsActivePattern ->
            SemanticReferent.ActivePattern
        | :? FSharpMemberOrFunctionOrValue as memberOrFunctionOrValue when memberOrFunctionOrValue.IsFunction ->
            SemanticReferent.Function
        | :? FSharpMemberOrFunctionOrValue as memberOrFunctionOrValue when memberOrFunctionOrValue.IsValue ->
            SemanticReferent.Value
        | :? FSharpMemberOrFunctionOrValue as memberOrFunctionOrValue when memberOrFunctionOrValue.IsMember ->
            SemanticReferent.Member
        | :? FSharpMemberOrFunctionOrValue as memberOrFunctionOrValue -> SemanticReferent.OtherMember

        | :? FSharpParameter as parameter -> SemanticReferent.Parameter

        | :? FSharpGenericParameter as parameter when parameter.IsMeasure -> SemanticReferent.MeasureParameter
        | :? FSharpGenericParameter as parameter when parameter.IsSolveAtCompileTime ->
            SemanticReferent.StaticallyResolvedTypeParameter
        | :? FSharpGenericParameter as parameter -> SemanticReferent.GenericParameter

        | :? FSharpStaticParameter as parameter -> SemanticReferent.StaticParameter

        | :? FSharpGenericParameterMemberConstraint as constraint' -> SemanticReferent.GenericMemberConstraint

        | :? FSharpActivePatternCase as activePatternCase -> SemanticReferent.ActivePatternCase

        | symbol -> SemanticReferent.Other

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-chooser ***)
    member this.chooser(occurrence: SymbolOccurrence) =
        if occurrence.semanticReferent = this then
            Some occurrence
        else
            None

(*** define: Union-QualifiedIdentifier-SyntacticRole ***)
and [<RequireQualifiedAccess>] SyntacticRole =
    /// "Example: `as self` — the self-identifier binding at the end of an implicit constructor parameter list."
    | AsSelfIdentifier
    /// "The content from [< to >]"
    | AttributeList
    /// "Example: `[ ]` — a single attribute inside an attribute list. Target is the optional `return:`, `assembly:`, etc. prefix."
    | Attribute
    /// "A `let … and …` group of mutually recursive bindings, or a sequence of `use` bindings."
    | BindingList
    /// "Example: `let inline private f<'T> (x: 'T) : int = ...` — a value/function/member binding. Covers `let`, `use`, `and`, `member`, `static member`, etc. depending on LeadingKeyword ."
    | Binding
    /// "Example: `: int` — the explicit return type annotation on a binding (the colon token + type)."
    | BindingReturnInfo
    /// "The argument of a call within a chain — either a parenthesised expression or unit."
    | ChainCall
    /// "A single dot-prefixed step in a member-access or call chain. Every step is reached through a . ; the dot is an explicit so that trivia (comments, blank lines) attached to it are preserved during formatting. A segment is always intermediate : the final call of a chain is the ExprChain.Terminal , never a segment here. That is why DotApplication (an intermediate call) is distinct from DotMember (plain access) — the distinction the layout cares about (navigation vs. action) is then visible in the shape of the data itself."
    | ChainSegment
    /// "Controls whether and how a space is emitted before the terminal call's parenthesis. The terminal call is the only position in a chain where a space is negotiable; intermediate calls are always tight (adding a space before their parens changes the parse tree)."
    | ChainTerminal
    /// "A single statement inside a computation-expression body. BindingStatement covers let! , let , use! etc. bindings; OtherStatement covers any other expression (e.g. return , do! , yield )."
    | ComputationExpressionStatement
    /// "Discriminated union for the three forms of constant literal in the Oak representation. FromText covers all ordinary literals (integers, strings, booleans, etc.); Unit is the () literal; Measure is a numeric literal with a unit annotation."
    | Constant
    /// "Example: `1.0 ` — a numeric constant annotated with a unit of measure."
    | ConstantMeasure
    /// "Example: `| Red = 0` — a single enum case declaration."
    | EnumCase
    /// "Example: `exception MyError of string` — an exception type definition with an optional member block. `exception MyError = System.Exception` abbreviates an existing exception."
    | ExceptionDefn
    /// "Discriminated union of all F# expressions in the Oak intermediate representation. Each case wraps a strongly-typed node that captures the exact sub-structure needed for formatting. Use Expr.Node to obtain the underlying for printer dispatch, and Expr.NodeRange for range queries."
    | Expr
    /// "Example: `struct {| Name = ""Alice""; Age = 30 |}` — an anonymous struct record expression. Extends `ExprRecordNode` by prepending the `struct` keyword."
    | ExprAnonStructRecord
    /// "Example: `List.map f xs` — a function applied to two or more space-separated arguments"
    | ExprApp
    /// "Example: `f(a)` — a general expression (not a simple dotted name) applied to a single parenthesised argument"
    | ExprAppSingleParenArg
    /// "Example: `f a b (fun y -> y)`, a function applied to zero or more prefix arguments followed by a parenthesised lambda or `function` expression as the last argument."
    | ExprAppWithLambda
    /// "Example: `[a; b; c]` for a list, `[|a; b; c|]` for an array — determined by the opening/closing tokens"
    | ExprArrayOrList
    /// "Example: `begin expr end` — explicit `begin`/`end` block delimiters (equivalent to parentheses)."
    | ExprBeginEnd
    /// "Example: `person.Address.City.ToUpper()` — a chain of dot-separated member accesses and calls. Head is the leading receiver expression (fully decomposed; no dotted content remains in it). Segments are the dot-paired steps. Terminal is the optional outermost call."
    | ExprChain
    /// "The body of a computation expression, consisting of an ordered list of binding statements (e.g. `let! x = …`) and other expressions (e.g. `return x`, `do! f()`)."
    | ExprCompExprBody
    /// "Example: `{ let x = 1; yield x }` — an anonymous computation expression (no explicit builder name)."
    | ExprComputation
    /// "A constant (literal) expression leaf node such as `42`, `""hello""`, `true`, or `3.14`. This node has no child nodes; all textual content is carried by the source range."
    | ExprConstant
    /// "Example: `arr.[i] <- value` — indexed set using the older dot-bracket syntax (deprecated in F# 6)."
    | ExprDotIndexedSet
    /// "Example: `obj.Item[key] <- value` — sets a named indexed property accessed through a dotted expression."
    | ExprDotNamedIndexedPropertySet
    /// "A single `?member` (with optional paren or unit argument) inside a ."
    | ExprDynamicChainItem
    /// "Example: `x?a("""")?b(t)` — a chain of two or more `?` operator accesses. Captured as a dedicated node so the printer can keep `?member(arg)` tight, because adding a space before the paren argument changes parsing of the following `?member`. See #3159."
    | ExprDynamicChain
    /// "Example: `obj?Property` — dynamic member access using the `?` operator. `FuncExpr` is the object; `ArgExpr` is the property name (often a string constant)."
    | ExprDynamic
    /// "then Only valid in secondary constructors, original coming from SynExpr.Sequential(trivia = { SeparatorRange = Some mThen })"
    | ExprExplicitConstructorThenExpr
    /// "Example: `for x in xs do printfn ""%A"" x` — a `for … in` loop over a sequence. `IsArrow` is `true` when using arrow syntax (`for x in xs -> expr`) instead of `do`."
    | ExprForEach
    /// "Example: `for i = 1 to 10 do printfn ""%d"" i` or `for i = 10 downto 1 do …`. `Direction` is `true` for ascending (`to`) and `false` for descending (`downto`)."
    | ExprFor
    /// "Example: `if a then x elif b then y else z` — contains one or more `if/elif` branches and an optional `else`"
    | ExprIfThenElif
    /// "Example: `if condition then trueResult else falseResult`"
    | ExprIfThenElse
    /// "Example: `if condition then result`"
    | ExprIfThen
    /// "Example: `^1` or `^0` — an end-relative index expression (from-end indexer, F# 6+)."
    | ExprIndexFromEnd
    /// "Example: `0..10`, `..10`, `0..`, `..` — a two-part index range (used in slice expressions and list comprehensions). Either `From` or `To` (or both) may be absent, producing an open-ended range."
    | ExprIndexRange
    /// "Example: `xs[i]` — index access using the new F# 6+ dot-free bracket syntax. `Identifier` is the collection; `Index` is the index expression inside `[…]`."
    | ExprIndexWithoutDot
    /// "Example: `a + b` — a single binary infix application with two different operands or operators"
    | ExprInfixApp
    /// "Example: `{ inherit Base(args); Field = value }` — a record with an `inherit` constructor call."
    | ExprInheritRecord
    /// "Example: `$""hello {name}, you are {age} years old""` — an interpolated string expression. `Parts` interleaves raw string `SingleTextNode` segments with `FillExprNode` interpolation holes."
    | ExprInterpolatedStringExpr
    /// "Example: `e1 in e2` — used in query-expression `join … in …` clauses; represents the `in` operator."
    | ExprJoinIn
    /// "Example: `fun x y -> x + y`"
    | ExprLambda
    /// "Example: `lazy computeExpensiveValue`"
    | ExprLazy
    /// "Internal compiler node for static optimisation hints (library/compiler use only, not user-facing). Emits an expression with attached `StaticOptimizationConstraint` conditions."
    | ExprLibraryOnlyStaticOptimization
    /// "Example: `Module.mutableValue <- newValue` — mutation via a long (dotted) identifier."
    | ExprLongIdentSet
    /// "Example: `function | Some x -> x | None -> defaultValue`"
    | ExprMatchLambda
    /// "Example: `match x with | Some v -> v | None -> 0`"
    | ExprMatch
    /// "Example: `task { … }` or `async { … }` — a named computation expression with an explicit builder. The builder expression (`Name`) precedes the braces of the computation body."
    | ExprNamedComputation
    /// "Example: `myProp[key] <- value` — sets a named indexed property on a type."
    | ExprNamedIndexedPropertySet
    /// "Example: `new StringBuilder(capacity)`"
    | ExprNew
    /// "Example: `{ new IDisposable with member _.Dispose() = () }` — an object expression that implements an interface or inherits a base class inline."
    | ExprObjExpr
    /// "A name used as an expression, the compiler's SynExpr.LongIdent . Despite the case name, IsOptional is true only for the last shape below. value // a name Module.value // two of these inside a chain: `Module`, then `.value` f (?x = 1) // the `?x`, the one shape IsOptional is true for"
    | ExprOptVar
    /// "Example: `( * )` or `( + )` — an operator name wrapped in parentheses, used as a first-class function value."
    | ExprParenFunctionNameWithStar
    /// "Example: `(fun x -> x + 1)` — a lambda expression wrapped in parentheses. Distinct from `ExprLambdaNode` in that the parens are explicit and tracked as nodes."
    | ExprParenLambda
    /// "Example: `(expr)` — an expression explicitly wrapped in parentheses for grouping or disambiguation."
    | ExprParen
    /// "Example: `!x`, `-x`, `~~~x` — a prefix (unary) operator applied to an expression."
    | ExprPrefixApp
    /// "Example: `<@ expr @>` — a typed quotation; `<@@ expr @@>` — an untyped quotation. The opening and closing tokens capture the bracket pair; `Expr` is the quoted expression."
    | ExprQuote
    /// "Abstract base for all record expression nodes, providing shared access to the braces and content."
    | ExprRecordBase
    /// "A single item inside a record or anonymous record expression, in source order."
    | ExprRecordFieldOrSpread
    /// "Represents a record instance, parsed from both `SynExpr.Record` and `SynExpr.AnonRecd`."
    | ExprRecord
    /// "Example: `a + b + c` — a sequence of the *same* operator applied repeatedly (avoids redundant nesting)"
    | ExprSameInfixApps
    /// "Example: `x <- newValue` — an imperative assignment (mutation) expression."
    | ExprSet
    /// "A single expression prefixed by a keyword, e.g. `assert condition`, `yield value`, `return result`, `upcast expr`, `downcast expr`, `do expr`, `do! asyncExpr`, `return! asyncExpr`. `AddSpace` controls whether a space is emitted between the keyword and the expression."
    | ExprSingle
    /// "Example: `...source` — a spread of an existing value into a record or anonymous record expression. The source is an arbitrary expression, the same grammar as the right-hand side of a field."
    | ExprSpread
    /// "Example: `struct (a, b, c)` — a struct tuple expression. Wraps an `ExprTupleNode` and adds the `struct` keyword and a closing parenthesis."
    | ExprStructTuple
    /// "Example: `(^T : (member Get : unit -> int) t)` — a statically-resolved type parameter (SRTP) trait call. Invokes `MemberDefn` on value `Expr` constrained to type `Type` at compile time."
    | ExprTraitCall
    /// "Example: `0..2..10` — a three-part numeric range with start, step, and end values (used in slice expressions)."
    | ExprTripleNumberIndexRange
    /// "Example: `try riskyOp() finally cleanup()` — a try/finally expression that always runs `FinallyExpr`."
    | ExprTryFinally
    /// "Example: `try riskyOp() with | :? IOException -> ""IO"" | ex -> sprintf ""other: %O"" ex` — a try/with with multiple match clauses."
    | ExprTryWith
    /// "Example: `try riskyOp() with :? IOException -> ""IO error""` — a try/with with exactly one match clause. Used as an optimised form when a single pattern covers all exception cases."
    | ExprTryWithSingleClause
    /// "Example: `(a, b, c)` — items are interleaved with comma `SingleTextNode` separators"
    | ExprTuple
    /// "Example: `id ` or `List.empty ` — a generic type application using angle-bracket syntax."
    | ExprTypeApp
    /// "Example: `expr : Type` (type annotation), `expr :? Type` (type test / downcast), `expr :>> Type` (upcast). `Operator` holds the specific type operator string (`:`, `:?`, `:>`, `:>>`)."
    | ExprTyped
    /// "Example: `while i < 10 do printfn ""%d"" i; i <- i + 1` — a while loop."
    | ExprWhile
    /// "Example: `[ ] extern int myFunc(int a, string b)` — a P/Invoke extern binding."
    | ExternBinding
    /// "A single parameter in an `extern` binding: optional attributes, an optional type, and an optional pattern name."
    | ExternBindingPattern
    /// "Example: `val mutable private name: int` — a field declaration inside a type definition. Used for record fields, union-case fields, and `val`-style class fields."
    | Field
    /// "An interpolated-string fill hole: an expression together with an optional format identifier (e.g., `{x:N2}`)."
    | FillExpr
    /// "A group of consecutive hash directives (e.g. `#r ""...""` followed by `#load ""...""`) treated as a single declaration."
    | HashDirectiveList
    /// "Example: `A.B.C` or `A` — a qualified identifier (sequence of idents and dots). Used wherever a dotted name appears: module names, type names, open statements, etc."
    /// IdentList
    | QualifiedIdentifier
    /// "A single element of a dotted identifier path, either an identifier token or a dot separator. KnownDot carries the source range of the . when it is present in the source; UnknownDot is used as a synthetic separator when the original range is unavailable."
    | IdentifierOrDot
    /// "The leading keyword of an `if` expression: a single `if` or `elif` token, or the two tokens of `else if`. CodePrinter writes `else if` as one piece and moves the trivia that sat between the two keywords."
    | IfKeyword
    /// "Example: `(x: int, y: string) as self` — the primary constructor definition directly following the type name."
    | ImplicitConstructor
    /// "Marker interface implemented by and to allow the printer to treat both infix-application forms uniformly when deciding layout (e.g. newline-infix formatting)."
    | InfixApp
    /// "Discriminated union for the argument form following an inherit declaration. Covers the four constructor syntax variants: bare type, unit () , parenthesised argument list, and any other expression argument form."
    | InheritConstructor
    /// "Example: `inherit Base arg1 arg2` — inherits from a type with non-parenthesised constructor arguments."
    | InheritConstructorOther
    /// "Example: `inherit Base(arg)` — inherits from a type with a single parenthesised constructor argument."
    | InheritConstructorParen
    /// "Example: `inherit Base` — inherits from a type with no constructor arguments."
    | InheritConstructorTypeOnly
    /// "Example: `inherit Base()` — inherits from a type with an explicit unit constructor."
    | InheritConstructorUnit
    /// "Example: `interface IDisposable with member _.Dispose() = ()` — an interface implementation clause inside an object expression or type definition."
    | InterfaceImpl
    /// "Example: `| pat when guard -> body` — a single arm of a `match` or `try…with` expression. The leading bar, guard (`when` clause), and arrow are all optional depending on context."
    | MatchClause
    /// ""
    | Measure
    /// "Example: `m / s` or `1 / s` (when LeftHandSide is None , represents the reciprocal `/ s`)."
    | MeasureDivide
    /// "Example: `m * s` or `m / s` — a binary operator expression between two unit-of-measure terms."
    | MeasureOperator
    /// "Example: `(m * s)` — a parenthesised unit-of-measure expression for grouping."
    | MeasureParen
    /// "Example: `m^2` — a unit-of-measure raised to a rational power."
    | MeasurePower
    /// "Example: `m s` — a sequence of juxtaposed unit-of-measure terms (implicit multiplication)."
    | MeasureSequence
    /// "Discriminated union of all member definitions that can appear inside a type body. Covers everything from inherit and val fields to explicit constructors, abstract slots, auto-properties, and interface implementations."
    | MemberDefn
    /// "Example: `abstract member Area: float` — an abstract member declaration specifying a name and type signature."
    | MemberDefnAbstractSlot
    /// "Example: `member val Name = """" with get, set` — an auto-implemented property that generates a backing field automatically."
    | MemberDefnAutoProperty
    /// "Secondary constructor new (pat: type) = expr"
    | MemberDefnExplicitCtor
    /// "Example: `inherit Base()` — an `inherit` member declaration inside a class body that specifies the base class."
    | MemberDefnInherit
    /// "Example: `interface IDisposable with member _.Dispose() = ()` — an `interface` implementation clause inside a class or struct definition."
    | MemberDefnInterface
    /// "Example: `member x.Prop with get() = … and set v = …` — a property member with explicit `get` and/or `set` accessor bodies."
    | MemberDefnPropertyGetSet
    /// "Example: `abstract member Name: string with get, set` — a `val` declaration in a signature used as an abstract or interface member."
    | MemberDefnSigMember
    /// "Example: `module M = Ns.OtherModule` — a module abbreviation that creates a short alias for a qualified module."
    | ModuleAbbrev
    /// "Each case in this DU should have a container node"
    | ModuleDecl
    /// "Top-level attributes with an optional `do` expression (e.g., `[ ]`) — module-level attribute declarations."
    | ModuleDeclAttributes
    /// "The header of a module or namespace declaration: optional doc, attributes, leading keyword (`module`/`namespace`), optional accessibility, optional recursive flag, and the qualified name. Example: `module rec MyApp.Utils` or `namespace global`."
    | ModuleOrNamespaceHeader
    /// "A top-level module or namespace containing an optional header and a list of declarations. Corresponds to a `SynModuleOrNamespace` in the FCS untyped AST."
    | ModuleOrNamespace
    /// "All attribute lists on a declaration: zero or more [< ... >] blocks each containing one or more attributes."
    | MultipleAttributeList
    /// "A node holding two or more adjacent text tokens that logically form one keyword or modifier sequence. Example: `static member` (two tokens), `abstract default` (access + keyword)."
    | MultipleTexts
    /// "Example: `field1 = x` — a named field–pattern pair used in union-case destructuring (e.g. `Point(x = px; y = py)`)."
    | NamePatPair
    /// "Example: `-2` or `-(3/2)` — a negated rational constant used as a unit-of-measure exponent."
    | NegateRational
    /// "Example: `module rec Utils = …` — a nested module definition (non-top-level) with its declarations."
    | NestedModule
    /// "The core interface implemented by every node in the Oak intermediate representation. Each node carries trivia (comments, blank lines, directives) that were attached to it during the AST → Oak transformation, together with its source range and child nodes. The printer reads ContentBefore / ContentAfter when emitting each node so that all non-code content is reproduced in the output."
    | Node
    /// "Base implementation of shared by all concrete Oak node types. Manages the mutable trivia queues ( ContentBefore / ContentAfter ). Concrete node types inherit from this class and supply their Children override."
    | Base
    /// ""
    | Oak
    /// "Discriminated union for the two forms of open declaration. ModuleOrNamespace represents open System.IO ; Target represents open type System.Math ."
    | Open
    /// "A group of consecutive `open` statements (module/namespace opens and type-directed opens)."
    | OpenList
    /// "Example: `open System.IO` — an `open` declaration that brings a module or namespace into scope by qualified name."
    | OpenModuleOrNamespace
    /// "Example: `open type System.Math` — an `open type` declaration that brings static members and nested types into scope."
    | OpenTarget
    /// "Example: `#r ""nuget: Newtonsoft.Json""` or `#load ""Utils.fs""` — a hash directive at the file level. Ident is the directive keyword (e.g. `r`, `load`, `nowarn`); Args are its arguments."
    | ParsedHashDirective
    /// "Example: `pat1 & pat2 & pat3`"
    | PatAnds
    /// "Example: `[a; b; c]` (list pattern) or `[| a; b; c |]` (array pattern)"
    | PatArrayOrList
    /// "Example: `:? SomeType` (a type-test pattern)"
    | PatIsInst
    /// "A pattern composed from a left hand-side pattern, a single text token/operator and a right hand-side pattern. Example (Or): `A | B` Example (As): `x as y` Example (ListCons): `head :: tail`"
    | PatLeftMiddleRight
    /// "Example: `Some x` or `MyModule.MyDU value` (a union case or long-ident pattern with optional sub-patterns)"
    | PatLongIdent
    /// "Example: `MyUnion(field1 = x; field2 = y)` (named field patterns on a union case)"
    | PatNamePatPairs
    /// "Example: `x` or `private x` (a simple named binding pattern)"
    /// PatNamed
    | NamedBindingPattern
    /// "Example: `( * )` (operator name used as a pattern in member definitions)"
    | PatNamedParenStarIdent
    /// "Example: `[ ] pat: Type` (attributed/typed parameter pattern)"
    /// PatPattern
    | ParameterPattern
    /// "Example: `(pat)` (a parenthesised pattern)"
    | PatParen
    /// "Example: `{ Field1 = x; Field2 = y }` (a record pattern)"
    | PatRecord
    /// "Example: `struct (a, b)` (a struct tuple pattern)"
    | PatStructTuple
    /// "Example: `a, b, c` (a tuple pattern)"
    /// PatTuple
    | TuplePattern
    /// "Discriminated union of all F# patterns in the Oak intermediate representation. Each case wraps a strongly-typed node. Use Pattern.Node for printer dispatch."
    | Pattern
    /// "A single `get` or `set` accessor body inside a `member … with get/set` property declaration."
    | PropertyGetSetBinding
    /// "Discriminated union for the three forms of a rational-number exponent in a unit-of-measure type annotation (e.g. m/s^2 ). An exponent can be a plain integer, a rational fraction 3/2 , or a negated form of either."
    | RationalConst
    /// "Example: `(3/2)` — a rational-number exponent in a unit-of-measure power expression such as `m^(3/2)`."
    | Rational
    /// "Example: `Name = expr` — a single record field assignment inside a record expression or update."
    | RecordField
    /// "The most fundamental leaf node — a single token of source text (keyword, operator, identifier, punctuation, etc.). Examples: `let`, `=`, `->`, `(`, `myVar`."
    | SingleText
    /// "A static optimisation constraint attached to an Expr.LibraryOnlyStaticOptimization node (internal compiler use, not user-facing F# syntax). WhenTyparTyconEqualsTycon represents when 'T = SomeType ; WhenTyparIsStruct represents when 'T: struct ."
    | StaticOptimizationConstraint
    /// "Example: `when 'T = int` — a static optimisation constraint that requires a type parameter to equal a specific type constructor."
    | StaticOptimizationConstraintWhenTyparTyconEqualsTycon
    /// "A leaf node holding a plain string value with no sub-nodes (e.g. a verbatim string token or source text fragment)."
    | String
    /// "The kind of non-code content that can be attached to a node as trivia. Single-line and line-after-source-code comments carry their text; block comments also record whether blank lines should surround them. Directive covers preprocessor directives and Cursor is used by editor tooling to track the caret position during formatting."
    | TriviaContent
    /// "A node carrying trivia content (comment, blank line, directive, or cursor) and its source range. Trivia nodes are attached to instances as ContentBefore or ContentAfter and are emitted by the code printer around the owning node's output."
    | Trivia
    /// "Example: `'T` or `[ ] 'T & IDisposable` — a type parameter declaration with optional attributes and optional intersection constraints (F# 8+). Used in `<'T>` or `('T)` postfix/prefix type parameter lists."
    | TyparDecl
    /// "Discriminated union for the three syntactic forms of type-parameter declaration. PostfixList is the {'T, 'U} style; PrefixList is ('T, 'U) ; SinglePrefix is a bare 'T in contexts where only one parameter is present."
    | TyparDecls
    /// "Example: `<'T, 'U when 'T: equality>` — a postfix (angle-bracket) list of type parameter declarations with constraints."
    | TyparDeclsPostfixList
    /// "Example: `('T, 'U)` — a prefix (parenthesised) list of type parameter declarations."
    | TyparDeclsPrefixList
    /// "Discriminated union of all F# type expressions in the Oak intermediate representation. Each case wraps a strongly-typed node that carries the substructure of that type form. Use Type.Node to obtain the underlying for printer dispatch."
    | Type
    /// "Example: `{| Name: string; Age: int |}` or `struct {| X: float |}` — an anonymous record type."
    | TypeAnonRecord
    /// "Example: `int list` or `string option` — a postfix type application where the type argument precedes the type name."
    | TypeAppPostFix
    /// "Example: `List ` or `Dictionary ` — a prefix type application with angle-bracket type arguments."
    | TypeAppPrefix
    /// "Example: `int[]` (rank 1) or `int[,]` (rank 2) — an array type with a base element type and a rank."
    | TypeArray
    /// "Discriminated union of all type-constraint forms that can appear in when clauses. Covers simple constraints ( 'T: comparison ), subtype constraints ( 'T :> T ), member constraints, enum/delegate constraints, and F# 9 null-related constraints."
    | TypeConstraint
    /// "Example: `default 'T: int` — a default type constraint used in statically-resolved type parameters."
    | TypeConstraintDefaultsToType
    /// "Example: `'T: enum ` or `'T: delegate ` — an enum or delegate constraint on a type parameter."
    | TypeConstraintEnumOrDelegate
    /// "Example: `'T: comparison` or `'T: null` — a simple single-token type constraint."
    | TypeConstraintSingle
    /// "Example: `'T :> IDisposable` — a subtype constraint."
    | TypeConstraintSubtypeOfType
    /// "Example: `'T: (member Foo: int)` — a member constraint on a statically resolved type parameter."
    | TypeConstraintSupportsMember
    /// "`'T: not null` in `type C<'T when 'T: not null> = class end`"
    | TypeConstraintWhereNotSupportsNull
    /// "Discriminated union of all F# type-definition forms in the Oak representation. None is used for a bare type name with no body (e.g. type T in a signature); all other cases wrap a dedicated node type."
    | TypeDefn
    /// "Example: `type Alias = OtherType` — a type abbreviation."
    | TypeDefnAbbrev
    /// "Example: `type MyClass with` — a type augmentation (intrinsic extension) adding members to an existing type."
    | TypeDefnAugmentation
    /// "Example: `type MyDelegate = delegate of int * string -> bool` — a delegate type declaration."
    | TypeDefnDelegate
    /// "Example: `type Color = Red | Green | Blue` — an enum-style type definition with integer-valued cases."
    | TypeDefnEnum
    /// "The body of a `class … end` / `struct … end` / `interface … end` explicit type definition block."
    | TypeDefnExplicitBody
    /// "Example: `type MyClass() = class … end` — a type definition using an explicit `class`/`struct`/`interface` block."
    | TypeDefnExplicit
    /// "A single item inside the record representation of a type definition, in source order."
    | TypeDefnRecordFieldOrSpread
    /// "Example: `type Point = { X: float; Y: float }` — a record type definition."
    | TypeDefnRecord
    /// "A regular type definition (class, interface, or abstract class without an explicit `class … end` block). Example: `type MyClass() =\n member _.Foo() = …`"
    | TypeDefnRegular
    /// "Example: `type Result<'T> = Ok of 'T | Error of string` — a discriminated union type definition."
    | TypeDefnUnion
    /// "Example: `int -> string -> bool` — a function type with one or more parameters and a return type. Each parameter is paired with its arrow token; the final element is the return type."
    | TypeFuns
    /// "Example: `#IDisposable` — a flexible/hash constraint type that matches any subtype."
    | TypeHashConstraint
    /// "Example: `IFoo & IBar` — an intersection type (F# 9+), combining multiple types with `&` separators."
    | TypeIntersection
    /// "Example: `Map SomeAlias` — a long identifier applied to a (possibly generic) type expression, used for type aliases or module-qualified types."
    | TypeLongIdentApp
    /// "Example: `m^2` — a measure type raised to a rational power (used in units of measure)."
    | TypeMeasurePower
    /// "The shared header of a type definition: `type` / `and` keyword, optional doc, attributes, name, type parameters, constraints, optional implicit constructor, and `=` / `with` tokens. Example: `type private MyType<'T when 'T: equality>(x: int) =`"
    | TypeName
    /// "Example: `A or B` — an F# 9+ type union (disjunction) used in type constraints and signatures."
    | TypeOr
    /// "Example: `(int -> string)` — a parenthesised type, used to clarify precedence or wrap a type in parens."
    | TypeParen
    /// "Example: `?x: int` or `[ ] name: string` — a parameter type in a signature, optionally with attributes and an identifier label."
    | TypeSignatureParameter
    /// "Example: `...Source` — a spread of an existing record type into a record type definition."
    | TypeSpread
    /// "Example: `const 42` — a static constant expression used as a type argument (e.g. in inline F# code or SRTP)."
    | TypeStaticConstantExpr
    /// "Example: `N=3` — a named static constant type, pairing an identifier type with a value type (e.g. in SRTP constraints)."
    | TypeStaticConstantNamed
    /// "Example: `struct (int * string)` — a struct tuple type, distinguishable from a reference tuple by the `struct` keyword."
    | TypeStructTuple
    /// "Example: `int * string * bool` — a tuple type. Path interleaves the component types with `*` separators."
    | TypeTuple
    /// "Example: `'T when 'T : equality` — a type paired with one or more type constraints that apply globally."
    | TypeWithGlobalConstraints
    /// "Example: `| MyCase of int * string` — a discriminated union case declaration."
    | UnionCase
    /// "Example: `()` — a unit value consisting of an opening and closing parenthesis."
    | Unit
    /// "Example: ` ` — a unit-of-measure annotation enclosed in angle brackets, used in type annotations."
    | UnitOfMeasure
    /// "Example: `val mutable x: int` — a value declaration in a class or signature file, optionally mutable and with an initial expression."
    | Val
    /// "Example: `/// Summary line.\n/// More detail.` — an XML documentation comment block. Each element of Lines is one raw source line of the doc comment."
    | XmlDoc
    | Unknown

    (*** define: Function-QualifiedIdentifier-ofNode ***)
    static member ofNode(node: SyntaxOak.Node) =
        match node with
        | :? AsSelfIdentifierNode as oakNode -> AsSelfIdentifier
        | :? AttributeListNode as oakNode -> AttributeList
        | :? AttributeNode as oakNode -> Attribute
        | :? BindingListNode as oakNode -> BindingList
        | :? BindingNode as oakNode -> Binding
        | :? BindingReturnInfoNode as oakNode -> BindingReturnInfo
        | :? ConstantMeasureNode as oakNode -> ConstantMeasure
        | :? EnumCaseNode as oakNode -> EnumCase
        | :? ExceptionDefnNode as oakNode -> ExceptionDefn
        | :? ExprAnonStructRecordNode as oakNode -> ExprAnonStructRecord
        | :? ExprAppNode as oakNode -> ExprApp
        | :? ExprAppSingleParenArgNode as oakNode -> ExprAppSingleParenArg
        | :? ExprAppWithLambdaNode as oakNode -> ExprAppWithLambda
        | :? ExprArrayOrListNode as oakNode -> ExprArrayOrList
        | :? ExprBeginEndNode as oakNode -> ExprBeginEnd
        | :? ExprCompExprBodyNode as oakNode -> ExprCompExprBody
        | :? ExprComputationNode as oakNode -> ExprComputation
        | :? ExprConstantNode as oakNode -> ExprConstant
        | :? ExprDotIndexedSetNode as oakNode -> ExprDotIndexedSet
        | :? ExprDotNamedIndexedPropertySetNode as oakNode -> ExprDotNamedIndexedPropertySet
        | :? ExprDynamicChainItemNode as oakNode -> ExprDynamicChainItem
        | :? ExprDynamicChainNode as oakNode -> ExprDynamicChain
        | :? ExprDynamicNode as oakNode -> ExprDynamic
        | :? ExprForEachNode as oakNode -> ExprForEach
        | :? ExprForNode as oakNode -> ExprFor
        | :? ExprIfThenElifNode as oakNode -> ExprIfThenElif
        | :? ExprIfThenElseNode as oakNode -> ExprIfThenElse
        | :? ExprIfThenNode as oakNode -> ExprIfThen
        | :? ExprIndexFromEndNode as oakNode -> ExprIndexFromEnd
        | :? ExprIndexRangeNode as oakNode -> ExprIndexRange
        | :? ExprIndexWithoutDotNode as oakNode -> ExprIndexWithoutDot
        | :? ExprInfixAppNode as oakNode -> ExprInfixApp
        | :? ExprInheritRecordNode as oakNode -> ExprInheritRecord
        | :? ExprInterpolatedStringExprNode as oakNode -> ExprInterpolatedStringExpr
        | :? ExprJoinInNode as oakNode -> ExprJoinIn
        | :? ExprLambdaNode as oakNode -> ExprLambda
        | :? ExprLazyNode as oakNode -> ExprLazy
        | :? ExprLibraryOnlyStaticOptimizationNode as oakNode -> ExprLibraryOnlyStaticOptimization
        | :? ExprLongIdentSetNode as oakNode -> ExprLongIdentSet
        | :? ExprMatchLambdaNode as oakNode -> ExprMatchLambda
        | :? ExprMatchNode as oakNode -> ExprMatch
        | :? ExprNamedComputationNode as oakNode -> ExprNamedComputation
        | :? ExprNamedIndexedPropertySetNode as oakNode -> ExprNamedIndexedPropertySet
        | :? ExprNewNode as oakNode -> ExprNew
        | :? ExprObjExprNode as oakNode -> ExprObjExpr
        | :? ExprOptVarNode as oakNode -> ExprOptVar
        | :? ExprParenFunctionNameWithStarNode as oakNode -> ExprParenFunctionNameWithStar
        | :? ExprParenLambdaNode as oakNode -> ExprParenLambda
        | :? ExprParenNode as oakNode -> ExprParen
        | :? ExprPrefixAppNode as oakNode -> ExprPrefixApp
        | :? ExprQuoteNode as oakNode -> ExprQuote
        | :? ExprRecordNode as oakNode -> ExprRecord
        | :? ExprSameInfixAppsNode as oakNode -> ExprSameInfixApps
        | :? ExprSetNode as oakNode -> ExprSet
        | :? ExprSingleNode as oakNode -> ExprSingle
        | :? ExprSpreadNode as oakNode -> ExprSpread
        | :? ExprStructTupleNode as oakNode -> ExprStructTuple
        | :? ExprTraitCallNode as oakNode -> ExprTraitCall
        | :? ExprTripleNumberIndexRangeNode as oakNode -> ExprTripleNumberIndexRange
        | :? ExprTryFinallyNode as oakNode -> ExprTryFinally
        | :? ExprTryWithNode as oakNode -> ExprTryWith
        | :? ExprTryWithSingleClauseNode as oakNode -> ExprTryWithSingleClause
        | :? ExprTupleNode as oakNode -> ExprTuple
        | :? ExprTypeAppNode as oakNode -> ExprTypeApp
        | :? ExprTypedNode as oakNode -> ExprTyped
        | :? ExprWhileNode as oakNode -> ExprWhile
        | :? ExternBindingNode as oakNode -> ExternBinding
        | :? ExternBindingPatternNode as oakNode -> ExternBindingPattern
        | :? FieldNode as oakNode -> Field
        | :? FillExprNode as oakNode -> FillExpr
        | :? HashDirectiveListNode as oakNode -> HashDirectiveList
        | :? IdentListNode as oakNode -> QualifiedIdentifier
        | :? ImplicitConstructorNode as oakNode -> ImplicitConstructor
        | :? InheritConstructorOtherNode as oakNode -> InheritConstructorOther
        | :? InheritConstructorParenNode as oakNode -> InheritConstructorParen
        | :? InheritConstructorTypeOnlyNode as oakNode -> InheritConstructorTypeOnly
        | :? InheritConstructorUnitNode as oakNode -> InheritConstructorUnit
        | :? InterfaceImplNode as oakNode -> InterfaceImpl
        | :? MatchClauseNode as oakNode -> MatchClause
        | :? MeasureDivideNode as oakNode -> MeasureDivide
        | :? MeasureOperatorNode as oakNode -> MeasureOperator
        | :? MeasureParenNode as oakNode -> MeasureParen
        | :? MeasurePowerNode as oakNode -> MeasurePower
        | :? MeasureSequenceNode as oakNode -> MeasureSequence
        | :? MemberDefnAbstractSlotNode as oakNode -> MemberDefnAbstractSlot
        | :? MemberDefnAutoPropertyNode as oakNode -> MemberDefnAutoProperty
        | :? MemberDefnExplicitCtorNode as oakNode -> MemberDefnExplicitCtor
        | :? MemberDefnInheritNode as oakNode -> MemberDefnInherit
        | :? MemberDefnInterfaceNode as oakNode -> MemberDefnInterface
        | :? MemberDefnPropertyGetSetNode as oakNode -> MemberDefnPropertyGetSet
        | :? MemberDefnSigMemberNode as oakNode -> MemberDefnSigMember
        | :? ModuleAbbrevNode as oakNode -> ModuleAbbrev
        | :? ModuleDeclAttributesNode as oakNode -> ModuleDeclAttributes
        | :? ModuleOrNamespaceHeaderNode as oakNode -> ModuleOrNamespaceHeader
        | :? ModuleOrNamespaceNode as oakNode -> ModuleOrNamespace
        | :? MultipleAttributeListNode as oakNode -> MultipleAttributeList
        | :? MultipleTextsNode as oakNode -> MultipleTexts
        | :? NamePatPairNode as oakNode -> NamePatPair
        | :? NegateRationalNode as oakNode -> NegateRational
        | :? NestedModuleNode as oakNode -> NestedModule
        | :? OpenListNode as oakNode -> OpenList
        | :? OpenModuleOrNamespaceNode as oakNode -> OpenModuleOrNamespace
        | :? OpenTargetNode as oakNode -> OpenTarget
        | :? ParsedHashDirectiveNode as oakNode -> ParsedHashDirective
        | :? PatAndsNode as oakNode -> PatAnds
        | :? PatArrayOrListNode as oakNode -> PatArrayOrList
        | :? PatIsInstNode as oakNode -> PatIsInst
        | :? PatLongIdentNode as oakNode -> PatLongIdent
        | :? PatNamePatPairsNode as oakNode -> PatNamePatPairs
        | :? PatNamedNode as oakNode -> NamedBindingPattern
        | :? PatNamedParenStarIdentNode as oakNode -> PatNamedParenStarIdent
        | :? PatParameterNode as oakNode -> ParameterPattern
        | :? PatParenNode as oakNode -> PatParen
        | :? PatRecordNode as oakNode -> PatRecord
        | :? PatStructTupleNode as oakNode -> PatStructTuple
        | :? PatTupleNode as oakNode -> TuplePattern
        | :? PropertyGetSetBindingNode as oakNode -> PropertyGetSetBinding
        | :? RationalNode as oakNode -> Rational
        | :? RecordFieldNode as oakNode -> RecordField
        | :? SingleTextNode as oakNode -> SingleText
        | :? StaticOptimizationConstraintWhenTyparTyconEqualsTyconNode as oakNode ->
            StaticOptimizationConstraintWhenTyparTyconEqualsTycon
        | :? StringNode as oakNode -> String
        | :? TyparDeclNode as oakNode -> TyparDecl
        | :? TyparDeclsPostfixListNode as oakNode -> TyparDeclsPostfixList
        | :? TyparDeclsPrefixListNode as oakNode -> TyparDeclsPrefixList
        | :? TypeAnonRecordNode as oakNode -> TypeAnonRecord
        | :? TypeAppPostFixNode as oakNode -> TypeAppPostFix
        | :? TypeAppPrefixNode as oakNode -> TypeAppPrefix
        | :? TypeArrayNode as oakNode -> TypeArray
        | :? TypeConstraintDefaultsToTypeNode as oakNode -> TypeConstraintDefaultsToType
        | :? TypeConstraintEnumOrDelegateNode as oakNode -> TypeConstraintEnumOrDelegate
        | :? TypeConstraintSingleNode as oakNode -> TypeConstraintSingle
        | :? TypeConstraintSubtypeOfTypeNode as oakNode -> TypeConstraintSubtypeOfType
        | :? TypeConstraintSupportsMemberNode as oakNode -> TypeConstraintSupportsMember
        | :? TypeDefnAbbrevNode as oakNode -> TypeDefnAbbrev
        | :? TypeDefnAugmentationNode as oakNode -> TypeDefnAugmentation
        | :? TypeDefnDelegateNode as oakNode -> TypeDefnDelegate
        | :? TypeDefnEnumNode as oakNode -> TypeDefnEnum
        | :? TypeDefnExplicitBodyNode as oakNode -> TypeDefnExplicitBody
        | :? TypeDefnExplicitNode as oakNode -> TypeDefnExplicit
        | :? TypeDefnRecordNode as oakNode -> TypeDefnRecord
        | :? TypeDefnRegularNode as oakNode -> TypeDefnRegular
        | :? TypeDefnUnionNode as oakNode -> TypeDefnUnion
        | :? TypeFunsNode as oakNode -> TypeFuns
        | :? TypeHashConstraintNode as oakNode -> TypeHashConstraint
        | :? TypeIntersectionNode as oakNode -> TypeIntersection
        | :? TypeLongIdentAppNode as oakNode -> TypeLongIdentApp
        | :? TypeMeasurePowerNode as oakNode -> TypeMeasurePower
        | :? TypeNameNode as oakNode -> TypeName
        | :? TypeOrNode as oakNode -> TypeOr
        | :? TypeParenNode as oakNode -> TypeParen
        | :? TypeSignatureParameterNode as oakNode -> TypeSignatureParameter
        | :? TypeSpreadNode as oakNode -> TypeSpread
        | :? TypeStaticConstantExprNode as oakNode -> TypeStaticConstantExpr
        | :? TypeStaticConstantNamedNode as oakNode -> TypeStaticConstantNamed
        | :? TypeStructTupleNode as oakNode -> TypeStructTuple
        | :? TypeTupleNode as oakNode -> TypeTuple
        | :? TypeWithGlobalConstraintsNode as oakNode -> TypeWithGlobalConstraints
        | :? UnionCaseNode as oakNode -> UnionCase
        | :? UnitNode as oakNode -> Unit
        | :? UnitOfMeasureNode as oakNode -> UnitOfMeasure
        | :? ValNode as oakNode -> Val
        | :? XmlDocNode as oakNode -> XmlDoc
        | :? Oak as oakNode -> Oak
        | _ -> Unknown

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-chooser ***)
    member this.chooser(occurrence: SymbolOccurrence) =
        if occurrence.syntacticRole = this then
            Some occurrence
        else
            None

module SymbolOccurrence =
    (*** define: Function-QualifiedIdentifier-chooseContext ***)
    let chooseContext (context: PragmaticContext) (occurrences: #seq<SymbolOccurrence>) =
        occurrences |> Seq.choose context.chooser

    (*** define: Function-QualifiedIdentifier-chooseReferent ***)
    let chooseReferent (referent: SemanticReferent) (occurrences: #seq<SymbolOccurrence>) =
        occurrences |> Seq.choose referent.chooser

    (*** define: Function-QualifiedIdentifier-chooseReferentOfType ***)
    let chooseReferentOfType (systemType: System.Type) (occurrences: #seq<SymbolOccurrence>) =
        occurrences
        |> Seq.choose (fun occurrence ->
            match occurrence.semanticReferent with
            | SemanticReferent.Class when systemType.IsClass -> Some occurrence
            | SemanticReferent.Interface when systemType.IsInterface -> Some occurrence
            | SemanticReferent.Enum when systemType.IsEnum -> Some occurrence
            | SemanticReferent.OtherEntity -> Some occurrence
            | _ -> None)

    (*** define: Function-QualifiedIdentifier-chooseRole ***)
    let chooseRole (role: SyntacticRole) (occurrences: #seq<SymbolOccurrence>) = occurrences |> Seq.choose role.chooser

    (*** define: Function-QualifiedIdentifier-filterName ***)
    let filterName (name: string) (occurrences: #seq<SymbolOccurrence>) =
        occurrences |> Seq.filter (fun occurrence -> occurrence.displayName = name)

(*** define: Record-QualifiedIdentifier-SymbolObservation ***)
type SymbolObservation =
    {
      (*** define: RecordField-Field-linesAbove ***)
      linesAbove: SymbolOccurrence array
      (*** define: RecordField-Field-currentLine ***)
      currentLine: SymbolOccurrence array
      (*** define: RecordField-Field-linesBelow ***)
      linesBelow: SymbolOccurrence array }

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-closestAbove ***)
    member this.closestAbove =
        match this.linesAbove |> Array.truncate 1 with
        | [| closest |] -> Some closest
        | _ -> None

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-closestBelow ***)
    member this.closestBelow =
        match this.linesBelow |> Array.truncate 1 with
        | [| closest |] -> Some closest
        | _ -> None


(*** define: Record-QualifiedIdentifier-FSharpScript ***)
type FSharpScript =
    {
      (*** define: RecordField-Field-sourceText ***)
      sourceText: ISourceText
      (*** define: RecordField-Field-compilerProjectOptions ***)
      compilerProjectOptions: FSharpProjectOptions
      (*** define: RecordField-Field-compilerProjectDiagnostics ***)
      compilerProjectDiagnostics: list<FSharp.Compiler.Diagnostics.FSharpDiagnostic>
      (*** define: RecordField-Field-parseFileResults ***)
      parseFileResults: FSharpParseFileResults
      (*** define: RecordField-Field-checkFileResults ***)
      checkFileResults: FSharpCheckFileResults
      (*** define: RecordField-Field-oak ***)
      oak: Oak }

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-trySignatureText ***)
    member this.trySignatureText = this.checkFileResults.GenerateSignature()

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-observe ***)
    member this.observe([<CallerLineNumber; Optional; DefaultParameterValue(0)>] callerLine: int) =
        fun (name: string) ->

            (*** define: Value-QualifiedIdentifier-matchingUsages ***)
            let matchingUsages =
                this.symbolUses
                |> Seq.filter (fun (usage: FSharpSymbolUse) -> usage.Symbol.DisplayName = name)
                |> Seq.toArray

            (*** define: Value-QualifiedIdentifier-above ***)
            let above =
                matchingUsages
                |> Array.filter (fun usage -> usage.Range.StartLine < callerLine)
                |> Array.sortByDescending (fun usage -> usage.Range.StartLine, usage.Range.StartColumn)
                |> Array.map this.occurrenceOfUse

            (*** define: Value-QualifiedIdentifier-current ***)
            let current =
                matchingUsages
                |> Array.filter (fun usage -> usage.Range.StartLine = callerLine)
                |> Array.sortBy (fun usage -> usage.Range.StartLine, usage.Range.StartColumn)
                |> Array.map this.occurrenceOfUse

            (*** define: Value-QualifiedIdentifier-below ***)
            let below =
                matchingUsages
                |> Array.filter (fun usage -> usage.Range.StartLine > callerLine)
                |> Array.sortBy (fun usage -> usage.Range.StartLine, usage.Range.StartColumn)
                |> Array.map this.occurrenceOfUse

            { linesAbove = above
              currentLine = current
              linesBelow = below }

    (*** define: Function-QualifiedIdentifier-ofCurrentFile ***)
    static member ofCurrentFile() =

        (*** define: Value-QualifiedIdentifier-filePath ***)
        let filePath = Path.Combine(__SOURCE_DIRECTORY__, __SOURCE_FILE__)
        (*** define: Value-QualifiedIdentifier-fileText ***)
        let fileText = File.ReadAllText filePath
        (*** define: Value-QualifiedIdentifier-sourceText ***)
        let sourceText = SourceText.ofString fileText

        (*** define: Value-TuplePattern-projectOptions ***)
        let projectOptions, projectDiagnostics =
            FSharpSource.TypeChecker.GetProjectOptionsFromScript(
                filePath,
                sourceText,
                assumeDotNetFramework = false,
                useSdkRefs = true,
                otherFlags =
                    [| "--compilertool:C:/Users/CollierB/.dotnet/tools/.store/depman-fsproj/0.2.11/depman-fsproj/0.2.11/tools/net9.0/any" |]
            )
            |> Async.RunSynchronously

        (*** define: Value-TuplePattern-parseResults ***)
        let parseResults, (FSharpCheckFileAnswer.Succeeded checkResults) =
            FSharpSource.TypeChecker.ParseAndCheckFileInProject(filePath, 0, sourceText, projectOptions)
            |> Async.RunSynchronously

        (*** define: Value-TuplePattern-oak ***)
        let oak, _ =
            CodeFormatter.ParseOakAsync(false, fileText)
            |> Async.RunSynchronously
            |> Array.exactlyOne

        { sourceText = sourceText
          compilerProjectOptions = projectOptions
          compilerProjectDiagnostics = projectDiagnostics
          parseFileResults = parseResults
          checkFileResults = checkResults
          oak = oak }

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-symbolUses ***)
    member this.symbolUses =
        this.checkFileResults.GetAllUsesOfAllSymbolsInFile()
        |> Seq.sortBy (fun usage -> usage.Range.StartLine, usage.Range.StartColumn)

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-definitionOccurrences ***)
    member this.definitionOccurrences =
        this.symbolUses
        |> Seq.choose PragmaticContext.BindingDefinition.chooser
        |> this.usageOccurrences

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-uncommentedDefinitionOccurrences ***)
    member this.uncommentedDefinitionOccurrences =
        this.definitionOccurrences
        |> Seq.filter (fun occurrence ->

            (*** define: Value-QualifiedIdentifier-symbolNode ***)
            let symbolNode = occurrence.symbolNode

            (*** define: Value-QualifiedIdentifier-anchor ***)
            let anchor = this.tryXmlDocAnchor occurrence |> Option.defaultValue symbolNode

            not (
                symbolNode.hasPrecedingComment
                || anchor.hasPrecedingComment
                || anchor.hasXmlDocumentation
            ))

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-nodeOfUse ***)
    member this.nodeOfUse(symbolUse: FSharpSymbolUse) =
        this.oak.DescendantsAndSelf
        |> Seq.filter (fun node ->
            node.Range.StartLine = symbolUse.Range.StartLine
            && node.Range.StartColumn <= symbolUse.Range.StartColumn)
        |> Seq.minBy (fun node -> symbolUse.Range.StartColumn - node.Range.StartColumn)

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-useOfNode ***)
    member this.useOfNode(node: SyntaxOak.Node) =
        this.symbolUses
        |> Seq.filter (fun symbolUse ->
            node.Range.StartLine = symbolUse.Range.StartLine
            && node.Range.StartColumn <= symbolUse.Range.StartColumn)
        |> Seq.minBy (fun symbolUse -> symbolUse.Range.StartColumn - node.Range.StartColumn)

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-occurrenceOfNode ***)
    member this.occurrenceOfNode(node: SyntaxOak.Node) =
        this.useOfNode node |> this.occurrenceOfUse

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-usageOccurrences ***)
    member this.usageOccurrences(usages: #seq<FSharpSymbolUse>) : SymbolOccurrence seq =
        usages |> Seq.map this.occurrenceOfUse

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryParentOf ***)
    member this.tryParentOf(childNode: SyntaxOak.Node) =
        this.oak.DescendantsAndSelf
        |> Seq.tryFind (fun node -> node.Children |> Array.exists (fun child -> child = childNode))

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryParentOf ***)
    member this.tryParentOf(occurrence: SymbolOccurrence) : SymbolOccurrence option =

        (*** define: Function-QualifiedIdentifier-findParent ***)
        let rec findParent (node: SyntaxOak.Node) =
            match this.tryParentOf node with
            | None -> None
            | Some parentNode ->
                (*** define: Value-QualifiedIdentifier-parentOccurrence ***)
                let parentOccurrence = this.occurrenceOfNode parentNode

                if parentOccurrence.symbol = occurrence.symbol then
                    findParent parentNode
                else
                    Some parentOccurrence

        findParent occurrence.symbolNode


    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryXmlDocCommentableNode ***)
    member this.tryXmlDocCommentableNode(node: SyntaxOak.Node) =

        if node.hasXmlDocProperty then
            Some node
        else
            match this.tryParentOf node with
            | Some parent -> this.tryXmlDocCommentableNode (parent)
            | None -> None

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryXmlDocAnchor ***)
    member this.tryXmlDocAnchor(occurrence: SymbolOccurrence) =
        this.tryXmlDocCommentableNode occurrence.symbolNode

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-occurrenceOfUse ***)
    member this.occurrenceOfUse(symbolUse: FSharpSymbolUse) =
        (*** define: Value-QualifiedIdentifier-oakNode ***)
        let oakNode = this.nodeOfUse symbolUse

        { symbolUse = symbolUse
          semanticReferent = SemanticReferent.ofSymbol symbolUse.Symbol
          pragmaticContext = PragmaticContext.ofSymbolUse symbolUse
          syntacticRole = SyntacticRole.ofNode oakNode
          symbolNode = oakNode }

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-BlockComment ***)
    member this.BlockComment(text: string) =
        fun (occurrence: SymbolOccurrence) ->
            (*** define: Value-QualifiedIdentifier-node ***)
            let node = occurrence.symbolNode

            node.AddBefore(
                TriviaNode(TriviaContent.BlockComment(sprintf "(*\n%s\n*)" (text.TrimEnd()), true, true), node.Range)
            )

            occurrence

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-BlockCommentAnchored ***)
    member this.BlockCommentAnchored(text: string) =
        fun (occurrence: SymbolOccurrence) ->
            match this.tryXmlDocAnchor occurrence with
            | Some node ->
                node.AddBefore(
                    TriviaNode(
                        TriviaContent.BlockComment(sprintf "(*\n%s\n*)" (text.TrimEnd()), true, true),
                        node.Range
                    )
                )

                occurrence
            | None -> occurrence |> this.BlockComment text

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-LineComment ***)
    member this.LineComment(text: string) =
        fun (occurrence: SymbolOccurrence) ->
            (*** define: Value-QualifiedIdentifier-node ***)
            let node = occurrence.symbolNode

            node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "// %s" text), node.Range))
            occurrence

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-LineCommentAnchored ***)
    member this.LineCommentAnchored(text: string) =
        fun (occurrence: SymbolOccurrence) ->
            match this.tryXmlDocAnchor occurrence with
            | Some node ->
                node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "// %s" text), node.Range))
                occurrence
            | None -> occurrence |> this.LineComment text

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-SummaryComment ***)
    member this.SummaryComment(summary: string) =
        fun (occurrence: SymbolOccurrence) ->
            (*** define: Value-QualifiedIdentifier-node ***)
            let node = occurrence.symbolNode

            node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "/// %s" summary), node.Range))
            occurrence

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-SummaryComment ***)
    member this.SummaryComment(summaryLines: #seq<string>) =
        fun (occurrence: SymbolOccurrence) ->
            (*** define: Value-QualifiedIdentifier-node ***)
            let node = occurrence.symbolNode

            summaryLines
            |> Seq.iter (fun summary ->
                node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "/// %s" summary), node.Range)))

            occurrence

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-SummaryCommentAnchored ***)
    member this.SummaryCommentAnchored(summary: string) =
        fun (occurrence: SymbolOccurrence) ->
            match this.tryXmlDocAnchor occurrence with
            | Some node ->
                node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "/// %s" summary), node.Range))
                occurrence
            | None -> occurrence |> this.SummaryComment summary

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-SummaryCommentAnchored ***)
    member this.SummaryCommentAnchored(summaryLines: #seq<string>) =
        fun (occurrence: SymbolOccurrence) ->
            match this.tryXmlDocAnchor occurrence with
            | Some node ->
                summaryLines
                |> Seq.iter (fun summary ->
                    node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "/// %s" summary), node.Range)))

                occurrence
            | None -> occurrence |> this.SummaryComment summaryLines



    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-SetXmlDoc ***)
    member this.SetXmlDoc(documentation: XmlDocNode) =
        fun (oakNode: SyntaxOak.Node) ->
            match oakNode.GetType().GetProperty("XmlDoc") |> Option.ofObj with
            | Some property ->
                match BackingFieldResolver.GetBackingField(property) |> Option.ofObj with
                | Some backingField ->
                    match backingField.GetValue(oakNode) |> Option.ofObj with
                    | Some value ->
                        (*** define: Value-QualifiedIdentifier-oldXmlDoc ***)
                        let oldXmlDoc = unbox<XmlDocNode option> value |> Option.get

                        (*** define: Value-QualifiedIdentifier-newXmlDoc ***)
                        let newXmlDoc =
                            new XmlDocNode(Array.concat [| oldXmlDoc.Lines; documentation.Lines |], oakNode.Range)

                        backingField.SetValue(oakNode, Some newXmlDoc)
                    | None -> backingField.SetValue(oakNode, Some documentation)
                | None ->
                    consolewl "Unable to locate the XmlDoc backing field."

                    match this.tryParentOf oakNode with
                    | Some parent -> parent |> this.SetXmlDoc documentation
                    | None -> ()
            | None ->
                consolewl $"Node {oakNode.GetType().Name} has no XmlDoc property."

                match this.tryParentOf oakNode with
                | Some parent -> parent |> this.SetXmlDoc documentation
                | None -> ()

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-XmlDocComment ***)
    member this.XmlDocComment(occurrence: SymbolOccurrence) =
        fun (documentation: XmlPart) ->
            (*** define: Value-QualifiedIdentifier-settings ***)
            let settings = XmlWriterSettings()
            settings.OmitXmlDeclaration <- true
            settings.ConformanceLevel <- ConformanceLevel.Fragment
            settings.Indent <- true
            settings.IndentChars <- "    "

            (*** define: Value-QualifiedIdentifier-lines ***)
            let lines =
                documentation
                |> ElementBuilder.writeToStringWith settings
                |> fun xml -> xml.TrimEnd([| '\r'; '\n' |])
                |> fun xml -> xml.Split([| "\r\n"; "\n" |], StringSplitOptions.None)
                |> Array.map (fun text -> "/// " + text)

            match this.tryXmlDocAnchor occurrence with
            | Some xmlDocAnchor ->
                (*** define: Value-QualifiedIdentifier-xmlDoc ***)
                let xmlDoc = XmlDocNode(lines, xmlDocAnchor.Range)

                xmlDocAnchor |> this.SetXmlDoc(xmlDoc)
                occurrence
            | None ->
                (*** define: Value-QualifiedIdentifier-node ***)
                let node = occurrence.symbolNode

                node.AddBefore(
                    TriviaNode(
                        TriviaContent.BlockComment(lines |> String.concat "\n" |> _.TrimEnd(), true, true),
                        node.Range
                    )
                )

                occurrence

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-MarkdownComment ***)
    member this.MarkdownComment(occurrence: SymbolOccurrence) =
        fun (markdownDocument: Markdig.Syntax.MarkdownDocument) ->
            (*** define: Value-QualifiedIdentifier-node ***)
            let node =
                match this.tryXmlDocAnchor occurrence with
                | Some node -> node
                | None -> occurrence.symbolNode

            node.AddBefore(
                TriviaNode(
                    TriviaContent.BlockComment(
                        sprintf "(**\n%s\n*)" (markdownDocument.asString.TrimEnd([| '\r'; '\n' |])),
                        true,
                        true
                    ),
                    node.Range
                )
            )

            occurrence

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-RawBlockComment ***)
    member this.RawBlockComment(occurrence: SymbolOccurrence) =
        fun (text: string) ->
            (*** define: Value-QualifiedIdentifier-node ***)
            let node =
                this.tryXmlDocAnchor occurrence |> Option.defaultValue occurrence.symbolNode

            node.AddBefore(TriviaNode(TriviaContent.BlockComment($"(*** raw ***)\n{text}\n", true, true), node.Range))

            occurrence

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-HtmlComment ***)
    member this.HtmlComment(occurrence: SymbolOccurrence) =
        fun (htmlElement: FSharp.ViewEngine.HtmlElement) ->
            htmlElement
            |> FSharp.ViewEngine.Render.toString
            |> this.RawBlockComment occurrence


    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-CommandCommentBefore ***)
    member this.CommandCommentBefore(text: string) =
        fun (occurrence: SymbolOccurrence) ->
            (*** define: Value-QualifiedIdentifier-node ***)
            let node = occurrence.symbolNode

            node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "(*** %s ***)" text), node.Range))
            occurrence

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-CommandCommentBeforeAnchored ***)
    member this.CommandCommentBeforeAnchored(text: string) =
        fun (occurrence: SymbolOccurrence) ->
            match this.tryXmlDocAnchor occurrence with
            | Some node ->
                node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "(*** %s ***)" text), node.Range))
                occurrence
            | None -> occurrence |> this.CommandCommentBefore text

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-CommandCommentAfter ***)
    member this.CommandCommentAfter(text: string) =
        fun (occurrence: SymbolOccurrence) ->
            (*** define: Value-QualifiedIdentifier-node ***)
            let node = occurrence.symbolNode

            node.AddAfter(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "(*** %s ***)" text), node.Range))
            occurrence

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-CommandCommentAfterAnchored ***)
    member this.CommandCommentAfterAnchored(text: string) =
        fun (occurrence: SymbolOccurrence) ->
            match this.tryXmlDocAnchor occurrence with
            | Some node ->
                node.AddAfter(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "(*** %s ***)" text), node.Range))
                occurrence
            | None -> occurrence |> this.CommandCommentAfter text

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-DefineComment ***)
    member this.DefineComment(occurrence: SymbolOccurrence) =
        occurrence
        |> this.CommandCommentBeforeAnchored $"define: {occurrence.commandName}"

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-HideComment ***)
    member this.HideComment(occurrence: SymbolOccurrence) =
        occurrence |> this.CommandCommentBeforeAnchored "hide"

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-IncludeComment ***)
    member this.IncludeComment(occurrence: SymbolOccurrence) =
        occurrence
        |> this.CommandCommentBeforeAnchored $"include: {occurrence.commandName}"

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-RawComment ***)
    member this.RawComment(occurrence: SymbolOccurrence) =
        occurrence |> this.CommandCommentBeforeAnchored "raw"

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryDefinitionOccurrenceOf ***)
    member this.tryDefinitionOccurrenceOf(symbol: FSharpSymbol) =
        this.checkFileResults.GetUsesOfSymbolInFile(symbol)
        |> Seq.tryFind (fun usage -> usage.IsFromDefinition)
        |> Option.map this.occurrenceOfUse

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryImplicitConstructorOccurrence ***)
    member this.tryImplicitConstructorOccurrence(typeOccurrence: SymbolOccurrence) =

        match typeOccurrence.tryImplicitConstructor, this.tryXmlDocAnchor typeOccurrence with

        | Some constructor, Some(:? TypeNameNode as typeName) ->
            typeName.ImplicitConstructor
            |> Option.bind (fun constructorNode ->
                this.tryDefinitionOccurrenceOf constructor
                |> Option.map (fun occurrence ->
                    { occurrence with
                        symbolNode = constructorNode
                        syntacticRole = SyntacticRole.ImplicitConstructor }))

        | _ -> None

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryParameterOccurrences ***)
    member this.tryParameterOccurrences(occurrence: SymbolOccurrence) =
        occurrence.tryParameters |> Seq.choose this.tryDefinitionOccurrenceOf

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-tryInstanceMemberOccurrences ***)
    member this.tryInstanceMemberOccurrences(occurrence: SymbolOccurrence) =
        occurrence.tryInstanceMembers |> Seq.choose this.tryDefinitionOccurrenceOf

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-occurrencesContainingName ***)
    member this.occurrencesContainingName(name: string) =
        this.symbolUses
        |> Seq.filter (fun usage -> usage.Symbol.DisplayName.Contains name)
        |> this.usageOccurrences
        |> Seq.toArray

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-occurrencesOfName ***)
    member this.occurrencesOfName(name: string) =
        this.symbolUses
        |> Seq.filter (fun usage -> usage.Symbol.DisplayName = name)
        |> this.usageOccurrences
        |> Seq.toArray

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-occurrencesOfType ***)
    member this.occurrencesOfType(systemType: System.Type) =
        this.symbolUses
        |> Seq.filter (fun usage -> usage.Symbol.DisplayName = systemType.Name)
        |> this.usageOccurrences
        |> SymbolOccurrence.chooseReferentOfType systemType
        |> Seq.toArray

    (*** define: Value-QualifiedIdentifier-this ***)
    (*** define: Function-SingleText-definitionOf ***)
    member this.definitionOf(identifier: string) =
        this.symbolUses
        |> Seq.filter (fun usage -> usage.Symbol.DisplayName = identifier)
        |> Seq.choose PragmaticContext.BindingDefinition.chooser
        |> Seq.exactlyOne
        |> this.occurrenceOfUse

































(*** define: Value-QualifiedIdentifier-sourceFilePath ***)
let sourceFilePath = Path.Combine(__SOURCE_DIRECTORY__, __SOURCE_FILE__)
(*** define: Value-QualifiedIdentifier-signitureFilePath ***)
let signitureFilePath = Path.ChangeExtension(sourceFilePath, ".fsi")

(*** define: Value-QualifiedIdentifier-compiledFilePath ***)
let compiledFilePath = Path.ChangeExtension(sourceFilePath, ".fs")

(*** define: Value-QualifiedIdentifier-docsFilePath ***)
let docsFilePath =
    Path.Combine(Path.GetDirectoryName sourceFilePath, "docs", __SOURCE_FILE__)

(*** define: Value-QualifiedIdentifier-thisScript ***)
let thisScript = FSharpScript.ofCurrentFile ()

thisScript.trySignatureText
|> Option.iter (fun signatureText -> File.WriteAllText(signitureFilePath, signatureText.ToString()))

module xmldoc = xmlDocumentation
(*** define: TypeAbbreviation-QualifiedIdentifier-html ***)
type html = Html
module md = markdownAuthoring.markdownDocumentation

(*** define: Value-QualifiedIdentifier-documentHeading ***)
let documentHeading =
    md.document {
        md.h1 { Path.GetFileNameWithoutExtension __SOURCE_FILE__ }

        md.htmlBlock {
            html.blockquote {
                html._cite "http://literateprogramming.com/"

                html.p {
                    "Let us change our traditional attitude to the construction of programs: Instead of imagining that our main task is to instruct a computer what to do, let us concentrate rather on explaining to human beings what we want a computer to do."
                }
            }

            html.p {
                "Donald Knuth, "
                html.cite { "\"Literate Programming (1984)\" in Literate Programming. CSLI, 1992, pg. 99." }
            }
        }

        md.paragraph { "this is a paragraph test" }
    }



















// thisScript.definitionOccurrences |> Seq.item 1
// thisScript.definitionOccurrences |> Seq.item 2


// definitionSnippetAnchors.[3]

(*** define: Value-QualifiedIdentifier-consolew' ***)
let consolew' = nameof (consolew) |> thisScript.definitionOf
// consolew'.symbol.GetType().Name
consolew' |> thisScript.XmlDocComment
<| xmldoc.comment {
    xmldoc.summary { "Writes text to the console." }

    xmldoc.remarks {
        xmldoc.c { "Console.Write" }
        " alias with a name inspired by printf."
    }

    for parameter in consolew'.tryParameters do
        match parameter.Name with
        | Some "text" -> xmldoc.param "text" { "The text to write to the console." }
        | Some name -> xmldoc.param name { $"TODO add description for {name} parameter" }
        | _ -> printfn "parameter %A is missing a name" parameter
}
|> thisScript.MarkdownComment
|> ignore
(*
<| md.document {
    md.h2 { nameof (consolew) }
    md.h3 { "Explanation" }

    md.paragraph {
        "Since FSharp is functional first, "
        md.codeSpan "printf"
        " is far more commonly used than "
        md.codeSpan "Console.Write"
    }

    md.paragraph {
        "Despite that, the additional cognitive burden of needing to know printf syntax can get in the way."
        "I wanted to be able to use a function named as ergonomically as "
        md.codeSpan "printf"
        " so I patterned "
        md.codeSpan (nameof consolew)
        " to allow easier authoring of interpolated strings"
    }
}


*)


// let occurrencesToComment = thisScript.uncommentedDefinitionOccurrences |> Seq.toArray
(*
html.div {

    html.blockquote {
        html._cite "http://literateprogramming.com/"
        "Let us change our traditional attitude to the construction of programs: Instead of imagining that our main task is to instruct a computer what to do, let us concentrate rather on explaining to human beings what we want a computer to do."
    }

    html.p {
        "Donald Knuth, "
        html.cite { "Literate Programming (1984) in Literate Programming. CSLI, 1992, pg. 99." }
    }
}
|> Render.toString
*)

(*** define: Value-QualifiedIdentifier-definitionSnippetAnchors ***)
let definitionSnippetAnchors =
    thisScript.definitionOccurrences
    |> Seq.skip 1
    |> Seq.choose (fun occurrence ->
        match occurrence.semanticReferent, occurrence.pragmaticContext, occurrence.syntacticRole with
        | _, _, SyntacticRole.ParameterPattern -> None
        | SemanticReferent.Module, PragmaticContext.BindingDefinition, _ -> None
        | SemanticReferent.Value, _, SyntacticRole.NamedBindingPattern -> None
        | SemanticReferent.Value, _, SyntacticRole.QualifiedIdentifier when occurrence.displayName = "_" -> None
        | SemanticReferent.ImplicitConstructor, _, SyntacticRole.QualifiedIdentifier when
            occurrence.displayName = ".ctor"
            ->
            None
        | SemanticReferent.UnionCase, _, _ -> None
        | _ -> Some occurrence)
    |> Seq.toArray
    |> Array.map thisScript.DefineComment


(*** define: Function-QualifiedIdentifier-addDocumentHeading ***)
let addDocumentHeading (node: SyntaxOak.Node) =
    node.AddBefore(
        TriviaNode(
            TriviaContent.BlockComment(sprintf "(**\n%s\n*)" (documentHeading.asString.TrimEnd()), true, true),
            node.Range
        )
    )

    node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine("(*** define: opens ***)"), node.Range))

(*** define: Value-QualifiedIdentifier-scriptModule ***)
let scriptModule = thisScript.oak.ModulesOrNamespaces |> List.exactlyOne

module Ast =
    (*** define: Function-QualifiedIdentifier-MarkdownComment ***)
    let MarkdownComment (markdownDocument: Markdig.Syntax.MarkdownDocument) =
        sprintf "(**\n%s\n*)" (markdownDocument.asString.TrimEnd([| '\r'; '\n' |]))
        |> Ast.ConstantExpr

    (*** define: Function-QualifiedIdentifier-CommandComment ***)
    let CommandComment (text: string) = $"(*** {text} ***)" |> Ast.ConstantExpr

    (*** define: Function-QualifiedIdentifier-DefineComment ***)
    let DefineComment (commandName: string) = CommandComment $"define: {commandName}"

    (*** define: Function-QualifiedIdentifier-IncludeComment ***)
    let IncludeComment (occurrence: SymbolOccurrence) =
        CommandComment $"include: {occurrence.commandName}"

    (*** define: Function-QualifiedIdentifier-IncludeMarkdownComment ***)
    let IncludeMarkdownComment (occurrence: SymbolOccurrence) (markdownDocument: Markdig.Syntax.MarkdownDocument) =
        seq {
            MarkdownComment markdownDocument
            CommandComment $"include: {occurrence.commandName}"
        }

(*** define: Value-QualifiedIdentifier-docsOak ***)
let docsOak =
    Ast.Oak() {
        Ast.AnonymousModule() {
            Ast.MarkdownComment
            <| md.document {
                md.h1 { Path.GetFileNameWithoutExtension __SOURCE_FILE__ }

                md.htmlBlock {
                    html.blockquote {
                        html._cite "http://literateprogramming.com/"

                        html.p {
                            "Let us change our traditional attitude to the construction of programs: Instead of imagining that our main task is to instruct a computer what to do, let us concentrate rather on explaining to human beings what we want a computer to do."
                        }
                    }

                    html.p {
                        "Donald Knuth, "
                        html.cite { "\"Literate Programming (1984)\" in Literate Programming. CSLI, 1992, pg. 99." }
                    }
                }

            }

            Ast.DefineComment "opens"
            Ast.EscapeHatch(scriptModule)

            Ast.MarkdownComment <| md.document { md.h2 { "Declarations" } }

            Ast.MarkdownComment
            <| md.document {
                md.h3 { consolew'.displayName }
                md.paragraph { "What kind of comment would Tierra find useful here I wonder?" }

                md.paragraph {
                    "Writes text to the console."
                    "An ergonomic way to call Console.Write."
                    "I meant for this naming to be similar to how printf stands for print formatted."
                }

            }

            Ast.IncludeComment consolew'
        }
    }
    |> Gen.mkOak


addDocumentHeading scriptModule
File.WriteAllText(docsFilePath, docsOak.fantomasText)



(*** define: Value-QualifiedIdentifier-compiledDeclarations ***)
let compiledDeclarations =
    scriptModule.Declarations
    |> List.filter (function
        | ModuleDecl.HashDirectiveList _ -> false
        | _ -> true)


(*** define: Value-QualifiedIdentifier-compiledOak ***)
let compiledOak =
    Ast.Oak() {
        Ast.Namespace("Doxa.Aletheia.MetaLiterate") {
            for declaration in compiledDeclarations do
                Ast.EscapeHatch(declaration)
        }
        |> _.toImplicit()
    }
    |> Gen.mkOak

(*** define: Value-QualifiedIdentifier-compiledModule ***)
let compiledModule = compiledOak.ModulesOrNamespaces |> List.exactlyOne
addDocumentHeading compiledModule
File.WriteAllText(compiledFilePath, compiledOak.fantomasText)
