(**
# MetaLiterate

<blockquote cite="http://literateprogramming.com/"><p>Let us change our traditional attitude to the construction of programs: Instead of imagining that our main task is to instruct a computer what to do, let us concentrate rather on explaining to human beings what we want a computer to do.</p></blockquote>
<p>Donald Knuth, <cite>&quot;Literate Programming (1984)&quot; CSLI, 1992, pg. 99.</cite></p>
*)

(*** define: load-1-0-1-73 ***)
#load @"D:\https\com\github\eristocrates\ipa\slnx\Doxa\Aletheia\repl.fsx"
(*** define: open-5-0-5-11 ***)
open System
(*** define: open-6-0-6-23 ***)
open System.Collections
(*** define: open-7-0-7-14 ***)
open System.IO
(*** define: open-8-0-8-16 ***)
open System.Linq
(*** define: open-9-0-9-19 ***)
open System.Runtime
(*** define: open-10-0-10-36 ***)
open System.Runtime.CompilerServices
(*** define: open-11-0-11-35 ***)
open System.Runtime.InteropServices
(*** define: open-12-0-12-16 ***)
open System.Text
(*** define: open-13-0-13-27 ***)
open System.Threading.Tasks
(*** define: open-14-0-14-15 ***)
open System.Xml
(*** define: open-18-0-18-17 ***)



open Fabulous.AST
(*** define: open-19-0-19-18 ***)
open Fantomas.Core
(*** define: open-20-0-20-28 ***)
open Fantomas.Core.SyntaxOak
(*** define: open-21-0-21-33 ***)
open FSharp.Compiler.CodeAnalysis
(*** define: open-22-0-22-28 ***)
open FSharp.Compiler.Symbols
(*** define: open-23-0-23-27 ***)
open FSharp.Compiler.Syntax
(*** define: open-24-0-24-33 ***)
open FSharp.Compiler.SyntaxTrivia
(*** define: open-25-0-25-25 ***)
open FSharp.Compiler.Text
(*** define: open-26-0-26-24 ***)
open FSharp.Compiler.Xml
(*** define: open-27-0-27-33 ***)
open FSharp.Formatting.CodeFormat
(*** define: open-28-0-28-31 ***)
open FSharp.Formatting.Literate
(*** define: open-29-0-29-42 ***)
open FSharp.Formatting.Literate.Evaluation
(*** define: open-30-0-30-31 ***)
open FSharp.Formatting.Markdown
(*** define: open-31-0-31-14 ***)
open Humanizer
(*** define: open-32-0-32-18 ***)
open CaseConverter
(*** define: open-33-0-33-20 ***)
open Ionide.ProjInfo
(*** define: open-34-0-34-11 ***)
open LitXml
(*** define: open-35-0-35-20 ***)
open Markdig.Helpers
(*** define: open-36-0-36-20 ***)
open Markdig.Parsers
(*** define: open-37-0-37-32 ***)
open Markdig.Renderers.Normalize
(*** define: open-38-0-38-19 ***)
open Markdig.Syntax
(*** define: open-39-0-39-27 ***)
open Markdig.Syntax.Inlines
(*** define: open-40-0-40-20 ***)
open Mono.Reflection
(*** define: open-41-0-41-22 ***)
open FSharp.ViewEngine
(*** define: let-43-0-43-48 ***)

let consolew (text: string) = Console.Write text
(*** define: let-45-0-45-53 ***)

let consolewl (line: string) = Console.WriteLine line
(*** define: module-47-0-426-36 ***)

module xmlDocumentation =
(*** define: type-50-4-50-51 ***)

    // Content categories. LitXml remains responsible for XML serialization.
    type InlinePart =
        private
(*** define: union-case-50-30-50-51 ***)
        | InlinePart of XmlPart

(*** define: type-51-4-51-47 ***)

    type FlowPart =
        private
(*** define: union-case-51-28-51-47 ***)
        | FlowPart of XmlPart

(*** define: type-52-4-52-53 ***)

    type SectionPart =
        private
(*** define: union-case-52-31-52-53 ***)
        | SectionPart of XmlPart

(*** define: type-53-4-53-57 ***)

    type ListFieldPart =
        private
(*** define: union-case-53-33-53-57 ***)
        | ListFieldPart of XmlPart

(*** define: type-54-4-54-57 ***)

    type ListEntryPart =
        private
(*** define: union-case-54-33-54-57 ***)
        | ListEntryPart of XmlPart

(*** define: type-56-4-59-15 ***)

    type ListKind =
(*** define: union-case-57-8-57-16 ***)
        | Bullet
(*** define: union-case-58-8-58-16 ***)
        | Number
(*** define: union-case-59-8-59-15 ***)
        | Table

(*** define: type-61-4-61-66 ***)

    type ListTypeAttribute =
        private
(*** define: union-case-61-37-61-66 ***)
        | ListTypeAttribute of ListKind

(*** define: type-62-4-62-56 ***)

    type CrefAttribute =
        private
(*** define: union-case-62-33-62-56 ***)
        | CrefAttribute of string

(*** define: type-63-4-63-56 ***)

    type HrefAttribute =
        private
(*** define: union-case-63-33-63-56 ***)
        | HrefAttribute of string

(*** define: type-64-4-64-64 ***)

    type LangwordAttribute =
        private
(*** define: union-case-64-37-64-64 ***)
        | LangwordAttribute of string

(*** define: type-65-4-65-56 ***)

    type PathAttribute =
        private
(*** define: union-case-65-33-65-56 ***)
        | PathAttribute of string

(*** define: type-66-4-66-55 ***)

    type IndexAttribute =
        private
(*** define: union-case-66-34-66-55 ***)
        | IndexAttribute of int

(*** define: let-69-4-69-43 ***)

    // Explicit attributes only where the element has attribute choices.
    let _type kind = ListTypeAttribute kind
(*** define: let-70-4-70-51 ***)
    let _cref identifier = CrefAttribute identifier
(*** define: let-71-4-71-37 ***)
    let _href url = HrefAttribute url
(*** define: let-72-4-72-53 ***)
    let _langword keyword = LangwordAttribute keyword
(*** define: let-73-4-73-41 ***)
    let _path xpath = PathAttribute xpath
(*** define: let-74-4-74-43 ***)
    let _index index = IndexAttribute index
(*** define: let-76-4-76-56 ***)

    let private combiner = ElementBuilder("__combine__")
(*** define: let-78-4-80-90 ***)

    let private combineParts (parts: seq<XmlPart>) : XmlPart =
        parts
        |> Seq.fold (fun state part -> combiner.Combine(state, part)) ElementBuilder.Empty

(*** define: let-82-4-92-29 ***)

    let private element (name: string) (attributes: XmlPart list) (content: XmlPart) : XmlPart =
        let builder = DSL.elem name

        let children =
            seq {
                yield! attributes
                yield content
            }
            |> combineParts

        builder.Run(children)

(*** define: let-94-4-94-72 ***)

    let private emptyElement name = element name [] ElementBuilder.Empty
(*** define: type-97-4-102-99 ***)

    // Shared computation-expression operations.
    type PartsBuilder<'Result>(finish: XmlPart -> 'Result) =
(*** define: member-98-8-98-56 ***)
        member _.Zero() : XmlPart = ElementBuilder.Empty
(*** define: member-99-8-99-87 ***)
        member _.Combine(left: XmlPart, right: XmlPart) = combiner.Combine(left, right)
(*** define: member-100-8-100-57 ***)
        member _.Delay(build: unit -> XmlPart) = build ()
(*** define: member-101-8-101-65 ***)
        member _.Run(content: XmlPart) : 'Result = finish content
(*** define: member-102-8-102-99 ***)
        member _.For(values: seq<'T>, body: 'T -> XmlPart) = values |> Seq.map body |> combineParts

(*** define: type-104-4-109-73 ***)

    type TextBuilder<'Result>(finish: XmlPart -> 'Result) =
(*** define: member-105-8-105-45 ***)
        inherit PartsBuilder<'Result>(finish)
(*** define: member-106-8-106-63 ***)
        member _.Yield(text: string) : XmlPart = DSL.value text

(*** define: member-108-8-109-73 ***)
        member _.YieldFrom(lines: seq<string>) =
            lines |> Seq.map (fun line -> DSL.value line) |> combineParts

(*** define: type-111-4-116-76 ***)

    type InlineBuilder<'Result>(finish: XmlPart -> 'Result) =
(*** define: member-112-8-112-44 ***)
        inherit TextBuilder<'Result>(finish)
(*** define: member-113-8-113-62 ***)
        member _.Yield(InlinePart content) : XmlPart = content

(*** define: member-115-8-116-76 ***)
        member _.YieldFrom(parts: seq<InlinePart>) =
            parts |> Seq.map (fun (InlinePart part) -> part) |> combineParts

(*** define: type-118-4-123-74 ***)

    type FlowBuilder<'Result>(finish: XmlPart -> 'Result) =
(*** define: member-119-8-119-46 ***)
        inherit InlineBuilder<'Result>(finish)
(*** define: member-120-8-120-60 ***)
        member _.Yield(FlowPart content) : XmlPart = content

(*** define: member-122-8-123-74 ***)
        member _.YieldFrom(parts: seq<FlowPart>) =
            parts |> Seq.map (fun (FlowPart part) -> part) |> combineParts

(*** define: type-125-4-130-77 ***)

    type DocumentationBuilder<'Result>(finish: XmlPart -> 'Result) =
(*** define: member-126-8-126-45 ***)
        inherit PartsBuilder<'Result>(finish)
(*** define: member-127-8-127-63 ***)
        member _.Yield(SectionPart content) : XmlPart = content

(*** define: member-129-8-130-77 ***)
        member _.YieldFrom(parts: seq<SectionPart>) =
            parts |> Seq.map (fun (SectionPart part) -> part) |> combineParts

(*** define: let-132-4-133-73 ***)

    let private inlineElement name =
        InlineBuilder(fun content -> InlinePart(element name [] content))

(*** define: let-135-4-136-71 ***)

    let private flowElement name =
        InlineBuilder(fun content -> FlowPart(element name [] content))

(*** define: let-138-4-139-72 ***)

    let private section name =
        FlowBuilder(fun content -> SectionPart(element name [] content))

(*** define: let-141-4-142-101 ***)

    let private namedSection elementName name =
        FlowBuilder(fun content -> SectionPart(element elementName [ DSL.attr "name" name ] content))

(*** define: let-144-4-145-85 ***)

    let private namedInline elementName name =
        InlinePart(element elementName [ DSL.attr "name" name ] ElementBuilder.Empty)

(*** define: let-148-4-148-51 ***)

    // Top-level XML documentation fragment.
    let comment = DocumentationBuilder<XmlPart>(id)
(*** define: let-149-4-149-56 ***)
    let single (SectionPart content) : XmlPart = content
(*** define: let-152-4-152-35 ***)

    // General documentation; member and parameter documentation.
    let summary = section "summary"
(*** define: let-153-4-153-35 ***)
    let remarks = section "remarks"
(*** define: let-154-4-154-35 ***)
    let returns = section "returns"
(*** define: let-155-4-155-46 ***)
    let param name = namedSection "param" name
(*** define: let-156-4-156-51 ***)
    let paramref name = namedInline "paramref" name
(*** define: let-158-4-159-101 ***)

    let exception' cref =
        FlowBuilder(fun content -> SectionPart(element "exception" [ DSL.attr "cref" cref ] content))

(*** define: let-161-4-161-31 ***)

    let value = section "value"
(*** define: let-164-4-164-33 ***)

    // Inline and block formatting.
    let para = flowElement "para"
(*** define: let-165-4-165-29 ***)
    let c = inlineElement "c"
(*** define: let-166-4-166-31 ***)
    let tt = inlineElement "tt"
(*** define: let-167-4-167-29 ***)
    let b = inlineElement "b"
(*** define: let-168-4-168-29 ***)
    let i = inlineElement "i"
(*** define: let-169-4-169-29 ***)
    let u = inlineElement "u"
(*** define: let-170-4-170-42 ***)
    let br = InlinePart(emptyElement "br")
(*** define: let-171-4-171-78 ***)
    let code = TextBuilder(fun content -> FlowPart(element "code" [] content))
(*** define: let-172-4-172-35 ***)
    let example = section "example"
(*** define: let-175-4-176-60 ***)

    // Lists. Strings become <item><description>...</description></item>.
    let private describedItem content =
        element "item" [] (element "description" [] content)

(*** define: type-178-4-181-32 ***)

    type ListPiece =
        private
(*** define: union-case-180-8-180-39 ***)
        | ListKindSelection of ListKind
(*** define: union-case-181-8-181-32 ***)
        | ListContent of XmlPart

(*** define: type-183-4-232-73 ***)

    type ListBuilder(fixedKind: ListKind option) =
(*** define: member-184-8-184-45 ***)
        member _.Zero() : ListPiece list = []
(*** define: member-185-8-185-84 ***)
        member _.Combine(left: ListPiece list, right: ListPiece list) = left @ right
(*** define: member-186-8-186-64 ***)
        member _.Delay(build: unit -> ListPiece list) = build ()
(*** define: member-187-8-187-75 ***)
        member _.Yield(ListTypeAttribute kind) = [ ListKindSelection kind ]

(*** define: member-189-8-190-59 ***)
        member _.Yield(text: string) =
            [ ListContent(describedItem (DSL.value text)) ]

(*** define: member-192-8-192-83 ***)
        member _.Yield(InlinePart content) = [ ListContent(describedItem content) ]
(*** define: member-193-8-193-81 ***)
        member _.Yield(FlowPart content) = [ ListContent(describedItem content) ]
(*** define: member-194-8-194-71 ***)
        member _.Yield(ListEntryPart content) = [ ListContent content ]

(*** define: member-196-8-199-25 ***)
        member _.YieldFrom(entries: seq<ListEntryPart>) =
            entries
            |> Seq.map (fun (ListEntryPart content) -> ListContent content)
            |> Seq.toList

(*** define: member-201-8-202-52 ***)
        member _.For(values: seq<'T>, body: 'T -> ListPiece list) =
            values |> Seq.collect body |> Seq.toList

(*** define: member-204-8-232-73 ***)
        member _.Run(pieces: ListPiece list) : FlowPart =
            let selections =
                pieces
                |> List.choose (function
                    | ListKindSelection kind -> Some kind
                    | _ -> None)

            let kind =
                match fixedKind, selections with
                | Some kind, [] -> kind
                | Some _, _ -> invalidOp "The list kind is already fixed by its builder."
                | None, [ kind ] -> kind
                | None, [] -> invalidOp "list' requires an _type attribute."
                | None, _ -> invalidOp "A list must have exactly one _type attribute."

            let kindText =
                match kind with
                | Bullet -> "bullet"
                | Number -> "number"
                | Table -> "table"

            let content =
                pieces
                |> List.choose (function
                    | ListContent part -> Some part
                    | _ -> None)
                |> combineParts

            FlowPart(element "list" [ DSL.attr "type" kindText ] content)

(*** define: type-234-4-245-80 ***)

    type ListEntryBuilder(elementName: string) =
(*** define: member-235-8-235-105 ***)
        inherit PartsBuilder<ListEntryPart>(fun content -> ListEntryPart(element elementName [] content))
(*** define: member-236-8-236-65 ***)
        member _.Yield(ListFieldPart content) : XmlPart = content

(*** define: member-238-8-239-53 ***)
        member _.Yield(text: string) : XmlPart =
            element "description" [] (DSL.value text)

(*** define: member-241-8-241-87 ***)
        member _.Yield(InlinePart content) : XmlPart = element "description" [] content
(*** define: member-242-8-242-85 ***)
        member _.Yield(FlowPart content) : XmlPart = element "description" [] content

(*** define: member-244-8-245-80 ***)
        member _.YieldFrom(fields: seq<ListFieldPart>) =
            fields |> Seq.map (fun (ListFieldPart part) -> part) |> combineParts

(*** define: let-247-4-248-81 ***)

    let private listField elementName =
        FlowBuilder(fun content -> ListFieldPart(element elementName [] content))

(*** define: let-250-4-250-33 ***)

    let list' = ListBuilder(None)
(*** define: let-251-4-251-45 ***)
    let bulletList = ListBuilder(Some Bullet)
(*** define: let-252-4-252-47 ***)
    let numberedList = ListBuilder(Some Number)
(*** define: let-253-4-253-43 ***)
    let tableList = ListBuilder(Some Table)
(*** define: let-254-4-254-51 ***)
    let listheader = ListEntryBuilder("listheader")
(*** define: let-255-4-255-39 ***)
    let item = ListEntryBuilder("item")
(*** define: let-256-4-256-31 ***)
    let term = listField "term"
(*** define: let-257-4-257-45 ***)
    let description = listField "description"
(*** define: type-260-4-264-36 ***)

    // References. Only a single _href, _cref, or (for see) _langword is accepted.
    type ReferenceKind =
        private
(*** define: union-case-262-8-262-33 ***)
        | CodeReference of string
(*** define: union-case-263-8-263-32 ***)
        | WebReference of string
(*** define: union-case-264-8-264-36 ***)
        | KeywordReference of string

(*** define: type-266-4-269-37 ***)

    type ReferencePiece =
        private
(*** define: union-case-268-8-268-42 ***)
        | ReferenceTarget of ReferenceKind
(*** define: union-case-269-8-269-37 ***)
        | ReferenceContent of XmlPart

(*** define: type-271-4-317-62 ***)

    type ReferenceBuilder<'Result>(elementName: string, finish: XmlPart -> 'Result) =
(*** define: member-272-8-272-50 ***)
        member _.Zero() : ReferencePiece list = []
(*** define: member-273-8-273-94 ***)
        member _.Combine(left: ReferencePiece list, right: ReferencePiece list) = left @ right
(*** define: member-274-8-274-69 ***)
        member _.Delay(build: unit -> ReferencePiece list) = build ()

(*** define: member-276-8-277-56 ***)
        member _.Yield(CrefAttribute reference) =
            [ ReferenceTarget(CodeReference reference) ]

(*** define: member-279-8-280-55 ***)
        member _.Yield(HrefAttribute reference) =
            [ ReferenceTarget(WebReference reference) ]

(*** define: member-282-8-282-75 ***)
        member _.Yield(text: string) = [ ReferenceContent(DSL.value text) ]
(*** define: member-283-8-283-73 ***)
        member _.Yield(InlinePart content) = [ ReferenceContent content ]

(*** define: member-285-8-286-91 ***)
        member _.YieldFrom(parts: seq<InlinePart>) =
            parts |> Seq.map (fun (InlinePart part) -> ReferenceContent part) |> Seq.toList

(*** define: member-288-8-289-52 ***)
        member _.For(values: seq<'T>, body: 'T -> ReferencePiece list) =
            values |> Seq.collect body |> Seq.toList

(*** define: member-291-8-317-62 ***)
        member _.Run(pieces: ReferencePiece list) : 'Result =
            let references =
                pieces
                |> List.choose (function
                    | ReferenceTarget reference -> Some reference
                    | _ -> None)

            let reference =
                match references with
                | [ reference ] -> reference
                | [] -> invalidOp $"{elementName} requires exactly one reference attribute."
                | _ -> invalidOp $"{elementName} cannot contain multiple reference attributes."

            let attribute =
                match reference with
                | CodeReference value -> DSL.attr "cref" value
                | WebReference value -> DSL.attr "href" value
                | KeywordReference value -> DSL.attr "langword" value

            let content =
                pieces
                |> List.choose (function
                    | ReferenceContent part -> Some part
                    | _ -> None)
                |> combineParts

            finish (element elementName [ attribute ] content)

(*** define: type-319-4-323-57 ***)

    type SeeBuilder() =
(*** define: member-320-8-320-63 ***)
        inherit ReferenceBuilder<InlinePart>("see", InlinePart)

(*** define: member-322-8-323-57 ***)
        member _.Yield(LangwordAttribute keyword) =
            [ ReferenceTarget(KeywordReference keyword) ]

(*** define: type-325-4-326-69 ***)

    type SeeAlsoBuilder() =
(*** define: member-326-8-326-69 ***)
        inherit ReferenceBuilder<SectionPart>("seealso", SectionPart)

(*** define: let-328-4-328-26 ***)

    let see = SeeBuilder()
(*** define: let-329-4-329-34 ***)
    let seealso = SeeAlsoBuilder()
(*** define: let-331-4-332-94 ***)

    let a href =
        InlineBuilder(fun content -> InlinePart(element "a" [ DSL.attr "href" href ] content))

(*** define: type-335-4-338-34 ***)

    // Documentation reuse.
    type InheritdocPiece =
        private
(*** define: union-case-337-8-337-39 ***)
        | InheritdocReference of string
(*** define: union-case-338-8-338-34 ***)
        | InheritdocPath of string

(*** define: type-340-4-369-77 ***)

    type InheritdocBuilder() =
(*** define: member-341-8-341-51 ***)
        member _.Zero() : InheritdocPiece list = []
(*** define: member-342-8-342-96 ***)
        member _.Combine(left: InheritdocPiece list, right: InheritdocPiece list) = left @ right
(*** define: member-343-8-343-70 ***)
        member _.Delay(build: unit -> InheritdocPiece list) = build ()
(*** define: member-344-8-344-83 ***)
        member _.Yield(CrefAttribute reference) = [ InheritdocReference reference ]
(*** define: member-345-8-345-68 ***)
        member _.Yield(PathAttribute path) = [ InheritdocPath path ]

(*** define: member-347-8-369-77 ***)
        member _.Run(pieces: InheritdocPiece list) : SectionPart =
            let references =
                pieces
                |> List.choose (function
                    | InheritdocReference value -> Some value
                    | _ -> None)

            let paths =
                pieces
                |> List.choose (function
                    | InheritdocPath value -> Some value
                    | _ -> None)

            if List.length references > 1 || List.length paths > 1 then
                invalidOp "inheritdoc accepts at most one _cref and one _path."

            let attributes =
                [
                    for value in references do
                        yield DSL.attr "cref" value
                    for value in paths do
                        yield DSL.attr "path" value
                ]

            SectionPart(element "inheritdoc" attributes ElementBuilder.Empty)

(*** define: let-371-4-371-40 ***)

    let inheritdoc = InheritdocBuilder()
(*** define: let-373-4-374-106 ***)

    let include' file path =
        SectionPart(element "include" [ DSL.attr "file" file; DSL.attr "path" path ] ElementBuilder.Empty)

(*** define: let-377-4-377-54 ***)

    // Generic parameters and other .NET tags.
    let typeparam name = namedSection "typeparam" name
(*** define: let-378-4-378-59 ***)
    let typeparamref name = namedInline "typeparamref" name
(*** define: let-380-4-381-102 ***)

    let permission cref =
        FlowBuilder(fun content -> SectionPart(element "permission" [ DSL.attr "cref" cref ] content))

(*** define: let-383-4-383-33 ***)

    let safety = section "safety"
(*** define: let-386-4-387-91 ***)

    // FSharp.Formatting extensions.
    let namespacedoc =
        DocumentationBuilder(fun content -> SectionPart(element "namespacedoc" [] content))

(*** define: let-389-4-389-53 ***)

    let exclude = SectionPart(emptyElement "exclude")
(*** define: type-391-4-394-36 ***)

    type CategoryPiece =
        private
(*** define: union-case-393-8-393-30 ***)
        | CategoryIndex of int
(*** define: union-case-394-8-394-36 ***)
        | CategoryContent of XmlPart

(*** define: type-396-4-424-62 ***)

    type CategoryBuilder() =
(*** define: member-397-8-397-49 ***)
        member _.Zero() : CategoryPiece list = []
(*** define: member-398-8-398-92 ***)
        member _.Combine(left: CategoryPiece list, right: CategoryPiece list) = left @ right
(*** define: member-399-8-399-68 ***)
        member _.Delay(build: unit -> CategoryPiece list) = build ()
(*** define: member-400-8-400-70 ***)
        member _.Yield(IndexAttribute index) = [ CategoryIndex index ]
(*** define: member-401-8-401-74 ***)
        member _.Yield(text: string) = [ CategoryContent(DSL.value text) ]
(*** define: member-402-8-402-72 ***)
        member _.Yield(InlinePart content) = [ CategoryContent content ]

(*** define: member-404-8-424-62 ***)
        member _.Run(pieces: CategoryPiece list) : SectionPart =
            let indexes =
                pieces
                |> List.choose (function
                    | CategoryIndex value -> Some value
                    | _ -> None)

            let attributes =
                match indexes with
                | [] -> []
                | [ index ] -> [ DSL.attr "index" index ]
                | _ -> invalidOp "category accepts at most one _index attribute."

            let content =
                pieces
                |> List.choose (function
                    | CategoryContent part -> Some part
                    | _ -> None)
                |> combineParts

            SectionPart(element "category" attributes content)

(*** define: let-426-4-426-36 ***)

    let category = CategoryBuilder()

(*** define: module-428-0-802-21 ***)

module markdownAuthoring =
(*** define: type-429-4-435-12 ***)

    type ATXHeading =
(*** define: union-case-430-8-430-12 ***)
        | H1
(*** define: union-case-431-8-431-12 ***)
        | H2
(*** define: union-case-432-8-432-12 ***)
        | H3
(*** define: union-case-433-8-433-12 ***)
        | H4
(*** define: union-case-434-8-434-12 ***)
        | H5
(*** define: union-case-435-8-435-12 ***)
        | H6

(*** define: type-437-4-440-18 ***)

    type BulletMarker =
(*** define: union-case-438-8-438-16 ***)
        | Hyphen
(*** define: union-case-439-8-439-14 ***)
        | Plus
(*** define: union-case-440-8-440-18 ***)
        | Asterisk

(*** define: type-442-4-444-21 ***)

    type OrderedDelimiter =
(*** define: union-case-443-8-443-16 ***)
        | Period
(*** define: union-case-444-8-444-21 ***)
        | Parenthesis

(*** define: type-446-4-448-43 ***)

    type ListMarker =
(*** define: union-case-447-8-447-35 ***)
        | Unordered of BulletMarker
(*** define: union-case-448-8-448-43 ***)
        | Ordered of int * OrderedDelimiter

(*** define: type-450-4-452-15 ***)

    type ListSpacing =
(*** define: union-case-451-8-451-15 ***)
        | Tight
(*** define: union-case-452-8-452-15 ***)
        | Loose

(*** define: type-454-4-456-15 ***)

    type CodeFenceMarker =
(*** define: union-case-455-8-455-18 ***)
        | Backtick
(*** define: union-case-456-8-456-15 ***)
        | Tilde

(*** define: type-459-4-459-69 ***)

    // Keep list items distinct from ordinary blocks.
    type MarkdownListItem =
        private
(*** define: union-case-459-36-459-69 ***)
        | MarkdownListItem of ListItemBlock

(*** define: type-461-4-464-33 ***)

    type MarkdownListInstruction =
(*** define: union-case-462-8-462-26 ***)
        | NewItem of Block
(*** define: union-case-463-8-463-42 ***)
        | ExplicitItem of MarkdownListItem
(*** define: union-case-464-8-464-33 ***)
        | NestedList of ListBlock

(*** define: type-467-4-490-89 ***)


    type MarkdownListBuilder(construct: MarkdownListInstruction list -> ListBlock) =

(*** define: member-469-8-476-43 ***)
        member _.Yield(text: string) =
            let paragraph = ParagraphBlock()
            let content = ContainerInline()

            content.AppendChild(LiteralInline(text)) |> ignore
            paragraph.Inline <- content

            [ NewItem(paragraph :> Block) ]

(*** define: member-478-8-478-56 ***)
        member _.Yield(block: Block) = [ NewItem block ]

(*** define: member-480-8-480-70 ***)
        member _.Yield(item: MarkdownListItem) = [ ExplicitItem item ]

(*** define: member-482-8-482-65 ***)
        member _.Yield(nested: ListBlock) = [ NestedList nested ]

(*** define: member-484-8-484-28 ***)
        member _.Zero() = []

(*** define: member-486-8-486-52 ***)
        member _.Combine(left, right) = left @ right

(*** define: member-488-8-488-78 ***)
        member _.Delay(build: unit -> MarkdownListInstruction list) = build ()

(*** define: member-490-8-490-89 ***)
        member _.Run(instructions: MarkdownListInstruction list) = construct instructions

(*** define: type-493-4-505-64 ***)
    // Reusable computation-expression infrastructure

    type MarkdownChildrenBuilder<'Child, 'Result>(construct: 'Child list -> 'Result) =

(*** define: member-495-8-495-49 ***)
        member _.Yield(child: 'Child) = [ child ]

(*** define: member-497-8-497-71 ***)
        member _.YieldFrom(children: seq<'Child>) = List.ofSeq children

(*** define: member-499-8-499-28 ***)
        member _.Zero() = []

(*** define: member-501-8-501-52 ***)
        member _.Combine(left, right) = left @ right

(*** define: member-503-8-503-61 ***)
        member _.Delay(build: unit -> 'Child list) = build ()

(*** define: member-505-8-505-64 ***)
        member _.Run(children: 'Child list) = construct children

(*** define: type-508-4-512-86 ***)


    type MarkdownInlineBuilder<'Result>(construct: Inline list -> 'Result) =

(*** define: member-510-8-510-67 ***)
        inherit MarkdownChildrenBuilder<Inline, 'Result>(construct)

(*** define: member-512-8-512-86 ***)
        member _.Yield(text: string) : Inline list = [ LiteralInline(text) :> Inline ]

(*** define: type-515-4-517-66 ***)


    type MarkdownBlockBuilder<'Result>(construct: Block list -> 'Result) =

(*** define: member-517-8-517-66 ***)
        inherit MarkdownChildrenBuilder<Block, 'Result>(construct)

(*** define: module-519-4-802-21 ***)

    module markdownDocumentation =
(*** define: let-523-8-526-54 ***)

        // Internal Markdig construction

        let private appendInlines (container: ContainerInline) (children: Inline list) =

            for child in children do
                container.AppendChild(child) |> ignore

(*** define: let-528-8-531-21 ***)

        let private inlineContainer children =
            let container = ContainerInline()
            appendInlines container children
            container

(*** define: let-533-8-536-36 ***)

        let private appendBlocks (container: ContainerBlock) (children: Block list) =

            for child in children do
                container.Add(child)

(*** define: let-538-8-554-32 ***)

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

(*** define: let-560-8-575-30 ***)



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

(*** define: let-577-8-577-27 ***)

        let h1 = heading H1
(*** define: let-578-8-578-27 ***)
        let h2 = heading H2
(*** define: let-579-8-579-27 ***)
        let h3 = heading H3
(*** define: let-580-8-580-27 ***)
        let h4 = heading H4
(*** define: let-581-8-581-27 ***)
        let h5 = heading H5
(*** define: let-582-8-582-27 ***)
        let h6 = heading H6
(*** define: let-587-8-591-30 ***)


        // Paragraphs

        let paragraph =
            MarkdownInlineBuilder<Block>(fun children ->
                let node = ParagraphBlock()
                node.Inline <- inlineContainer children
                node :> Block)

(*** define: let-596-8-603-31 ***)


        // Emphasis

        let private emphasisBuilder count =
            MarkdownInlineBuilder<Inline>(fun children ->
                let node = EmphasisInline()
                node.DelimiterChar <- '*'
                node.DelimiterCount <- count

                appendInlines node children
                node :> Inline)

(*** define: let-605-8-605-40 ***)

        let emphasis = emphasisBuilder 1
(*** define: let-606-8-606-38 ***)
        let strong = emphasisBuilder 2
(*** define: let-611-8-615-26 ***)


        // Inline leaf constructs

        let codeSpan (value: string) : Inline =
            let node = CodeInline(value)
            node.Delimiter <- '`'
            node.DelimiterCount <- 1
            node :> Inline

(*** define: let-617-8-620-26 ***)

        let softBreak () : Inline =
            let node = LineBreakInline()
            node.IsHard <- false
            node :> Inline

(*** define: let-622-8-626-26 ***)

        let hardBreak () : Inline =
            let node = LineBreakInline()
            node.IsHard <- true
            node.IsBackslash <- true
            node :> Inline

(*** define: let-628-8-628-79 ***)

        let htmlInlineText (html: string) : Inline = HtmlInline(html) :> Inline
(*** define: let-631-8-636-34 ***)


        let htmlInline =
            MarkdownChildrenBuilder<FSharp.ViewEngine.HtmlElement, Inline>(fun elements ->
                elements
                |> List.map FSharp.ViewEngine.Render.toString
                |> String.concat ""
                |> htmlInlineText)

(*** define: let-638-8-638-75 ***)

        let autolink (url: string) : Inline = AutolinkInline(url) :> Inline
(*** define: let-640-8-643-26 ***)

        let emailLink (address: string) : Inline =
            let node = AutolinkInline(address)
            node.IsEmail <- true
            node :> Inline

(*** define: let-648-8-658-31 ***)


        // Links and images

        let private linkBuilder (isImage: bool) (url: string) (title: string option) =

            MarkdownInlineBuilder<Inline>(fun children ->
                let node = LinkInline()
                node.IsImage <- isImage
                node.Url <- url

                title |> Option.iter (fun value -> node.Title <- value)

                appendInlines node children
                node :> Inline)

(*** define: let-660-8-660-49 ***)

        let link url = linkBuilder false url None
(*** define: let-661-8-661-69 ***)
        let titledLink url title = linkBuilder false url (Some title)
(*** define: let-663-8-663-49 ***)

        let image url = linkBuilder true url None
(*** define: let-664-8-664-69 ***)
        let titledImage url title = linkBuilder true url (Some title)
(*** define: let-666-8-671-31 ***)

        let referenceLink (label: string) =
            MarkdownInlineBuilder<Inline>(fun children ->
                let node = LinkInline()
                node.Label <- label
                appendInlines node children
                node :> Inline)

(*** define: let-673-8-674-62 ***)

        let referenceDefinition label url : Block =
            LinkReferenceDefinition(label, url, null) :> Block

(*** define: let-679-8-684-30 ***)


        // Block quotations

        let quote =
            MarkdownBlockBuilder<Block>(fun children ->
                let node = QuoteBlock(QuoteBlockParser())
                node.QuoteChar <- '>'
                appendBlocks node children
                node :> Block)

(*** define: let-689-8-693-25 ***)


        // Thematic breaks

        let thematicBreak () : Block =
            let node = ThematicBreakBlock(ThematicBreakParser())
            node.ThematicChar <- '-'
            node.ThematicCharCount <- 3
            node :> Block

(*** define: let-698-8-711-25 ***)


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

(*** define: let-713-8-713-80 ***)

        let fencedCode language source = fencedCodeWith Backtick language source
(*** define: let-718-8-721-25 ***)


        // Raw HTML blocks

        let htmlBlockText (html: string) : Block =
            let node = HtmlBlock(HtmlBlockParser())
            setRawLines node html
            node :> Block

(*** define: let-723-8-728-33 ***)

        let htmlBlock =
            MarkdownChildrenBuilder<FSharp.ViewEngine.HtmlElement, Block>(fun elements ->
                elements
                |> List.map FSharp.ViewEngine.Render.toString
                |> String.concat "\n"
                |> htmlBlockText)

(*** define: let-731-8-735-38 ***)
        // Lists and list items

        let listItem =
            MarkdownBlockBuilder<MarkdownListItem>(fun children ->
                let node = ListItemBlock(ListBlockParser())
                appendBlocks node children
                MarkdownListItem node)

(*** define: let-738-8-787-21 ***)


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

(*** define: let-789-8-789-54 ***)

        let bulletList = list (Unordered Hyphen) Tight
(*** define: let-790-8-790-58 ***)
        let numberedList = list (Ordered(1, Period)) Tight
(*** define: let-792-8-792-59 ***)

        let looseBulletList = list (Unordered Hyphen) Loose
(*** define: let-793-8-793-63 ***)
        let looseNumberedList = list (Ordered(1, Period)) Loose
(*** define: let-798-8-802-21 ***)


        // Document root

        let document =
            MarkdownBlockBuilder<MarkdownDocument>(fun children ->
                let node = MarkdownDocument()
                appendBlocks node children
                node)

(*** define: type-806-0-811-25 ***)



type MarkdownDocument with
(*** define: member-807-4-811-25 ***)
    member this.asString =
        use writer = new StringWriter()
        let renderer = NormalizeRenderer(writer)
        renderer.Render(this) |> ignore
        writer.ToString()

(*** define: module-813-0-814-71 ***)

module FSharpSource =
(*** define: let-814-4-814-71 ***)
    let TypeChecker = FSharpChecker.Create(keepAssemblyContents = true)

(*** define: type-816-0-819-91 ***)

type Oak with

(*** define: member-818-4-818-74 ***)
    member this.scriptModule = this.ModulesOrNamespaces |> List.exactlyOne
(*** define: member-819-4-819-91 ***)
    member this.fantomasText = CodeFormatter.FormatOakAsync(this) |> Async.RunSynchronously

(*** define: type-821-0-846-60 ***)

type SyntaxOak.Node with
(*** define: member-822-4-829-23 ***)
    member this.DescendantsAndSelf =
        seq {
            yield this

            for child in this.Children do
                yield! child.DescendantsAndSelf
        }
        |> Seq.distinct

(*** define: member-831-4-832-69 ***)
    member this.hasXmlDocProperty =
        (this.GetType().GetProperty("XmlDoc") |> Option.ofObj).IsSome

(*** define: member-834-4-841-25 ***)
    member this.hasPrecedingComment =
        this.ContentBefore
        |> Seq.exists (fun trivia ->
            match trivia.Content with
            | TriviaContent.BlockComment _
            | TriviaContent.CommentOnSingleLine _
            | TriviaContent.CommentOnSingleLineWithLeadingNewlines _ -> true
            | _ -> false)

(*** define: member-843-4-846-60 ***)
    member this.hasXmlDocumentation =
        match this.GetType().GetProperty("XmlDoc") with
        | null -> false
        | property -> not (isNull (property.GetValue(this)))

(*** define: type-850-0-894-19 ***)



type FSharpSymbolUse with
(*** define: member-851-4-854-19 ***)
    member this.tryEntity =
        match this.Symbol with
        | :? FSharpEntity as entity -> Some entity
        | _ -> None

(*** define: member-856-4-859-19 ***)
    member this.tryUnionCase =
        match this.Symbol with
        | :? FSharpUnionCase as entity -> Some entity
        | _ -> None

(*** define: member-861-4-864-19 ***)
    member this.tryField =
        match this.Symbol with
        | :? FSharpField as entity -> Some entity
        | _ -> None

(*** define: member-866-4-869-19 ***)
    member this.tryMemberOrFunctionOrValue =
        match this.Symbol with
        | :? FSharpMemberOrFunctionOrValue as entity -> Some entity
        | _ -> None

(*** define: member-871-4-874-19 ***)
    member this.tryParameter =
        match this.Symbol with
        | :? FSharpParameter as entity -> Some entity
        | _ -> None

(*** define: member-876-4-879-19 ***)
    member this.tryGenericParameter =
        match this.Symbol with
        | :? FSharpGenericParameter as entity -> Some entity
        | _ -> None

(*** define: member-881-4-884-19 ***)
    member this.tryStaticParameter =
        match this.Symbol with
        | :? FSharpStaticParameter as entity -> Some entity
        | _ -> None

(*** define: member-886-4-889-19 ***)
    member this.tryGenericParameterMemberConstraint =
        match this.Symbol with
        | :? FSharpGenericParameterMemberConstraint as entity -> Some entity
        | _ -> None

(*** define: member-891-4-894-19 ***)
    member this.tryActivePatternCase =
        match this.Symbol with
        | :? FSharpActivePatternCase as entity -> Some entity
        | _ -> None

(*** define: type-897-0-899-88 ***)


type NodeBase with
(*** define: member-898-4-899-88 ***)
    member this.childTypeNames =
        this.Children |> Array.map (fun child -> child.GetType().Name) |> Array.distinct

(*** define: type-902-0-1015-27 ***)


type SymbolOccurrence =
    {
(*** define: record-field-903-6-903-34 ***)
        fantomasNode: SyntaxOak.Node
(*** define: record-field-904-6-904-32 ***)
        symbolUse: FSharpSymbolUse
(*** define: record-field-905-6-905-40 ***)
        semanticReferent: SemanticReferent
(*** define: record-field-906-6-906-40 ***)
        pragmaticContext: PragmaticContext
(*** define: record-field-907-6-907-34 ***)
        syntacticRole: SyntacticRole
    }

(*** define: member-909-4-909-44 ***)
    member this.range = this.symbolUse.Range
(*** define: member-910-4-910-46 ***)
    member this.symbol = this.symbolUse.Symbol
(*** define: member-911-4-911-53 ***)
    member this.lexicalForm = this.symbol.DisplayName

(*** define: member-913-4-914-96 ***)
    member this.commandName =
        $"{this.semanticReferent.ToString()}-{this.syntacticRole.ToString()}-{this.lexicalForm}"

(*** define: member-916-4-929-19 ***)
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


(*** define: member-932-4-936-16 ***)
    member this.tryEntity =
        try
            Some(this.symbol :?> FSharpEntity)
        with _ ->
            None

(*** define: member-938-4-941-19 ***)
    member this.tryMember =
        match this.symbol with
        | :? FSharpMemberOrFunctionOrValue as memberSymbol when memberSymbol.IsMember -> Some memberSymbol
        | _ -> None

(*** define: member-943-4-946-19 ***)
    member this.tryFunction =
        match this.symbol with
        | :? FSharpMemberOrFunctionOrValue as functionSymbol when functionSymbol.IsFunction -> Some functionSymbol
        | _ -> None

(*** define: member-948-4-951-19 ***)
    member this.tryValue =
        match this.symbol with
        | :? FSharpMemberOrFunctionOrValue as valueSymbol when valueSymbol.IsValue -> Some valueSymbol
        | _ -> None

(*** define: member-953-4-959-27 ***)
    member this.tryMembers =
        match this.tryEntity with
        | Some entity ->
            entity.MembersFunctionsAndValues
            |> Seq.cast<FSharpMemberOrFunctionOrValue>
            |> Seq.filter (fun symbol -> symbol.IsMember)
        | None -> Seq.empty

(*** define: member-961-4-962-77 ***)
    member this.tryInstanceMembers =
        this.tryMembers |> Seq.filter (fun symbol -> symbol.IsInstanceMember)

(*** define: member-964-4-965-81 ***)
    member this.tryStaticMembers =
        this.tryMembers |> Seq.filter (fun symbol -> not symbol.IsInstanceMember)

(*** define: member-967-4-968-74 ***)
    member this.tryConstructors =
        this.tryMembers |> Seq.filter (fun symbol -> symbol.IsConstructor)

(*** define: member-970-4-971-87 ***)
    member this.tryImplicitConstructors =
        this.tryConstructors |> Seq.filter (fun symbol -> symbol.IsImplicitConstructor)

(*** define: member-973-4-977-60 ***)
    member this.tryImplicitConstructor =
        if this.tryImplicitConstructors.Count() = 0 then
            None
        else
            this.tryImplicitConstructors |> Seq.head |> Some

(*** define: member-979-4-983-24 ***)
    member this.tryParameters =
        match this.symbol with
        | :? FSharpMemberOrFunctionOrValue as functionOrMember ->
            functionOrMember.CurriedParameterGroups |> Seq.collect id
        | _ -> Seq.empty

(*** define: member-985-4-991-27 ***)
    member this.tryFunctions =
        match this.tryEntity with
        | Some entity ->
            entity.MembersFunctionsAndValues
            |> Seq.cast<FSharpMemberOrFunctionOrValue>
            |> Seq.filter (fun symbol -> symbol.IsFunction)
        | None -> Seq.empty

(*** define: member-993-4-999-27 ***)
    member this.tryValues =
        match this.tryEntity with
        | Some entity ->
            entity.MembersFunctionsAndValues
            |> Seq.cast<FSharpMemberOrFunctionOrValue>
            |> Seq.filter (fun symbol -> symbol.IsValue)
        | None -> Seq.empty

(*** define: member-1001-4-1007-27 ***)
    member this.tryProperties =
        match this.tryEntity with
        | Some entity ->
            entity.MembersFunctionsAndValues
            |> Seq.cast<FSharpMemberOrFunctionOrValue>
            |> Seq.filter (fun symbol -> symbol.IsProperty)
        | None -> Seq.empty

(*** define: member-1009-4-1015-27 ***)
    member this.tryMethods =
        match this.tryEntity with
        | Some entity ->
            entity.MembersFunctionsAndValues
            |> Seq.cast<FSharpMemberOrFunctionOrValue>
            |> Seq.filter (fun symbol -> symbol.IsMethod)
        | None -> Seq.empty

(*** define: type-1017-0-1056-19 ***)

and [<RequireQualifiedAccess>] PragmaticContext =
(*** define: union-case-1018-4-1018-9 ***)
    | Use
(*** define: union-case-1019-4-1019-15 ***)
    | Attribute
(*** define: union-case-1020-4-1020-27 ***)
    | ComputationExpression
(*** define: union-case-1021-4-1021-23 ***)
    | BindingDefinition
(*** define: union-case-1022-4-1022-32 ***)
    | DispatchSlotImplementation
(*** define: union-case-1023-4-1023-19 ***)
    | OpenStatement
(*** define: union-case-1024-4-1024-13 ***)
    | Pattern
(*** define: union-case-1025-4-1025-15 ***)
    | UseInType
(*** define: union-case-1026-4-1026-13 ***)
    | Unknown

(*** define: member-1028-4-1038-39 ***)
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

(*** define: member-1040-4-1044-16 ***)
    member this.chooser(occurrence: SymbolOccurrence) =
        if occurrence.pragmaticContext = this then
            Some occurrence
        else
            None

(*** define: member-1046-4-1056-19 ***)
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

(*** define: type-1059-0-1195-16 ***)


and [<RequireQualifiedAccess>] SemanticReferent =

    // Namespaces and modules
(*** define: union-case-1062-4-1062-15 ***)
    | Namespace
(*** define: union-case-1063-4-1063-12 ***)
    | Module

    // Type declarations
(*** define: union-case-1066-4-1066-11 ***)
    | Class
(*** define: union-case-1067-4-1067-12 ***)
    | Struct
(*** define: union-case-1068-4-1068-15 ***)
    | Interface
(*** define: union-case-1069-4-1069-12 ***)
    | Record
(*** define: union-case-1070-4-1070-11 ***)
    | Union
(*** define: union-case-1071-4-1071-10 ***)
    | Enum
(*** define: union-case-1072-4-1072-14 ***)
    | Delegate
(*** define: union-case-1073-4-1073-15 ***)
    | Exception
(*** define: union-case-1074-4-1074-22 ***)
    | TypeAbbreviation
(*** define: union-case-1075-4-1075-13 ***)
    | Measure
(*** define: union-case-1076-4-1076-17 ***)
    | OtherEntity

    // Discriminated union cases
(*** define: union-case-1079-4-1079-15 ***)
    | UnionCase

    // Fields
(*** define: union-case-1082-4-1082-11 ***)
    | Field
(*** define: union-case-1083-4-1083-17 ***)
    | RecordField
(*** define: union-case-1084-4-1084-26 ***)
    | AnonymousRecordField
(*** define: union-case-1085-4-1085-20 ***)
    | UnionCaseField
(*** define: union-case-1086-4-1086-14 ***)
    | EnumCase

    // Constructors
(*** define: union-case-1089-4-1089-17 ***)
    | Constructor
(*** define: union-case-1090-4-1090-25 ***)
    | ImplicitConstructor

    // Members
(*** define: union-case-1093-4-1093-12 ***)
    | Member
(*** define: union-case-1094-4-1094-12 ***)
    | Method
(*** define: union-case-1095-4-1095-14 ***)
    | Property
(*** define: union-case-1096-4-1096-11 ***)
    | Event
(*** define: union-case-1097-4-1097-21 ***)
    | ExtensionMethod
(*** define: union-case-1098-4-1098-23 ***)
    | ExtensionProperty

    // Functions and values
(*** define: union-case-1101-4-1101-14 ***)
    | Function
(*** define: union-case-1102-4-1102-11 ***)
    | Value
(*** define: union-case-1103-4-1103-19 ***)
    | ActivePattern
(*** define: union-case-1104-4-1104-17 ***)
    | OtherMember

    // Parameters
(*** define: union-case-1107-4-1107-15 ***)
    | Parameter
(*** define: union-case-1108-4-1108-22 ***)
    | GenericParameter
(*** define: union-case-1109-4-1109-37 ***)
    | StaticallyResolvedTypeParameter
(*** define: union-case-1110-4-1110-22 ***)
    | MeasureParameter
(*** define: union-case-1111-4-1111-21 ***)
    | StaticParameter

    // Generic constraints
(*** define: union-case-1114-4-1114-29 ***)
    | GenericMemberConstraint

    // Active pattern cases
(*** define: union-case-1117-4-1117-23 ***)
    | ActivePatternCase

    // Unrecognized compiler symbols
(*** define: union-case-1120-4-1120-11 ***)
    | Other

(*** define: member-1122-4-1189-42 ***)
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

(*** define: member-1191-4-1195-16 ***)
    member this.chooser(occurrence: SymbolOccurrence) =
        if occurrence.semanticReferent = this then
            Some occurrence
        else
            None

(*** define: type-1197-0-1769-16 ***)

and [<RequireQualifiedAccess>] SyntacticRole =
(*** define: union-case-1198-4-1199-22 ***)
    /// "Example: `as self` — the self-identifier binding at the end of an implicit constructor parameter list."
    | AsSelfIdentifier
(*** define: union-case-1200-4-1201-19 ***)
    /// "The content from [< to >]"
    | AttributeList
(*** define: union-case-1202-4-1203-15 ***)
    /// "Example: `[ ]` — a single attribute inside an attribute list. Target is the optional `return:`, `assembly:`, etc. prefix."
    | Attribute
(*** define: union-case-1204-4-1205-17 ***)
    /// "A `let … and …` group of mutually recursive bindings, or a sequence of `use` bindings."
    | BindingList
(*** define: union-case-1206-4-1207-13 ***)
    /// "Example: `let inline private f<'T> (x: 'T) : int = ...` — a value/function/member binding. Covers `let`, `use`, `and`, `member`, `static member`, etc. depending on LeadingKeyword ."
    | Binding
(*** define: union-case-1208-4-1209-23 ***)
    /// "Example: `: int` — the explicit return type annotation on a binding (the colon token + type)."
    | BindingReturnInfo
(*** define: union-case-1210-4-1211-15 ***)
    /// "The argument of a call within a chain — either a parenthesised expression or unit."
    | ChainCall
(*** define: union-case-1212-4-1213-18 ***)
    /// "A single dot-prefixed step in a member-access or call chain. Every step is reached through a . ; the dot is an explicit so that trivia (comments, blank lines) attached to it are preserved during formatting. A segment is always intermediate : the final call of a chain is the ExprChain.Terminal , never a segment here. That is why DotApplication (an intermediate call) is distinct from DotMember (plain access) — the distinction the layout cares about (navigation vs. action) is then visible in the shape of the data itself."
    | ChainSegment
(*** define: union-case-1214-4-1215-19 ***)
    /// "Controls whether and how a space is emitted before the terminal call's parenthesis. The terminal call is the only position in a chain where a space is negotiable; intermediate calls are always tight (adding a space before their parens changes the parse tree)."
    | ChainTerminal
(*** define: union-case-1216-4-1217-36 ***)
    /// "A single statement inside a computation-expression body. BindingStatement covers let! , let , use! etc. bindings; OtherStatement covers any other expression (e.g. return , do! , yield )."
    | ComputationExpressionStatement
(*** define: union-case-1218-4-1219-14 ***)
    /// "Discriminated union for the three forms of constant literal in the Oak representation. FromText covers all ordinary literals (integers, strings, booleans, etc.); Unit is the () literal; Measure is a numeric literal with a unit annotation."
    | Constant
(*** define: union-case-1220-4-1221-21 ***)
    /// "Example: `1.0 ` — a numeric constant annotated with a unit of measure."
    | ConstantMeasure
(*** define: union-case-1222-4-1223-14 ***)
    /// "Example: `| Red = 0` — a single enum case declaration."
    | EnumCase
(*** define: union-case-1224-4-1225-19 ***)
    /// "Example: `exception MyError of string` — an exception type definition with an optional member block. `exception MyError = System.Exception` abbreviates an existing exception."
    | ExceptionDefn
(*** define: union-case-1226-4-1227-10 ***)
    /// "Discriminated union of all F# expressions in the Oak intermediate representation. Each case wraps a strongly-typed node that captures the exact sub-structure needed for formatting. Use Expr.Node to obtain the underlying for printer dispatch, and Expr.NodeRange for range queries."
    | Expr
(*** define: union-case-1228-4-1229-26 ***)
    /// "Example: `struct {| Name = ""Alice""; Age = 30 |}` — an anonymous struct record expression. Extends `ExprRecordNode` by prepending the `struct` keyword."
    | ExprAnonStructRecord
(*** define: union-case-1230-4-1231-13 ***)
    /// "Example: `List.map f xs` — a function applied to two or more space-separated arguments"
    | ExprApp
(*** define: union-case-1232-4-1233-27 ***)
    /// "Example: `f(a)` — a general expression (not a simple dotted name) applied to a single parenthesised argument"
    | ExprAppSingleParenArg
(*** define: union-case-1234-4-1235-23 ***)
    /// "Example: `f a b (fun y -> y)`, a function applied to zero or more prefix arguments followed by a parenthesised lambda or `function` expression as the last argument."
    | ExprAppWithLambda
(*** define: union-case-1236-4-1237-21 ***)
    /// "Example: `[a; b; c]` for a list, `[|a; b; c|]` for an array — determined by the opening/closing tokens"
    | ExprArrayOrList
(*** define: union-case-1238-4-1239-18 ***)
    /// "Example: `begin expr end` — explicit `begin`/`end` block delimiters (equivalent to parentheses)."
    | ExprBeginEnd
(*** define: union-case-1240-4-1241-15 ***)
    /// "Example: `person.Address.City.ToUpper()` — a chain of dot-separated member accesses and calls. Head is the leading receiver expression (fully decomposed; no dotted content remains in it). Segments are the dot-paired steps. Terminal is the optional outermost call."
    | ExprChain
(*** define: union-case-1242-4-1243-22 ***)
    /// "The body of a computation expression, consisting of an ordered list of binding statements (e.g. `let! x = …`) and other expressions (e.g. `return x`, `do! f()`)."
    | ExprCompExprBody
(*** define: union-case-1244-4-1245-21 ***)
    /// "Example: `{ let x = 1; yield x }` — an anonymous computation expression (no explicit builder name)."
    | ExprComputation
(*** define: union-case-1246-4-1247-18 ***)
    /// "A constant (literal) expression leaf node such as `42`, `""hello""`, `true`, or `3.14`. This node has no child nodes; all textual content is carried by the source range."
    | ExprConstant
(*** define: union-case-1248-4-1249-23 ***)
    /// "Example: `arr.[i] <- value` — indexed set using the older dot-bracket syntax (deprecated in F# 6)."
    | ExprDotIndexedSet
(*** define: union-case-1250-4-1251-36 ***)
    /// "Example: `obj.Item[key] <- value` — sets a named indexed property accessed through a dotted expression."
    | ExprDotNamedIndexedPropertySet
(*** define: union-case-1252-4-1253-26 ***)
    /// "A single `?member` (with optional paren or unit argument) inside a ."
    | ExprDynamicChainItem
(*** define: union-case-1254-4-1255-22 ***)
    /// "Example: `x?a("""")?b(t)` — a chain of two or more `?` operator accesses. Captured as a dedicated node so the printer can keep `?member(arg)` tight, because adding a space before the paren argument changes parsing of the following `?member`. See #3159."
    | ExprDynamicChain
(*** define: union-case-1256-4-1257-17 ***)
    /// "Example: `obj?Property` — dynamic member access using the `?` operator. `FuncExpr` is the object; `ArgExpr` is the property name (often a string constant)."
    | ExprDynamic
(*** define: union-case-1258-4-1259-37 ***)
    /// "then Only valid in secondary constructors, original coming from SynExpr.Sequential(trivia = { SeparatorRange = Some mThen })"
    | ExprExplicitConstructorThenExpr
(*** define: union-case-1260-4-1261-17 ***)
    /// "Example: `for x in xs do printfn ""%A"" x` — a `for … in` loop over a sequence. `IsArrow` is `true` when using arrow syntax (`for x in xs -> expr`) instead of `do`."
    | ExprForEach
(*** define: union-case-1262-4-1263-13 ***)
    /// "Example: `for i = 1 to 10 do printfn ""%d"" i` or `for i = 10 downto 1 do …`. `Direction` is `true` for ascending (`to`) and `false` for descending (`downto`)."
    | ExprFor
(*** define: union-case-1264-4-1265-20 ***)
    /// "Example: `if a then x elif b then y else z` — contains one or more `if/elif` branches and an optional `else`"
    | ExprIfThenElif
(*** define: union-case-1266-4-1267-20 ***)
    /// "Example: `if condition then trueResult else falseResult`"
    | ExprIfThenElse
(*** define: union-case-1268-4-1269-16 ***)
    /// "Example: `if condition then result`"
    | ExprIfThen
(*** define: union-case-1270-4-1271-22 ***)
    /// "Example: `^1` or `^0` — an end-relative index expression (from-end indexer, F# 6+)."
    | ExprIndexFromEnd
(*** define: union-case-1272-4-1273-20 ***)
    /// "Example: `0..10`, `..10`, `0..`, `..` — a two-part index range (used in slice expressions and list comprehensions). Either `From` or `To` (or both) may be absent, producing an open-ended range."
    | ExprIndexRange
(*** define: union-case-1274-4-1275-25 ***)
    /// "Example: `xs[i]` — index access using the new F# 6+ dot-free bracket syntax. `Identifier` is the collection; `Index` is the index expression inside `[…]`."
    | ExprIndexWithoutDot
(*** define: union-case-1276-4-1277-18 ***)
    /// "Example: `a + b` — a single binary infix application with two different operands or operators"
    | ExprInfixApp
(*** define: union-case-1278-4-1279-23 ***)
    /// "Example: `{ inherit Base(args); Field = value }` — a record with an `inherit` constructor call."
    | ExprInheritRecord
(*** define: union-case-1280-4-1281-32 ***)
    /// "Example: `$""hello {name}, you are {age} years old""` — an interpolated string expression. `Parts` interleaves raw string `SingleTextNode` segments with `FillExprNode` interpolation holes."
    | ExprInterpolatedStringExpr
(*** define: union-case-1282-4-1283-16 ***)
    /// "Example: `e1 in e2` — used in query-expression `join … in …` clauses; represents the `in` operator."
    | ExprJoinIn
(*** define: union-case-1284-4-1285-16 ***)
    /// "Example: `fun x y -> x + y`"
    | ExprLambda
(*** define: union-case-1286-4-1287-14 ***)
    /// "Example: `lazy computeExpensiveValue`"
    | ExprLazy
(*** define: union-case-1288-4-1289-39 ***)
    /// "Internal compiler node for static optimisation hints (library/compiler use only, not user-facing). Emits an expression with attached `StaticOptimizationConstraint` conditions."
    | ExprLibraryOnlyStaticOptimization
(*** define: union-case-1290-4-1291-22 ***)
    /// "Example: `Module.mutableValue <- newValue` — mutation via a long (dotted) identifier."
    | ExprLongIdentSet
(*** define: union-case-1292-4-1293-21 ***)
    /// "Example: `function | Some x -> x | None -> defaultValue`"
    | ExprMatchLambda
(*** define: union-case-1294-4-1295-15 ***)
    /// "Example: `match x with | Some v -> v | None -> 0`"
    | ExprMatch
(*** define: union-case-1296-4-1297-26 ***)
    /// "Example: `task { … }` or `async { … }` — a named computation expression with an explicit builder. The builder expression (`Name`) precedes the braces of the computation body."
    | ExprNamedComputation
(*** define: union-case-1298-4-1299-33 ***)
    /// "Example: `myProp[key] <- value` — sets a named indexed property on a type."
    | ExprNamedIndexedPropertySet
(*** define: union-case-1300-4-1301-13 ***)
    /// "Example: `new StringBuilder(capacity)`"
    | ExprNew
(*** define: union-case-1302-4-1303-17 ***)
    /// "Example: `{ new IDisposable with member _.Dispose() = () }` — an object expression that implements an interface or inherits a base class inline."
    | ExprObjExpr
(*** define: union-case-1304-4-1305-16 ***)
    /// "A name used as an expression, the compiler's SynExpr.LongIdent . Despite the case name, IsOptional is true only for the last shape below. value // a name Module.value // two of these inside a chain: `Module`, then `.value` f (?x = 1) // the `?x`, the one shape IsOptional is true for"
    | ExprOptVar
(*** define: union-case-1306-4-1307-35 ***)
    /// "Example: `( * )` or `( + )` — an operator name wrapped in parentheses, used as a first-class function value."
    | ExprParenFunctionNameWithStar
(*** define: union-case-1308-4-1309-21 ***)
    /// "Example: `(fun x -> x + 1)` — a lambda expression wrapped in parentheses. Distinct from `ExprLambdaNode` in that the parens are explicit and tracked as nodes."
    | ExprParenLambda
(*** define: union-case-1310-4-1311-15 ***)
    /// "Example: `(expr)` — an expression explicitly wrapped in parentheses for grouping or disambiguation."
    | ExprParen
(*** define: union-case-1312-4-1313-19 ***)
    /// "Example: `!x`, `-x`, `~~~x` — a prefix (unary) operator applied to an expression."
    | ExprPrefixApp
(*** define: union-case-1314-4-1315-15 ***)
    /// "Example: `<@ expr @>` — a typed quotation; `<@@ expr @@>` — an untyped quotation. The opening and closing tokens capture the bracket pair; `Expr` is the quoted expression."
    | ExprQuote
(*** define: union-case-1316-4-1317-20 ***)
    /// "Abstract base for all record expression nodes, providing shared access to the braces and content."
    | ExprRecordBase
(*** define: union-case-1318-4-1319-29 ***)
    /// "A single item inside a record or anonymous record expression, in source order."
    | ExprRecordFieldOrSpread
(*** define: union-case-1320-4-1321-16 ***)
    /// "Represents a record instance, parsed from both `SynExpr.Record` and `SynExpr.AnonRecd`."
    | ExprRecord
(*** define: union-case-1322-4-1323-23 ***)
    /// "Example: `a + b + c` — a sequence of the *same* operator applied repeatedly (avoids redundant nesting)"
    | ExprSameInfixApps
(*** define: union-case-1324-4-1325-13 ***)
    /// "Example: `x <- newValue` — an imperative assignment (mutation) expression."
    | ExprSet
(*** define: union-case-1326-4-1327-16 ***)
    /// "A single expression prefixed by a keyword, e.g. `assert condition`, `yield value`, `return result`, `upcast expr`, `downcast expr`, `do expr`, `do! asyncExpr`, `return! asyncExpr`. `AddSpace` controls whether a space is emitted between the keyword and the expression."
    | ExprSingle
(*** define: union-case-1328-4-1329-16 ***)
    /// "Example: `...source` — a spread of an existing value into a record or anonymous record expression. The source is an arbitrary expression, the same grammar as the right-hand side of a field."
    | ExprSpread
(*** define: union-case-1330-4-1331-21 ***)
    /// "Example: `struct (a, b, c)` — a struct tuple expression. Wraps an `ExprTupleNode` and adds the `struct` keyword and a closing parenthesis."
    | ExprStructTuple
(*** define: union-case-1332-4-1333-19 ***)
    /// "Example: `(^T : (member Get : unit -> int) t)` — a statically-resolved type parameter (SRTP) trait call. Invokes `MemberDefn` on value `Expr` constrained to type `Type` at compile time."
    | ExprTraitCall
(*** define: union-case-1334-4-1335-32 ***)
    /// "Example: `0..2..10` — a three-part numeric range with start, step, and end values (used in slice expressions)."
    | ExprTripleNumberIndexRange
(*** define: union-case-1336-4-1337-20 ***)
    /// "Example: `try riskyOp() finally cleanup()` — a try/finally expression that always runs `FinallyExpr`."
    | ExprTryFinally
(*** define: union-case-1338-4-1339-17 ***)
    /// "Example: `try riskyOp() with | :? IOException -> ""IO"" | ex -> sprintf ""other: %O"" ex` — a try/with with multiple match clauses."
    | ExprTryWith
(*** define: union-case-1340-4-1341-29 ***)
    /// "Example: `try riskyOp() with :? IOException -> ""IO error""` — a try/with with exactly one match clause. Used as an optimised form when a single pattern covers all exception cases."
    | ExprTryWithSingleClause
(*** define: union-case-1342-4-1343-15 ***)
    /// "Example: `(a, b, c)` — items are interleaved with comma `SingleTextNode` separators"
    | ExprTuple
(*** define: union-case-1344-4-1345-17 ***)
    /// "Example: `id ` or `List.empty ` — a generic type application using angle-bracket syntax."
    | ExprTypeApp
(*** define: union-case-1346-4-1347-15 ***)
    /// "Example: `expr : Type` (type annotation), `expr :? Type` (type test / downcast), `expr :>> Type` (upcast). `Operator` holds the specific type operator string (`:`, `:?`, `:>`, `:>>`)."
    | ExprTyped
(*** define: union-case-1348-4-1349-15 ***)
    /// "Example: `while i < 10 do printfn ""%d"" i; i <- i + 1` — a while loop."
    | ExprWhile
(*** define: union-case-1350-4-1351-19 ***)
    /// "Example: `[ ] extern int myFunc(int a, string b)` — a P/Invoke extern binding."
    | ExternBinding
(*** define: union-case-1352-4-1353-26 ***)
    /// "A single parameter in an `extern` binding: optional attributes, an optional type, and an optional pattern name."
    | ExternBindingPattern
(*** define: union-case-1354-4-1355-11 ***)
    /// "Example: `val mutable private name: int` — a field declaration inside a type definition. Used for record fields, union-case fields, and `val`-style class fields."
    | Field
(*** define: union-case-1356-4-1357-14 ***)
    /// "An interpolated-string fill hole: an expression together with an optional format identifier (e.g., `{x:N2}`)."
    | FillExpr
(*** define: union-case-1358-4-1359-23 ***)
    /// "A group of consecutive hash directives (e.g. `#r ""...""` followed by `#load ""...""`) treated as a single declaration."
    | HashDirectiveList
(*** define: union-case-1360-4-1362-25 ***)
    /// "Example: `A.B.C` or `A` — a qualified identifier (sequence of idents and dots). Used wherever a dotted name appears: module names, type names, open statements, etc."
    /// IdentList
    | QualifiedIdentifier
(*** define: union-case-1363-4-1364-21 ***)
    /// "A single element of a dotted identifier path, either an identifier token or a dot separator. KnownDot carries the source range of the . when it is present in the source; UnknownDot is used as a synthetic separator when the original range is unavailable."
    | IdentifierOrDot
(*** define: union-case-1365-4-1366-15 ***)
    /// "The leading keyword of an `if` expression: a single `if` or `elif` token, or the two tokens of `else if`. CodePrinter writes `else if` as one piece and moves the trivia that sat between the two keywords."
    | IfKeyword
(*** define: union-case-1367-4-1368-25 ***)
    /// "Example: `(x: int, y: string) as self` — the primary constructor definition directly following the type name."
    | ImplicitConstructor
(*** define: union-case-1369-4-1370-14 ***)
    /// "Marker interface implemented by and to allow the printer to treat both infix-application forms uniformly when deciding layout (e.g. newline-infix formatting)."
    | InfixApp
(*** define: union-case-1371-4-1372-24 ***)
    /// "Discriminated union for the argument form following an inherit declaration. Covers the four constructor syntax variants: bare type, unit () , parenthesised argument list, and any other expression argument form."
    | InheritConstructor
(*** define: union-case-1373-4-1374-29 ***)
    /// "Example: `inherit Base arg1 arg2` — inherits from a type with non-parenthesised constructor arguments."
    | InheritConstructorOther
(*** define: union-case-1375-4-1376-29 ***)
    /// "Example: `inherit Base(arg)` — inherits from a type with a single parenthesised constructor argument."
    | InheritConstructorParen
(*** define: union-case-1377-4-1378-32 ***)
    /// "Example: `inherit Base` — inherits from a type with no constructor arguments."
    | InheritConstructorTypeOnly
(*** define: union-case-1379-4-1380-28 ***)
    /// "Example: `inherit Base()` — inherits from a type with an explicit unit constructor."
    | InheritConstructorUnit
(*** define: union-case-1381-4-1382-19 ***)
    /// "Example: `interface IDisposable with member _.Dispose() = ()` — an interface implementation clause inside an object expression or type definition."
    | InterfaceImpl
(*** define: union-case-1383-4-1384-17 ***)
    /// "Example: `| pat when guard -> body` — a single arm of a `match` or `try…with` expression. The leading bar, guard (`when` clause), and arrow are all optional depending on context."
    | MatchClause
(*** define: union-case-1385-4-1386-13 ***)
    /// ""
    | Measure
(*** define: union-case-1387-4-1388-19 ***)
    /// "Example: `m / s` or `1 / s` (when LeftHandSide is None , represents the reciprocal `/ s`)."
    | MeasureDivide
(*** define: union-case-1389-4-1390-21 ***)
    /// "Example: `m * s` or `m / s` — a binary operator expression between two unit-of-measure terms."
    | MeasureOperator
(*** define: union-case-1391-4-1392-18 ***)
    /// "Example: `(m * s)` — a parenthesised unit-of-measure expression for grouping."
    | MeasureParen
(*** define: union-case-1393-4-1394-18 ***)
    /// "Example: `m^2` — a unit-of-measure raised to a rational power."
    | MeasurePower
(*** define: union-case-1395-4-1396-21 ***)
    /// "Example: `m s` — a sequence of juxtaposed unit-of-measure terms (implicit multiplication)."
    | MeasureSequence
(*** define: union-case-1397-4-1398-16 ***)
    /// "Discriminated union of all member definitions that can appear inside a type body. Covers everything from inherit and val fields to explicit constructors, abstract slots, auto-properties, and interface implementations."
    | MemberDefn
(*** define: union-case-1399-4-1400-28 ***)
    /// "Example: `abstract member Area: float` — an abstract member declaration specifying a name and type signature."
    | MemberDefnAbstractSlot
(*** define: union-case-1401-4-1402-28 ***)
    /// "Example: `member val Name = """" with get, set` — an auto-implemented property that generates a backing field automatically."
    | MemberDefnAutoProperty
(*** define: union-case-1403-4-1404-28 ***)
    /// "Secondary constructor new (pat: type) = expr"
    | MemberDefnExplicitCtor
(*** define: union-case-1405-4-1406-23 ***)
    /// "Example: `inherit Base()` — an `inherit` member declaration inside a class body that specifies the base class."
    | MemberDefnInherit
(*** define: union-case-1407-4-1408-25 ***)
    /// "Example: `interface IDisposable with member _.Dispose() = ()` — an `interface` implementation clause inside a class or struct definition."
    | MemberDefnInterface
(*** define: union-case-1409-4-1410-30 ***)
    /// "Example: `member x.Prop with get() = … and set v = …` — a property member with explicit `get` and/or `set` accessor bodies."
    | MemberDefnPropertyGetSet
(*** define: union-case-1411-4-1412-25 ***)
    /// "Example: `abstract member Name: string with get, set` — a `val` declaration in a signature used as an abstract or interface member."
    | MemberDefnSigMember
(*** define: union-case-1413-4-1414-18 ***)
    /// "Example: `module M = Ns.OtherModule` — a module abbreviation that creates a short alias for a qualified module."
    | ModuleAbbrev
(*** define: union-case-1415-4-1416-16 ***)
    /// "Each case in this DU should have a container node"
    | ModuleDecl
(*** define: union-case-1417-4-1418-26 ***)
    /// "Top-level attributes with an optional `do` expression (e.g., `[ ]`) — module-level attribute declarations."
    | ModuleDeclAttributes
(*** define: union-case-1419-4-1420-29 ***)
    /// "The header of a module or namespace declaration: optional doc, attributes, leading keyword (`module`/`namespace`), optional accessibility, optional recursive flag, and the qualified name. Example: `module rec MyApp.Utils` or `namespace global`."
    | ModuleOrNamespaceHeader
(*** define: union-case-1421-4-1422-23 ***)
    /// "A top-level module or namespace containing an optional header and a list of declarations. Corresponds to a `SynModuleOrNamespace` in the FCS untyped AST."
    | ModuleOrNamespace
(*** define: union-case-1423-4-1424-27 ***)
    /// "All attribute lists on a declaration: zero or more [< ... >] blocks each containing one or more attributes."
    | MultipleAttributeList
(*** define: union-case-1425-4-1426-19 ***)
    /// "A node holding two or more adjacent text tokens that logically form one keyword or modifier sequence. Example: `static member` (two tokens), `abstract default` (access + keyword)."
    | MultipleTexts
(*** define: union-case-1427-4-1428-17 ***)
    /// "Example: `field1 = x` — a named field–pattern pair used in union-case destructuring (e.g. `Point(x = px; y = py)`)."
    | NamePatPair
(*** define: union-case-1429-4-1430-20 ***)
    /// "Example: `-2` or `-(3/2)` — a negated rational constant used as a unit-of-measure exponent."
    | NegateRational
(*** define: union-case-1431-4-1432-18 ***)
    /// "Example: `module rec Utils = …` — a nested module definition (non-top-level) with its declarations."
    | NestedModule
(*** define: union-case-1433-4-1434-10 ***)
    /// "The core interface implemented by every node in the Oak intermediate representation. Each node carries trivia (comments, blank lines, directives) that were attached to it during the AST → Oak transformation, together with its source range and child nodes. The printer reads ContentBefore / ContentAfter when emitting each node so that all non-code content is reproduced in the output."
    | Node
(*** define: union-case-1435-4-1436-10 ***)
    /// "Base implementation of shared by all concrete Oak node types. Manages the mutable trivia queues ( ContentBefore / ContentAfter ). Concrete node types inherit from this class and supply their Children override."
    | Base
(*** define: union-case-1437-4-1438-9 ***)
    /// ""
    | Oak
(*** define: union-case-1439-4-1440-10 ***)
    /// "Discriminated union for the two forms of open declaration. ModuleOrNamespace represents open System.IO ; Target represents open type System.Math ."
    | Open
(*** define: union-case-1441-4-1442-14 ***)
    /// "A group of consecutive `open` statements (module/namespace opens and type-directed opens)."
    | OpenList
(*** define: union-case-1443-4-1444-27 ***)
    /// "Example: `open System.IO` — an `open` declaration that brings a module or namespace into scope by qualified name."
    | OpenModuleOrNamespace
(*** define: union-case-1445-4-1446-16 ***)
    /// "Example: `open type System.Math` — an `open type` declaration that brings static members and nested types into scope."
    | OpenTarget
(*** define: union-case-1447-4-1448-25 ***)
    /// "Example: `#r ""nuget: Newtonsoft.Json""` or `#load ""Utils.fs""` — a hash directive at the file level. Ident is the directive keyword (e.g. `r`, `load`, `nowarn`); Args are its arguments."
    | ParsedHashDirective
(*** define: union-case-1449-4-1450-13 ***)
    /// "Example: `pat1 & pat2 & pat3`"
    | PatAnds
(*** define: union-case-1451-4-1452-20 ***)
    /// "Example: `[a; b; c]` (list pattern) or `[| a; b; c |]` (array pattern)"
    | PatArrayOrList
(*** define: union-case-1453-4-1454-15 ***)
    /// "Example: `:? SomeType` (a type-test pattern)"
    | PatIsInst
(*** define: union-case-1455-4-1456-24 ***)
    /// "A pattern composed from a left hand-side pattern, a single text token/operator and a right hand-side pattern. Example (Or): `A | B` Example (As): `x as y` Example (ListCons): `head :: tail`"
    | PatLeftMiddleRight
(*** define: union-case-1457-4-1458-18 ***)
    /// "Example: `Some x` or `MyModule.MyDU value` (a union case or long-ident pattern with optional sub-patterns)"
    | PatLongIdent
(*** define: union-case-1459-4-1460-21 ***)
    /// "Example: `MyUnion(field1 = x; field2 = y)` (named field patterns on a union case)"
    | PatNamePatPairs
(*** define: union-case-1461-4-1463-25 ***)
    /// "Example: `x` or `private x` (a simple named binding pattern)"
    /// PatNamed
    | NamedBindingPattern
(*** define: union-case-1464-4-1465-28 ***)
    /// "Example: `( * )` (operator name used as a pattern in member definitions)"
    | PatNamedParenStarIdent
(*** define: union-case-1466-4-1468-22 ***)
    /// "Example: `[ ] pat: Type` (attributed/typed parameter pattern)"
    /// PatPattern
    | ParameterPattern
(*** define: union-case-1469-4-1470-14 ***)
    /// "Example: `(pat)` (a parenthesised pattern)"
    | PatParen
(*** define: union-case-1471-4-1472-15 ***)
    /// "Example: `{ Field1 = x; Field2 = y }` (a record pattern)"
    | PatRecord
(*** define: union-case-1473-4-1474-20 ***)
    /// "Example: `struct (a, b)` (a struct tuple pattern)"
    | PatStructTuple
(*** define: union-case-1475-4-1477-18 ***)
    /// "Example: `a, b, c` (a tuple pattern)"
    /// PatTuple
    | TuplePattern
(*** define: union-case-1478-4-1479-13 ***)
    /// "Discriminated union of all F# patterns in the Oak intermediate representation. Each case wraps a strongly-typed node. Use Pattern.Node for printer dispatch."
    | Pattern
(*** define: union-case-1480-4-1481-27 ***)
    /// "A single `get` or `set` accessor body inside a `member … with get/set` property declaration."
    | PropertyGetSetBinding
(*** define: union-case-1482-4-1483-19 ***)
    /// "Discriminated union for the three forms of a rational-number exponent in a unit-of-measure type annotation (e.g. m/s^2 ). An exponent can be a plain integer, a rational fraction 3/2 , or a negated form of either."
    | RationalConst
(*** define: union-case-1484-4-1485-14 ***)
    /// "Example: `(3/2)` — a rational-number exponent in a unit-of-measure power expression such as `m^(3/2)`."
    | Rational
(*** define: union-case-1486-4-1487-17 ***)
    /// "Example: `Name = expr` — a single record field assignment inside a record expression or update."
    | RecordField
(*** define: union-case-1488-4-1489-16 ***)
    /// "The most fundamental leaf node — a single token of source text (keyword, operator, identifier, punctuation, etc.). Examples: `let`, `=`, `->`, `(`, `myVar`."
    | SingleText
(*** define: union-case-1490-4-1491-34 ***)
    /// "A static optimisation constraint attached to an Expr.LibraryOnlyStaticOptimization node (internal compiler use, not user-facing F# syntax). WhenTyparTyconEqualsTycon represents when 'T = SomeType ; WhenTyparIsStruct represents when 'T: struct ."
    | StaticOptimizationConstraint
(*** define: union-case-1492-4-1493-59 ***)
    /// "Example: `when 'T = int` — a static optimisation constraint that requires a type parameter to equal a specific type constructor."
    | StaticOptimizationConstraintWhenTyparTyconEqualsTycon
(*** define: union-case-1494-4-1495-12 ***)
    /// "A leaf node holding a plain string value with no sub-nodes (e.g. a verbatim string token or source text fragment)."
    | String
(*** define: union-case-1496-4-1497-19 ***)
    /// "The kind of non-code content that can be attached to a node as trivia. Single-line and line-after-source-code comments carry their text; block comments also record whether blank lines should surround them. Directive covers preprocessor directives and Cursor is used by editor tooling to track the caret position during formatting."
    | TriviaContent
(*** define: union-case-1498-4-1499-12 ***)
    /// "A node carrying trivia content (comment, blank line, directive, or cursor) and its source range. Trivia nodes are attached to instances as ContentBefore or ContentAfter and are emitted by the code printer around the owning node's output."
    | Trivia
(*** define: union-case-1500-4-1501-15 ***)
    /// "Example: `'T` or `[ ] 'T & IDisposable` — a type parameter declaration with optional attributes and optional intersection constraints (F# 8+). Used in `<'T>` or `('T)` postfix/prefix type parameter lists."
    | TyparDecl
(*** define: union-case-1502-4-1503-16 ***)
    /// "Discriminated union for the three syntactic forms of type-parameter declaration. PostfixList is the {'T, 'U} style; PrefixList is ('T, 'U) ; SinglePrefix is a bare 'T in contexts where only one parameter is present."
    | TyparDecls
(*** define: union-case-1504-4-1505-27 ***)
    /// "Example: `<'T, 'U when 'T: equality>` — a postfix (angle-bracket) list of type parameter declarations with constraints."
    | TyparDeclsPostfixList
(*** define: union-case-1506-4-1507-26 ***)
    /// "Example: `('T, 'U)` — a prefix (parenthesised) list of type parameter declarations."
    | TyparDeclsPrefixList
(*** define: union-case-1508-4-1509-10 ***)
    /// "Discriminated union of all F# type expressions in the Oak intermediate representation. Each case wraps a strongly-typed node that carries the substructure of that type form. Use Type.Node to obtain the underlying for printer dispatch."
    | Type
(*** define: union-case-1510-4-1511-20 ***)
    /// "Example: `{| Name: string; Age: int |}` or `struct {| X: float |}` — an anonymous record type."
    | TypeAnonRecord
(*** define: union-case-1512-4-1513-20 ***)
    /// "Example: `int list` or `string option` — a postfix type application where the type argument precedes the type name."
    | TypeAppPostFix
(*** define: union-case-1514-4-1515-19 ***)
    /// "Example: `List ` or `Dictionary ` — a prefix type application with angle-bracket type arguments."
    | TypeAppPrefix
(*** define: union-case-1516-4-1517-15 ***)
    /// "Example: `int[]` (rank 1) or `int[,]` (rank 2) — an array type with a base element type and a rank."
    | TypeArray
(*** define: union-case-1518-4-1519-20 ***)
    /// "Discriminated union of all type-constraint forms that can appear in when clauses. Covers simple constraints ( 'T: comparison ), subtype constraints ( 'T :> T ), member constraints, enum/delegate constraints, and F# 9 null-related constraints."
    | TypeConstraint
(*** define: union-case-1520-4-1521-34 ***)
    /// "Example: `default 'T: int` — a default type constraint used in statically-resolved type parameters."
    | TypeConstraintDefaultsToType
(*** define: union-case-1522-4-1523-34 ***)
    /// "Example: `'T: enum ` or `'T: delegate ` — an enum or delegate constraint on a type parameter."
    | TypeConstraintEnumOrDelegate
(*** define: union-case-1524-4-1525-26 ***)
    /// "Example: `'T: comparison` or `'T: null` — a simple single-token type constraint."
    | TypeConstraintSingle
(*** define: union-case-1526-4-1527-33 ***)
    /// "Example: `'T :> IDisposable` — a subtype constraint."
    | TypeConstraintSubtypeOfType
(*** define: union-case-1528-4-1529-34 ***)
    /// "Example: `'T: (member Foo: int)` — a member constraint on a statically resolved type parameter."
    | TypeConstraintSupportsMember
(*** define: union-case-1530-4-1531-40 ***)
    /// "`'T: not null` in `type C<'T when 'T: not null> = class end`"
    | TypeConstraintWhereNotSupportsNull
(*** define: union-case-1532-4-1533-14 ***)
    /// "Discriminated union of all F# type-definition forms in the Oak representation. None is used for a bare type name with no body (e.g. type T in a signature); all other cases wrap a dedicated node type."
    | TypeDefn
(*** define: union-case-1534-4-1535-20 ***)
    /// "Example: `type Alias = OtherType` — a type abbreviation."
    | TypeDefnAbbrev
(*** define: union-case-1536-4-1537-26 ***)
    /// "Example: `type MyClass with` — a type augmentation (intrinsic extension) adding members to an existing type."
    | TypeDefnAugmentation
(*** define: union-case-1538-4-1539-22 ***)
    /// "Example: `type MyDelegate = delegate of int * string -> bool` — a delegate type declaration."
    | TypeDefnDelegate
(*** define: union-case-1540-4-1541-18 ***)
    /// "Example: `type Color = Red | Green | Blue` — an enum-style type definition with integer-valued cases."
    | TypeDefnEnum
(*** define: union-case-1542-4-1543-26 ***)
    /// "The body of a `class … end` / `struct … end` / `interface … end` explicit type definition block."
    | TypeDefnExplicitBody
(*** define: union-case-1544-4-1545-22 ***)
    /// "Example: `type MyClass() = class … end` — a type definition using an explicit `class`/`struct`/`interface` block."
    | TypeDefnExplicit
(*** define: union-case-1546-4-1547-33 ***)
    /// "A single item inside the record representation of a type definition, in source order."
    | TypeDefnRecordFieldOrSpread
(*** define: union-case-1548-4-1549-20 ***)
    /// "Example: `type Point = { X: float; Y: float }` — a record type definition."
    | TypeDefnRecord
(*** define: union-case-1550-4-1551-21 ***)
    /// "A regular type definition (class, interface, or abstract class without an explicit `class … end` block). Example: `type MyClass() =\n member _.Foo() = …`"
    | TypeDefnRegular
(*** define: union-case-1552-4-1553-19 ***)
    /// "Example: `type Result<'T> = Ok of 'T | Error of string` — a discriminated union type definition."
    | TypeDefnUnion
(*** define: union-case-1554-4-1555-14 ***)
    /// "Example: `int -> string -> bool` — a function type with one or more parameters and a return type. Each parameter is paired with its arrow token; the final element is the return type."
    | TypeFuns
(*** define: union-case-1556-4-1557-24 ***)
    /// "Example: `#IDisposable` — a flexible/hash constraint type that matches any subtype."
    | TypeHashConstraint
(*** define: union-case-1558-4-1559-22 ***)
    /// "Example: `IFoo & IBar` — an intersection type (F# 9+), combining multiple types with `&` separators."
    | TypeIntersection
(*** define: union-case-1560-4-1561-22 ***)
    /// "Example: `Map SomeAlias` — a long identifier applied to a (possibly generic) type expression, used for type aliases or module-qualified types."
    | TypeLongIdentApp
(*** define: union-case-1562-4-1563-22 ***)
    /// "Example: `m^2` — a measure type raised to a rational power (used in units of measure)."
    | TypeMeasurePower
(*** define: union-case-1564-4-1565-14 ***)
    /// "The shared header of a type definition: `type` / `and` keyword, optional doc, attributes, name, type parameters, constraints, optional implicit constructor, and `=` / `with` tokens. Example: `type private MyType<'T when 'T: equality>(x: int) =`"
    | TypeName
(*** define: union-case-1566-4-1567-12 ***)
    /// "Example: `A or B` — an F# 9+ type union (disjunction) used in type constraints and signatures."
    | TypeOr
(*** define: union-case-1568-4-1569-15 ***)
    /// "Example: `(int -> string)` — a parenthesised type, used to clarify precedence or wrap a type in parens."
    | TypeParen
(*** define: union-case-1570-4-1571-28 ***)
    /// "Example: `?x: int` or `[ ] name: string` — a parameter type in a signature, optionally with attributes and an identifier label."
    | TypeSignatureParameter
(*** define: union-case-1572-4-1573-16 ***)
    /// "Example: `...Source` — a spread of an existing record type into a record type definition."
    | TypeSpread
(*** define: union-case-1574-4-1575-28 ***)
    /// "Example: `const 42` — a static constant expression used as a type argument (e.g. in inline F# code or SRTP)."
    | TypeStaticConstantExpr
(*** define: union-case-1576-4-1577-29 ***)
    /// "Example: `N=3` — a named static constant type, pairing an identifier type with a value type (e.g. in SRTP constraints)."
    | TypeStaticConstantNamed
(*** define: union-case-1578-4-1579-21 ***)
    /// "Example: `struct (int * string)` — a struct tuple type, distinguishable from a reference tuple by the `struct` keyword."
    | TypeStructTuple
(*** define: union-case-1580-4-1581-15 ***)
    /// "Example: `int * string * bool` — a tuple type. Path interleaves the component types with `*` separators."
    | TypeTuple
(*** define: union-case-1582-4-1583-31 ***)
    /// "Example: `'T when 'T : equality` — a type paired with one or more type constraints that apply globally."
    | TypeWithGlobalConstraints
(*** define: union-case-1584-4-1585-15 ***)
    /// "Example: `| MyCase of int * string` — a discriminated union case declaration."
    | UnionCase
(*** define: union-case-1586-4-1587-10 ***)
    /// "Example: `()` — a unit value consisting of an opening and closing parenthesis."
    | Unit
(*** define: union-case-1588-4-1589-19 ***)
    /// "Example: ` ` — a unit-of-measure annotation enclosed in angle brackets, used in type annotations."
    | UnitOfMeasure
(*** define: union-case-1590-4-1591-9 ***)
    /// "Example: `val mutable x: int` — a value declaration in a class or signature file, optionally mutable and with an initial expression."
    | Val
(*** define: union-case-1592-4-1593-12 ***)
    /// "Example: `/// Summary line.\n/// More detail.` — an XML documentation comment block. Each element of Lines is one raw source line of the doc comment."
    | XmlDoc
(*** define: union-case-1594-4-1594-13 ***)
    | Unknown

(*** define: member-1596-4-1763-22 ***)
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

(*** define: member-1765-4-1769-16 ***)
    member this.chooser(occurrence: SymbolOccurrence) =
        if occurrence.syntacticRole = this then
            Some occurrence
        else
            None

(*** define: module-1771-0-1791-83 ***)

module SymbolOccurrence =
(*** define: let-1772-4-1773-49 ***)

    let chooseContext (context: PragmaticContext) (occurrences: #seq<SymbolOccurrence>) =
        occurrences |> Seq.choose context.chooser

(*** define: let-1775-4-1776-50 ***)

    let chooseReferent (referent: SemanticReferent) (occurrences: #seq<SymbolOccurrence>) =
        occurrences |> Seq.choose referent.chooser

(*** define: let-1778-4-1786-24 ***)

    let chooseReferentOfType (systemType: System.Type) (occurrences: #seq<SymbolOccurrence>) =
        occurrences
        |> Seq.choose (fun occurrence ->
            match occurrence.semanticReferent with
            | SemanticReferent.Class when systemType.IsClass -> Some occurrence
            | SemanticReferent.Interface when systemType.IsInterface -> Some occurrence
            | SemanticReferent.Enum when systemType.IsEnum -> Some occurrence
            | SemanticReferent.OtherEntity -> Some occurrence
            | _ -> None)

(*** define: let-1788-4-1788-119 ***)

    let chooseRole (role: SyntacticRole) (occurrences: #seq<SymbolOccurrence>) = occurrences |> Seq.choose role.chooser
(*** define: let-1790-4-1791-83 ***)

    let filterName (name: string) (occurrences: #seq<SymbolOccurrence>) =
        occurrences |> Seq.filter (fun occurrence -> occurrence.lexicalForm = name)

(*** define: type-1793-0-1806-19 ***)

type SymbolObservation =
    {
(*** define: record-field-1794-6-1794-40 ***)
        linesAbove: SymbolOccurrence array
(*** define: record-field-1795-6-1795-41 ***)
        currentLine: SymbolOccurrence array
(*** define: record-field-1796-6-1796-40 ***)
        linesBelow: SymbolOccurrence array
    }

(*** define: member-1798-4-1801-19 ***)
    member this.closestAbove =
        match this.linesAbove |> Array.truncate 1 with
        | [| closest |] -> Some closest
        | _ -> None

(*** define: member-1803-4-1806-19 ***)
    member this.closestBelow =
        match this.linesBelow |> Array.truncate 1 with
        | [| closest |] -> Some closest
        | _ -> None

(*** define: type-1808-0-1809-53 ***)

type FSharpSymbolUse with
(*** define: member-1809-4-1809-53 ***)
    member this.lexicalForm = this.Symbol.DisplayName

(*** define: type-1812-0-1816-40 ***)


type Open with
(*** define: member-1813-4-1816-40 ***)
    member this.Range =
        match this with
        | Open.ModuleOrNamespace node -> node.Range
        | Open.Target node -> node.Range

(*** define: type-1818-0-1820-78 ***)

type Fantomas.FCS.Text.Range with
(*** define: member-1819-4-1820-78 ***)
    member this.commandName =
        $"{this.StartLine}-{this.StartColumn}-{this.EndLine}-{this.EndColumn}"

(*** define: type-1822-0-2450-44 ***)

type FSharpScript =
    {
(*** define: record-field-1823-6-1823-46 ***)
        checkFileResults: FSharpCheckFileResults
(*** define: record-field-1824-6-1824-14 ***)
        oak: Oak
(*** define: record-field-1825-6-1825-21 ***)
        cutoffLine: int
    }

(*** define: member-1827-4-1827-76 ***)
    member this.trySignatureText = this.checkFileResults.GenerateSignature()

(*** define: member-1829-4-1857-34 ***)
    member this.observe([<CallerLineNumber; Optional; DefaultParameterValue(0)>] callerLine: int) =
        fun (name: string) ->

            let matchingUsages =
                this.symbolUses
                |> Seq.filter (fun (usage: FSharpSymbolUse) -> usage.lexicalForm = name)
                |> Seq.toArray

            let above =
                matchingUsages
                |> Array.filter (fun usage -> usage.Range.StartLine < callerLine)
                |> Array.sortByDescending (fun usage -> usage.Range.StartLine, usage.Range.StartColumn)
                |> Array.map this.occurrenceOfUse

            let current =
                matchingUsages
                |> Array.filter (fun usage -> usage.Range.StartLine = callerLine)
                |> Array.sortBy (fun usage -> usage.Range.StartLine, usage.Range.StartColumn)
                |> Array.map this.occurrenceOfUse

            let below =
                matchingUsages
                |> Array.filter (fun usage -> usage.Range.StartLine > callerLine)
                |> Array.sortBy (fun usage -> usage.Range.StartLine, usage.Range.StartColumn)
                |> Array.map this.occurrenceOfUse

            {
                linesAbove = above
                currentLine = current
                linesBelow = below
            }

(*** define: member-1859-4-1887-35 ***)
    static member aboveLine(cutoffLine: int) =

        let filePath = Path.Combine(__SOURCE_DIRECTORY__, __SOURCE_FILE__)
        let fileText = File.ReadAllText filePath
        let sourceText = SourceText.ofString fileText

        let projectOptions, projectDiagnostics =
            FSharpSource.TypeChecker.GetProjectOptionsFromScript(
                filePath,
                sourceText,
                assumeDotNetFramework = false,
                useSdkRefs = true,
                otherFlags =
                    [|
                        "--compilertool:C:/Users/CollierB/.dotnet/tools/.store/depman-fsproj/0.2.11/depman-fsproj/0.2.11/tools/net9.0/any"
                    |]
            )
            |> Async.RunSynchronously

        let _, (FSharpCheckFileAnswer.Succeeded checkResults) =
            FSharpSource.TypeChecker.ParseAndCheckFileInProject(filePath, 0, sourceText, projectOptions)
            |> Async.RunSynchronously

        let oak, _ =
            CodeFormatter.ParseOakAsync(false, fileText)
            |> Async.RunSynchronously
            |> Array.exactlyOne

        {
            checkFileResults = checkResults
            oak = oak
            cutoffLine = cutoffLine
        }

(*** define: member-1889-4-1892-83 ***)
    member this.symbolUses =
        this.checkFileResults.GetAllUsesOfAllSymbolsInFile()
        |> Seq.filter (fun usage -> usage.Range.EndLine < this.cutoffLine)
        |> Seq.sortBy (fun usage -> usage.Range.StartLine, usage.Range.StartColumn)


(*** define: member-1895-4-1898-32 ***)
    member this.definitionOccurrences =
        this.symbolUses
        |> Seq.choose PragmaticContext.BindingDefinition.chooser
        |> this.usageOccurrences

(*** define: member-1900-4-1912-14 ***)
    member this.uncommentedDefinitionOccurrences =
        this.definitionOccurrences
        |> Seq.filter (fun occurrence ->

            let symbolNode = occurrence.fantomasNode

            let anchor = this.tryXmlDocAnchor occurrence |> Option.defaultValue symbolNode

            not (
                symbolNode.hasPrecedingComment
                || anchor.hasPrecedingComment
                || anchor.hasXmlDocumentation
            ))

(*** define: member-1914-4-1919-87 ***)
    member this.nodeOfUse(symbolUse: FSharpSymbolUse) =
        this.oak.DescendantsAndSelf
        |> Seq.filter (fun node ->
            node.Range.StartLine = symbolUse.Range.StartLine
            && node.Range.StartColumn <= symbolUse.Range.StartColumn)
        |> Seq.minBy (fun node -> symbolUse.Range.StartColumn - node.Range.StartColumn)

(*** define: member-1921-4-1926-92 ***)
    member this.useOfNode(node: SyntaxOak.Node) =
        this.symbolUses
        |> Seq.filter (fun symbolUse ->
            node.Range.StartLine = symbolUse.Range.StartLine
            && node.Range.StartColumn <= symbolUse.Range.StartColumn)
        |> Seq.minBy (fun symbolUse -> symbolUse.Range.StartColumn - node.Range.StartColumn)

(*** define: member-1928-4-1929-51 ***)
    member this.occurrenceOfNode(node: SyntaxOak.Node) =
        this.useOfNode node |> this.occurrenceOfUse

(*** define: member-1931-4-1932-46 ***)
    member this.usageOccurrences(usages: #seq<FSharpSymbolUse>) : SymbolOccurrence seq =
        usages |> Seq.map this.occurrenceOfUse

(*** define: member-1934-4-1936-99 ***)
    member this.tryParentOf(childNode: SyntaxOak.Node) =
        this.oak.DescendantsAndSelf
        |> Seq.tryFind (fun node -> node.Children |> Array.exists (fun child -> child = childNode))

(*** define: member-1938-4-1951-42 ***)
    member this.tryParentOf(occurrence: SymbolOccurrence) : SymbolOccurrence option =

        let rec findParent (node: SyntaxOak.Node) =
            match this.tryParentOf node with
            | None -> None
            | Some parentNode ->
                let parentOccurrence = this.occurrenceOfNode parentNode

                if parentOccurrence.symbol = occurrence.symbol then
                    findParent parentNode
                else
                    Some parentOccurrence

        findParent occurrence.fantomasNode


(*** define: member-1954-4-1961-26 ***)
    member this.tryXmlDocCommentableNode(node: SyntaxOak.Node) =

        if node.hasXmlDocProperty then
            Some node
        else
            match this.tryParentOf node with
            | Some parent -> this.tryXmlDocCommentableNode (parent)
            | None -> None

(*** define: member-1963-4-1964-61 ***)
    member this.tryXmlDocAnchor(occurrence: SymbolOccurrence) =
        this.tryXmlDocCommentableNode occurrence.fantomasNode

(*** define: member-1966-4-1973-34 ***)
    member this.occurrenceOfUse(symbolUse: FSharpSymbolUse) =
        let oakNode = this.nodeOfUse symbolUse

        {
            symbolUse = symbolUse
            semanticReferent = SemanticReferent.ofSymbol symbolUse.Symbol
            pragmaticContext = PragmaticContext.ofSymbolUse symbolUse
            syntacticRole = SyntacticRole.ofNode oakNode
            fantomasNode = oakNode
        }

(*** define: member-1975-4-1983-22 ***)
    member this.BlockComment(text: string) =
        fun (occurrence: SymbolOccurrence) ->
            let node = occurrence.fantomasNode

            node.AddBefore(
                TriviaNode(TriviaContent.BlockComment(sprintf "(*\n%s\n*)" (text.TrimEnd()), true, true), node.Range)
            )

            occurrence

(*** define: member-1985-4-1997-58 ***)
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

(*** define: member-1999-4-2004-22 ***)
    member this.LineComment(text: string) =
        fun (occurrence: SymbolOccurrence) ->
            let node = occurrence.fantomasNode

            node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "// %s" text), node.Range))
            occurrence

(*** define: member-2006-4-2012-57 ***)
    member this.LineCommentAnchored(text: string) =
        fun (occurrence: SymbolOccurrence) ->
            match this.tryXmlDocAnchor occurrence with
            | Some node ->
                node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "// %s" text), node.Range))
                occurrence
            | None -> occurrence |> this.LineComment text

(*** define: member-2014-4-2019-22 ***)
    member this.SummaryComment(summary: string) =
        fun (occurrence: SymbolOccurrence) ->
            let node = occurrence.fantomasNode

            node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "/// %s" summary), node.Range))
            occurrence

(*** define: member-2021-4-2029-22 ***)
    member this.SummaryComment(summaryLines: #seq<string>) =
        fun (occurrence: SymbolOccurrence) ->
            let node = occurrence.fantomasNode

            summaryLines
            |> Seq.iter (fun summary ->
                node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "/// %s" summary), node.Range)))

            occurrence

(*** define: member-2031-4-2037-63 ***)
    member this.SummaryCommentAnchored(summary: string) =
        fun (occurrence: SymbolOccurrence) ->
            match this.tryXmlDocAnchor occurrence with
            | Some node ->
                node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "/// %s" summary), node.Range))
                occurrence
            | None -> occurrence |> this.SummaryComment summary

(*** define: member-2039-4-2048-68 ***)
    member this.SummaryCommentAnchored(summaryLines: #seq<string>) =
        fun (occurrence: SymbolOccurrence) ->
            match this.tryXmlDocAnchor occurrence with
            | Some node ->
                summaryLines
                |> Seq.iter (fun summary ->
                    node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "/// %s" summary), node.Range)))

                occurrence
            | None -> occurrence |> this.SummaryComment summaryLines



(*** define: member-2052-4-2078-28 ***)
    member this.SetXmlDoc(documentation: XmlDocNode) =
        fun (oakNode: SyntaxOak.Node) ->
            match oakNode.GetType().GetProperty("XmlDoc") |> Option.ofObj with
            | Some property ->
                match BackingFieldResolver.GetBackingField(property) |> Option.ofObj with
                | Some backingField ->
                    match backingField.GetValue(oakNode) |> Option.ofObj with
                    | Some value ->
                        let oldXmlDoc = unbox<XmlDocNode option> value |> Option.get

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

(*** define: member-2080-4-2111-26 ***)
    member this.XmlDocComment(occurrence: SymbolOccurrence) =
        fun (documentation: XmlPart) ->
            let settings = XmlWriterSettings()
            settings.OmitXmlDeclaration <- true
            settings.ConformanceLevel <- ConformanceLevel.Fragment
            settings.Indent <- true
            settings.IndentChars <- "    "

            let lines =
                documentation
                |> ElementBuilder.writeToStringWith settings
                |> fun xml -> xml.TrimEnd([| '\r'; '\n' |])
                |> fun xml -> xml.Split([| "\r\n"; "\n" |], StringSplitOptions.None)
                |> Array.map (fun text -> "/// " + text)

            match this.tryXmlDocAnchor occurrence with
            | Some xmlDocAnchor ->
                let xmlDoc = XmlDocNode(lines, xmlDocAnchor.Range)

                xmlDocAnchor |> this.SetXmlDoc(xmlDoc)
                occurrence
            | None ->
                let node = occurrence.fantomasNode

                node.AddBefore(
                    TriviaNode(
                        TriviaContent.BlockComment(lines |> String.concat "\n" |> _.TrimEnd(), true, true),
                        node.Range
                    )
                )

                occurrence

(*** define: member-2113-4-2131-22 ***)
    member this.MarkdownComment(occurrence: SymbolOccurrence) =
        fun (markdownDocument: Markdig.Syntax.MarkdownDocument) ->
            let node =
                match this.tryXmlDocAnchor occurrence with
                | Some node -> node
                | None -> occurrence.fantomasNode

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

(*** define: member-2133-4-2140-22 ***)
    member this.RawBlockComment(occurrence: SymbolOccurrence) =
        fun (text: string) ->
            let node =
                this.tryXmlDocAnchor occurrence |> Option.defaultValue occurrence.fantomasNode

            node.AddBefore(TriviaNode(TriviaContent.BlockComment($"(*** raw ***)\n{text}\n", true, true), node.Range))

            occurrence

(*** define: member-2142-4-2146-46 ***)
    member this.HtmlComment(occurrence: SymbolOccurrence) =
        fun (htmlElement: FSharp.ViewEngine.HtmlElement) ->
            htmlElement
            |> FSharp.ViewEngine.Render.toString
            |> this.RawBlockComment occurrence


(*** define: member-2149-4-2154-22 ***)
    member this.CommandCommentBefore(text: string) =
        fun (occurrence: SymbolOccurrence) ->
            let node = occurrence.fantomasNode

            node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "(*** %s ***)" text), node.Range))
            occurrence

(*** define: member-2156-4-2162-66 ***)
    member this.CommandCommentBeforeAnchored(text: string) =
        fun (occurrence: SymbolOccurrence) ->
            match this.tryXmlDocAnchor occurrence with
            | Some node ->
                node.AddBefore(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "(*** %s ***)" text), node.Range))
                occurrence
            | None -> occurrence |> this.CommandCommentBefore text

(*** define: member-2164-4-2169-22 ***)
    member this.CommandCommentAfter(text: string) =
        fun (occurrence: SymbolOccurrence) ->
            let node = occurrence.fantomasNode

            node.AddAfter(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "(*** %s ***)" text), node.Range))
            occurrence

(*** define: member-2171-4-2177-65 ***)
    member this.CommandCommentAfterAnchored(text: string) =
        fun (occurrence: SymbolOccurrence) ->
            match this.tryXmlDocAnchor occurrence with
            | Some node ->
                node.AddAfter(TriviaNode(TriviaContent.CommentOnSingleLine(sprintf "(*** %s ***)" text), node.Range))
                occurrence
            | None -> occurrence |> this.CommandCommentAfter text

(*** define: member-2179-4-2181-80 ***)
    member this.DefineComment(occurrence: SymbolOccurrence) =
        occurrence
        |> this.CommandCommentBeforeAnchored $"define: {occurrence.commandName}"

(*** define: member-2183-4-2184-62 ***)
    member this.HideComment(occurrence: SymbolOccurrence) =
        occurrence |> this.CommandCommentBeforeAnchored "hide"

(*** define: member-2186-4-2188-81 ***)
    member this.IncludeComment(occurrence: SymbolOccurrence) =
        occurrence
        |> this.CommandCommentBeforeAnchored $"include: {occurrence.commandName}"

(*** define: member-2190-4-2191-61 ***)
    member this.RawComment(occurrence: SymbolOccurrence) =
        occurrence |> this.CommandCommentBeforeAnchored "raw"

(*** define: member-2193-4-2196-42 ***)
    member this.tryDefinitionOccurrenceOf(symbol: FSharpSymbol) =
        this.checkFileResults.GetUsesOfSymbolInFile(symbol)
        |> Seq.tryFind (fun usage -> usage.IsFromDefinition)
        |> Option.map this.occurrenceOfUse

(*** define: member-2198-4-2211-19 ***)
    member this.tryImplicitConstructorOccurrence(typeOccurrence: SymbolOccurrence) =

        match typeOccurrence.tryImplicitConstructor, this.tryXmlDocAnchor typeOccurrence with

        | Some constructor, Some(:? TypeNameNode as typeName) ->
            typeName.ImplicitConstructor
            |> Option.bind (fun constructorNode ->
                this.tryDefinitionOccurrenceOf constructor
                |> Option.map (fun occurrence ->
                    { occurrence with
                        fantomasNode = constructorNode
                        syntacticRole = SyntacticRole.ImplicitConstructor
                    }))

        | _ -> None

(*** define: member-2213-4-2214-77 ***)
    member this.tryParameterOccurrences(occurrence: SymbolOccurrence) =
        occurrence.tryParameters |> Seq.choose this.tryDefinitionOccurrenceOf

(*** define: member-2216-4-2217-82 ***)
    member this.tryInstanceMemberOccurrences(occurrence: SymbolOccurrence) =
        occurrence.tryInstanceMembers |> Seq.choose this.tryDefinitionOccurrenceOf

(*** define: member-2219-4-2223-22 ***)
    member this.occurrencesContainingName(name: string) =
        this.symbolUses
        |> Seq.filter (fun usage -> usage.lexicalForm.Contains name)
        |> this.usageOccurrences
        |> Seq.toArray

(*** define: member-2225-4-2229-22 ***)
    member this.occurrencesOfName(name: string) =
        this.symbolUses
        |> Seq.filter (fun usage -> usage.lexicalForm = name)
        |> this.usageOccurrences
        |> Seq.toArray

(*** define: member-2231-4-2236-22 ***)
    member this.occurrencesOfType(systemType: System.Type) =
        this.symbolUses
        |> Seq.filter (fun usage -> usage.lexicalForm = systemType.Name)
        |> this.usageOccurrences
        |> SymbolOccurrence.chooseReferentOfType systemType
        |> Seq.toArray

(*** define: member-2238-4-2243-31 ***)
    member this.definitionOf(identifier: string) =
        this.symbolUses
        |> Seq.filter (fun usage -> usage.lexicalForm = identifier)
        |> Seq.choose PragmaticContext.BindingDefinition.chooser
        |> Seq.exactlyOne
        |> this.occurrenceOfUse


(*** define: member-2246-4-2248-105 ***)
    member this.Declarations =
        this.oak.scriptModule.Declarations
        |> List.filter (fun declaration -> (ModuleDecl.Node declaration).Range.EndLine < this.cutoffLine)

(*** define: member-2250-4-2257-67 ***)
    member inline this.usesInRange(oakNode: #NodeBase) =

        this.symbolUses
        |> Seq.filter (fun usage ->
            (oakNode.Range.StartLine, oakNode.Range.StartColumn)
            <= (usage.Range.StartLine, usage.Range.StartColumn)
            && (usage.Range.EndLine, usage.Range.EndColumn)
               <= (oakNode.Range.EndLine, oakNode.Range.EndColumn))

(*** define: member-2259-4-2264-96 ***)
    member this.usesInRange(range: Fantomas.FCS.Text.Range) =
        this.symbolUses
        |> Seq.filter (fun usage ->
            (range.StartLine, range.StartColumn)
            <= (usage.Range.StartLine, usage.Range.StartColumn)
            && (usage.Range.EndLine, usage.Range.EndColumn) <= (range.EndLine, range.EndColumn))

(*** define: member-2266-4-2266-75 ***)
    member this.usesInRange(fcsNode: Node) = this.usesInRange fcsNode.Range

(*** define: member-2268-4-2269-52 ***)
    member this.usageOf(node: OpenModuleOrNamespaceNode) =
        this.usesInRange node.Name |> Seq.exactlyOne

(*** define: member-2271-4-2274-90 ***)
    member this.usageOf(node: BindingNode) =
        match node.FunctionName with
        | Choice1Of2 node -> this.usesInRange node |> Seq.exactlyOne
        | Choice2Of2 pattern -> Pattern.Node pattern |> this.usesInRange |> Seq.exactlyOne


(*** define: member-2277-4-2280-51 ***)
    member this.usagesOf(openItem: Open) =
        match openItem with
        | Open.ModuleOrNamespace node -> this.usesInRange node
        | Open.Target node -> this.usesInRange node


(*** define: member-2283-4-2288-24 ***)
    member this.ModuleDeclAttributes =
        this.Declarations
        |> List.choose (fun declaration ->
            match declaration with
            | ModuleDecl.Attributes decl -> Some decl
            | _ -> None)

(*** define: member-2290-4-2295-24 ***)
    member this.ModuleDeclDeclExprs =
        this.Declarations
        |> List.choose (fun declaration ->
            match declaration with
            | ModuleDecl.DeclExpr decl -> Some decl
            | _ -> None)

(*** define: member-2297-4-2302-24 ***)
    member this.ModuleDeclExceptions =
        this.Declarations
        |> List.choose (fun declaration ->
            match declaration with
            | ModuleDecl.Exception decl -> Some decl
            | _ -> None)

(*** define: member-2304-4-2309-24 ***)
    member this.ModuleDeclExternBindings =
        this.Declarations
        |> List.choose (fun declaration ->
            match declaration with
            | ModuleDecl.ExternBinding decl -> Some decl
            | _ -> None)

(*** define: member-2311-4-2316-24 ***)
    member this.ModuleDeclHashDirectiveList =
        this.Declarations
        |> List.choose (fun declaration ->
            match declaration with
            | ModuleDecl.HashDirectiveList decl -> Some decl
            | _ -> None)

(*** define: member-2318-4-2320-65 ***)
    member this.HashDirectives =
        this.ModuleDeclHashDirectiveList
        |> List.collect (fun listNode -> listNode.HashDirectives)

(*** define: member-2322-4-2327-24 ***)
    member this.ModuleDeclModuleAbbrevs =
        this.Declarations
        |> List.choose (fun declaration ->
            match declaration with
            | ModuleDecl.ModuleAbbrev decl -> Some decl
            | _ -> None)

(*** define: member-2329-4-2334-24 ***)
    member this.ModuleDeclNestedModules =
        this.Declarations
        |> List.choose (fun declaration ->
            match declaration with
            | ModuleDecl.NestedModule decl -> Some decl
            | _ -> None)

(*** define: member-2336-4-2341-24 ***)
    member this.ModuleDeclOpenLists =
        this.Declarations
        |> List.choose (fun declaration ->
            match declaration with
            | ModuleDecl.OpenList decl -> Some decl
            | _ -> None)

(*** define: member-2343-4-2348-24 ***)
    member this.ModuleDeclTopLevelBindings =
        this.Declarations
        |> List.choose (fun declaration ->
            match declaration with
            | ModuleDecl.TopLevelBinding decl -> Some decl
            | _ -> None)

(*** define: member-2350-4-2355-24 ***)
    member this.ModuleDeclTypeDefns =
        this.Declarations
        |> List.choose (fun declaration ->
            match declaration with
            | ModuleDecl.TypeDefn decl -> Some decl
            | _ -> None)

(*** define: member-2357-4-2362-24 ***)
    member this.ModuleDeclVals =
        this.Declarations
        |> List.choose (fun declaration ->
            match declaration with
            | ModuleDecl.Val decl -> Some decl
            | _ -> None)

(*** define: member-2364-4-2370-33 ***)
    member this.Opens =
        this.ModuleDeclOpenLists
        |> Seq.collect (fun openList -> openList.Opens)
        |> Seq.sortBy (fun openItem ->
            this.usagesOf openItem
            |> Seq.map (fun usage -> usage.lexicalForm)
            |> String.concat ".")

(*** define: member-2372-4-2373-85 ***)
    member this.lexicalFormOf(openItem: Open) =
        this.usesInRange openItem.Range |> Seq.map _.lexicalForm |> String.concat "."

(*** define: member-2375-4-2378-28 ***)
    member this.lexicalFormOf(node: OpenModuleOrNamespaceNode) =
        this.usesInRange node.Name
        |> Seq.map (fun usage -> usage.lexicalForm)
        |> String.concat "."

(*** define: member-2380-4-2383-28 ***)
    member this.lexicalFormOf(node: IdentListNode) =
        this.usesInRange node
        |> Seq.map (fun usage -> usage.lexicalForm)
        |> String.concat "."

(*** define: member-2385-4-2393-32 ***)
    member this.lexicalFormOf(node: ParsedHashDirectiveNode) =
        node.Ident
        + " "
        + (node.Args
           |> List.map (fun arg ->
               match arg with
               | Choice1Of2 textNode -> textNode.Text
               | Choice2Of2 identList -> this.lexicalFormOf identList)
           |> String.concat " ")


(*** define: member-2396-4-2403-51 ***)
    member this.OpenGroups =
        this.Opens
        |> Seq.groupBy (fun openItem ->
            let lexicalForm = this.lexicalFormOf openItem

            match lexicalForm.IndexOf "." with
            | -1 -> lexicalForm
            | index -> lexicalForm[0 .. index - 1])

(*** define: member-2405-4-2410-29 ***)
    member this.SystemOpens =
        this.OpenGroups
        |> Seq.collect (fun (groupName, opens) ->
            match groupName with
            | "System" -> opens
            | _ -> Seq.empty)

(*** define: member-2412-4-2417-25 ***)
    member this.NonSystemOpens =
        this.OpenGroups
        |> Seq.collect (fun (groupName, opens) ->
            match groupName with
            | "System" -> Seq.empty
            | _ -> opens)


(*** define: member-2420-4-2425-39 ***)
    member this.OpenModuleOrNamespaceNodes =
        this.Opens
        |> Seq.choose (fun openItem ->
            match openItem with
            | Open.ModuleOrNamespace node -> Some node
            | Open.Target node -> None)

(*** define: member-2427-4-2434-28 ***)
    member this.OpenModuleNodes =
        this.OpenModuleOrNamespaceNodes
        |> Seq.filter (fun node ->
            let lastUsage = this.usesInRange node.Name |> Seq.last

            match lastUsage.tryEntity with
            | Some entity -> entity.IsFSharpModule
            | None -> false)

(*** define: member-2436-4-2443-28 ***)
    member this.OpenNamespaceNodes =
        this.OpenModuleOrNamespaceNodes
        |> Seq.filter (fun node ->
            let lastUsage = this.usesInRange node.Name |> Seq.last

            match lastUsage.tryEntity with
            | Some entity -> entity.IsNamespace
            | None -> false)

(*** define: member-2445-4-2450-44 ***)
    member this.OpenTargetNodes =
        this.Opens
        |> Seq.choose (fun openItem ->
            match openItem with
            | Open.ModuleOrNamespace node -> None
            | Open.Target node -> Some node)

(*** define: module-2452-0-2478-95 ***)

module Ast =
(*** define: let-2453-4-2455-27 ***)

    let MarkdownComment (markdownDocument: Markdig.Syntax.MarkdownDocument) =
        sprintf "(**\n%s\n*)" (markdownDocument.asString.TrimEnd([| '\r'; '\n' |]))
        |> Ast.ConstantExpr

(*** define: let-2457-4-2457-79 ***)

    let CommandComment (text: string) = $"(*** {text} ***)" |> Ast.ConstantExpr
(*** define: let-2459-4-2459-85 ***)

    let DefineComment (commandName: string) = CommandComment $"define: {commandName}"
(*** define: let-2461-4-2463-57 ***)

    let HtmlComment (htmlElement: FSharp.ViewEngine.HtmlElement) =
        let htmlString = htmlElement |> FSharp.ViewEngine.Render.toString
        Ast.ConstantExpr $"(*** raw ***)\n{htmlString}\n"

(*** define: let-2465-4-2466-48 ***)

    let IncludeComment (commandName: string) =
        CommandComment $"include: {commandName}"

(*** define: let-2468-4-2472-9 ***)

    let IncludeMarkdownComment (occurrence: SymbolOccurrence) (markdownDocument: Markdig.Syntax.MarkdownDocument) =
        seq {
            MarkdownComment markdownDocument
            CommandComment $"include: {occurrence.commandName}"
        }

(*** define: let-2474-4-2475-72 ***)

    let Open (openItem: Open) =
        Ast.EscapeHatch(ModuleDecl.OpenList(OpenListNode([ openItem ])))

(*** define: let-2477-4-2478-95 ***)

    let HashDirective (hashDirective: ParsedHashDirectiveNode) =
        Ast.EscapeHatch(ModuleDecl.HashDirectiveList(HashDirectiveListNode([ hashDirective ])))

(*** define: module-2480-0-2480-32 ***)

module xmldoc = xmlDocumentation
(*** define: type-2481-0-2481-16 ***)
type html = Html
(*** define: module-2482-0-2482-51 ***)
module md = markdownAuthoring.markdownDocumentation
(*** define: type-2484-0-2487-11 ***)

[<RequireQualifiedAccess>]
type LiterateWeb =
(*** define: union-case-2486-4-2486-12 ***)
    | Tangle
(*** define: union-case-2487-4-2487-11 ***)
    | Weave

(*** define: type-2493-0-2514-34 ***)





type FSharpSymbol with
(*** define: member-2494-4-2507-19 ***)
    member this.tryXmlDocSig =
        match this with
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

(*** define: member-2509-4-2509-46 ***)
    member this.lexicalForm = this.DisplayName

(*** define: member-2511-4-2514-34 ***)
    member this.commandName =
        match this.tryXmlDocSig with
        | Some xmlDocSig -> xmlDocSig.Replace(":", ".")
        | None -> this.lexicalForm

(*** define: type-2516-0-2517-53 ***)

type FSharpSymbolUse with
(*** define: member-2517-4-2517-53 ***)
    member this.commandName = this.Symbol.commandName

(*** define: type-2519-0-2542-78 ***)

type TypeDefn with
(*** define: member-2520-4-2530-75 ***)
    member this.Range =
        match this with
        | TypeDefn.Enum typeDefnEnumNode -> typeDefnEnumNode.Range
        | TypeDefn.Union typeDefnUnionNode -> typeDefnUnionNode.Range
        | TypeDefn.Record typeDefnRecordNode -> typeDefnRecordNode.Range
        | TypeDefn.None typeNameNode -> typeNameNode.Range
        | TypeDefn.Abbrev typeDefnAbbrevNode -> typeDefnAbbrevNode.Range
        | TypeDefn.Explicit typeDefnExplicitNode -> typeDefnExplicitNode.Range
        | TypeDefn.Augmentation typeDefnAugmentationNode -> typeDefnAugmentationNode.Range
        | TypeDefn.Delegate typeDefnDelegateNode -> typeDefnDelegateNode.Range
        | TypeDefn.Regular typeDefnRegularNode -> typeDefnRegularNode.Range

(*** define: member-2532-4-2542-78 ***)
    member this.typeName =
        match this with
        | TypeDefn.Enum typeDefnEnumNode -> typeDefnEnumNode.TypeName
        | TypeDefn.Union typeDefnUnionNode -> typeDefnUnionNode.TypeName
        | TypeDefn.Record typeDefnRecordNode -> typeDefnRecordNode.TypeName
        | TypeDefn.None typeNameNode -> typeNameNode
        | TypeDefn.Abbrev typeDefnAbbrevNode -> typeDefnAbbrevNode.TypeName
        | TypeDefn.Explicit typeDefnExplicitNode -> typeDefnExplicitNode.TypeName
        | TypeDefn.Augmentation typeDefnAugmentationNode -> typeDefnAugmentationNode.TypeName
        | TypeDefn.Delegate typeDefnDelegateNode -> typeDefnDelegateNode.TypeName
        | TypeDefn.Regular typeDefnRegularNode -> typeDefnRegularNode.TypeName

(*** define: type-2546-0-2553-85 ***)



type FSharpScript with
(*** define: member-2547-4-2550-28 ***)
    member this.lexicalFormOf(multipleText: MultipleTextsNode) =
        multipleText.Content
        |> List.map (fun content -> content.Text)
        |> String.concat " "

(*** define: member-2552-4-2553-85 ***)
    member this.lexicalFormOf(typeDefn: TypeDefn) =
        this.usesInRange typeDefn.Range |> Seq.map _.lexicalForm |> String.concat "."

(*** raw ***)
<article><header>Introduction</header><p>this is an introductory paragraph</p></article>

