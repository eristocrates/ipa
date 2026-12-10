
module MetaLiterate

val consolew: text: string -> unit

val consolewl: line: string -> unit

module xmlDocumentation =
  
  type InlinePart = private | InlinePart of LitXml.XmlPart
  
  type FlowPart = private | FlowPart of LitXml.XmlPart
  
  type SectionPart = private | SectionPart of LitXml.XmlPart
  
  type ListFieldPart = private | ListFieldPart of LitXml.XmlPart
  
  type ListEntryPart = private | ListEntryPart of LitXml.XmlPart
  
  type ListKind =
    | Bullet
    | Number
    | Table
  
  type ListTypeAttribute = private | ListTypeAttribute of ListKind
  
  type CrefAttribute = private | CrefAttribute of string
  
  type HrefAttribute = private | HrefAttribute of string
  
  type LangwordAttribute = private | LangwordAttribute of string
  
  type PathAttribute = private | PathAttribute of string
  
  type IndexAttribute = private | IndexAttribute of int
  
  val _type: kind: ListKind -> ListTypeAttribute
  
  val _cref: identifier: string -> CrefAttribute
  
  val _href: url: string -> HrefAttribute
  
  val _langword: keyword: string -> LangwordAttribute
  
  val _path: xpath: string -> PathAttribute
  
  val _index: index: int -> IndexAttribute
  
  val private combiner: LitXml.ElementBuilder
  
  val private combineParts: parts: LitXml.XmlPart seq -> LitXml.XmlPart
  
  val private element: name: string -> attributes: LitXml.XmlPart list -> content: LitXml.XmlPart -> LitXml.XmlPart
  
  val private emptyElement: name: string -> LitXml.XmlPart
  
  type PartsBuilder<'Result> =
    
    new: finish: (LitXml.XmlPart -> 'Result) -> PartsBuilder<'Result>
    
    member Combine: left: LitXml.XmlPart * right: LitXml.XmlPart -> LitXml.XmlPart
    
    member Delay: build: (unit -> LitXml.XmlPart) -> LitXml.XmlPart
    
    member For: values: 'T seq * body: ('T -> LitXml.XmlPart) -> LitXml.XmlPart
    
    member Run: content: LitXml.XmlPart -> 'Result
    
    member Zero: unit -> LitXml.XmlPart
  
  type TextBuilder<'Result> =
    inherit PartsBuilder<'Result>
    
    new: finish: (LitXml.XmlPart -> 'Result) -> TextBuilder<'Result>
    
    member Yield: text: string -> LitXml.XmlPart
    
    member YieldFrom: lines: string seq -> LitXml.XmlPart
  
  type InlineBuilder<'Result> =
    inherit TextBuilder<'Result>
    
    new: finish: (LitXml.XmlPart -> 'Result) -> InlineBuilder<'Result>
    
    member Yield: InlinePart -> LitXml.XmlPart
    
    member YieldFrom: parts: InlinePart seq -> LitXml.XmlPart
  
  type FlowBuilder<'Result> =
    inherit InlineBuilder<'Result>
    
    new: finish: (LitXml.XmlPart -> 'Result) -> FlowBuilder<'Result>
    
    member Yield: FlowPart -> LitXml.XmlPart
    
    member YieldFrom: parts: FlowPart seq -> LitXml.XmlPart
  
  type DocumentationBuilder<'Result> =
    inherit PartsBuilder<'Result>
    
    new: finish: (LitXml.XmlPart -> 'Result) -> DocumentationBuilder<'Result>
    
    member Yield: SectionPart -> LitXml.XmlPart
    
    member YieldFrom: parts: SectionPart seq -> LitXml.XmlPart
  
  val private inlineElement: name: string -> InlineBuilder<InlinePart>
  
  val private flowElement: name: string -> InlineBuilder<FlowPart>
  
  val private section: name: string -> FlowBuilder<SectionPart>
  
  val private namedSection: elementName: string -> name: 'a -> FlowBuilder<SectionPart>
  
  val private namedInline: elementName: string -> name: 'a -> InlinePart
  
  val comment: DocumentationBuilder<LitXml.XmlPart>
  
  val single: SectionPart -> LitXml.XmlPart
  
  val summary: FlowBuilder<SectionPart>
  
  val remarks: FlowBuilder<SectionPart>
  
  val returns: FlowBuilder<SectionPart>
  
  val param: name: 'a -> FlowBuilder<SectionPart>
  
  val paramref: name: 'a -> InlinePart
  
  val exception': cref: 'a -> FlowBuilder<SectionPart>
  
  val value: FlowBuilder<SectionPart>
  
  val para: InlineBuilder<FlowPart>
  
  val c: InlineBuilder<InlinePart>
  
  val tt: InlineBuilder<InlinePart>
  
  val b: InlineBuilder<InlinePart>
  
  val i: InlineBuilder<InlinePart>
  
  val u: InlineBuilder<InlinePart>
  
  val br: InlinePart
  
  val code: TextBuilder<FlowPart>
  
  val example: FlowBuilder<SectionPart>
  
  val private describedItem: content: LitXml.XmlPart -> LitXml.XmlPart
  
  type ListPiece =
    private | ListKindSelection of ListKind
            | ListContent of LitXml.XmlPart
  
  type ListBuilder =
    
    new: fixedKind: ListKind option -> ListBuilder
    
    member Combine: left: ListPiece list * right: ListPiece list -> ListPiece list
    
    member Delay: build: (unit -> ListPiece list) -> ListPiece list
    
    member For: values: 'T seq * body: ('T -> ListPiece list) -> ListPiece list
    
    member Run: pieces: ListPiece list -> FlowPart
    
    member Yield: ListEntryPart -> ListPiece list
    
    member Yield: FlowPart -> ListPiece list
    
    member Yield: InlinePart -> ListPiece list
    
    member Yield: text: string -> ListPiece list
    
    member Yield: ListTypeAttribute -> ListPiece list
    
    member YieldFrom: entries: ListEntryPart seq -> ListPiece list
    
    member Zero: unit -> ListPiece list
  
  type ListEntryBuilder =
    inherit PartsBuilder<ListEntryPart>
    
    new: elementName: string -> ListEntryBuilder
    
    member Yield: FlowPart -> LitXml.XmlPart
    
    member Yield: InlinePart -> LitXml.XmlPart
    
    member Yield: text: string -> LitXml.XmlPart
    
    member Yield: ListFieldPart -> LitXml.XmlPart
    
    member YieldFrom: fields: ListFieldPart seq -> LitXml.XmlPart
  
  val private listField: elementName: string -> FlowBuilder<ListFieldPart>
  
  val list': ListBuilder
  
  val bulletList: ListBuilder
  
  val numberedList: ListBuilder
  
  val tableList: ListBuilder
  
  val listheader: ListEntryBuilder
  
  val item: ListEntryBuilder
  
  val term: FlowBuilder<ListFieldPart>
  
  val description: FlowBuilder<ListFieldPart>
  
  type ReferenceKind =
    private | CodeReference of string
            | WebReference of string
            | KeywordReference of string
  
  type ReferencePiece =
    private | ReferenceTarget of ReferenceKind
            | ReferenceContent of LitXml.XmlPart
  
  type ReferenceBuilder<'Result> =
    
    new: elementName: string * finish: (LitXml.XmlPart -> 'Result) -> ReferenceBuilder<'Result>
    
    member Combine: left: ReferencePiece list * right: ReferencePiece list -> ReferencePiece list
    
    member Delay: build: (unit -> ReferencePiece list) -> ReferencePiece list
    
    member For: values: 'T seq * body: ('T -> ReferencePiece list) -> ReferencePiece list
    
    member Run: pieces: ReferencePiece list -> 'Result
    
    member Yield: InlinePart -> ReferencePiece list
    
    member Yield: text: string -> ReferencePiece list
    
    member Yield: HrefAttribute -> ReferencePiece list
    
    member Yield: CrefAttribute -> ReferencePiece list
    
    member YieldFrom: parts: InlinePart seq -> ReferencePiece list
    
    member Zero: unit -> ReferencePiece list
  
  type SeeBuilder =
    inherit ReferenceBuilder<InlinePart>
    
    new: unit -> SeeBuilder
    
    member Yield: LangwordAttribute -> ReferencePiece list
  
  type SeeAlsoBuilder =
    inherit ReferenceBuilder<SectionPart>
    
    new: unit -> SeeAlsoBuilder
  
  val see: SeeBuilder
  
  val seealso: SeeAlsoBuilder
  
  val a: href: 'a -> InlineBuilder<InlinePart>
  
  type InheritdocPiece =
    private | InheritdocReference of string
            | InheritdocPath of string
  
  type InheritdocBuilder =
    
    new: unit -> InheritdocBuilder
    
    member Combine: left: InheritdocPiece list * right: InheritdocPiece list -> InheritdocPiece list
    
    member Delay: build: (unit -> InheritdocPiece list) -> InheritdocPiece list
    
    member Run: pieces: InheritdocPiece list -> SectionPart
    
    member Yield: PathAttribute -> InheritdocPiece list
    
    member Yield: CrefAttribute -> InheritdocPiece list
    
    member Zero: unit -> InheritdocPiece list
  
  val inheritdoc: InheritdocBuilder
  
  val include': file: 'a -> path: 'b -> SectionPart
  
  val typeparam: name: 'a -> FlowBuilder<SectionPart>
  
  val typeparamref: name: 'a -> InlinePart
  
  val permission: cref: 'a -> FlowBuilder<SectionPart>
  
  val safety: FlowBuilder<SectionPart>
  
  val namespacedoc: DocumentationBuilder<SectionPart>
  
  val exclude: SectionPart
  
  type CategoryPiece =
    private | CategoryIndex of int
            | CategoryContent of LitXml.XmlPart
  
  type CategoryBuilder =
    
    new: unit -> CategoryBuilder
    
    member Combine: left: CategoryPiece list * right: CategoryPiece list -> CategoryPiece list
    
    member Delay: build: (unit -> CategoryPiece list) -> CategoryPiece list
    
    member Run: pieces: CategoryPiece list -> SectionPart
    
    member Yield: InlinePart -> CategoryPiece list
    
    member Yield: text: string -> CategoryPiece list
    
    member Yield: IndexAttribute -> CategoryPiece list
    
    member Zero: unit -> CategoryPiece list
  
  val category: CategoryBuilder

module markdownAuthoring =
  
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
  
  type MarkdownListItem = private | MarkdownListItem of Markdig.Syntax.ListItemBlock
  
  type MarkdownListInstruction =
    | NewItem of Markdig.Syntax.Block
    | ExplicitItem of MarkdownListItem
    | NestedList of Markdig.Syntax.ListBlock
  
  type MarkdownListBuilder =
    
    new: construct: (MarkdownListInstruction list -> Markdig.Syntax.ListBlock) -> MarkdownListBuilder
    
    member Combine: left: 'a list * right: 'a list -> 'a list
    
    member Delay: build: (unit -> MarkdownListInstruction list) -> MarkdownListInstruction list
    
    member Run: instructions: MarkdownListInstruction list -> Markdig.Syntax.ListBlock
    
    member Yield: nested: Markdig.Syntax.ListBlock -> MarkdownListInstruction list
    
    member Yield: item: MarkdownListItem -> MarkdownListInstruction list
    
    member Yield: block: Markdig.Syntax.Block -> MarkdownListInstruction list
    
    member Yield: text: string -> MarkdownListInstruction list
    
    member Zero: unit -> 'b list
  
  type MarkdownChildrenBuilder<'Child,'Result> =
    
    new: construct: ('Child list -> 'Result) -> MarkdownChildrenBuilder<'Child,'Result>
    
    member Combine: left: 'a list * right: 'a list -> 'a list
    
    member Delay: build: (unit -> 'Child list) -> 'Child list
    
    member Run: children: 'Child list -> 'Result
    
    member Yield: child: 'Child -> 'Child list
    
    member YieldFrom: children: 'Child seq -> 'Child list
    
    member Zero: unit -> 'a list
  
  type MarkdownInlineBuilder<'Result> =
    inherit MarkdownChildrenBuilder<Markdig.Syntax.Inlines.Inline,'Result>
    
    new: construct: (Markdig.Syntax.Inlines.Inline list -> 'Result) -> MarkdownInlineBuilder<'Result>
    
    member Yield: text: string -> Markdig.Syntax.Inlines.Inline list
  
  type MarkdownBlockBuilder<'Result> =
    inherit MarkdownChildrenBuilder<Markdig.Syntax.Block,'Result>
    
    new: construct: (Markdig.Syntax.Block list -> 'Result) -> MarkdownBlockBuilder<'Result>
  
  module markdownDocumentation =
    
    val private appendInlines: container: Markdig.Syntax.Inlines.ContainerInline -> children: Markdig.Syntax.Inlines.Inline list -> unit
    
    val private inlineContainer: children: Markdig.Syntax.Inlines.Inline list -> Markdig.Syntax.Inlines.ContainerInline
    
    val private appendBlocks: container: Markdig.Syntax.ContainerBlock -> children: Markdig.Syntax.Block list -> unit
    
    val private setRawLines: block: Markdig.Syntax.LeafBlock -> text: string -> unit
    
    val heading: level: ATXHeading -> MarkdownInlineBuilder<Markdig.Syntax.Block>
    
    val h1: MarkdownInlineBuilder<Markdig.Syntax.Block>
    
    val h2: MarkdownInlineBuilder<Markdig.Syntax.Block>
    
    val h3: MarkdownInlineBuilder<Markdig.Syntax.Block>
    
    val h4: MarkdownInlineBuilder<Markdig.Syntax.Block>
    
    val h5: MarkdownInlineBuilder<Markdig.Syntax.Block>
    
    val h6: MarkdownInlineBuilder<Markdig.Syntax.Block>
    
    val paragraph: MarkdownInlineBuilder<Markdig.Syntax.Block>
    
    val private emphasisBuilder: count: int -> MarkdownInlineBuilder<Markdig.Syntax.Inlines.Inline>
    
    val emphasis: MarkdownInlineBuilder<Markdig.Syntax.Inlines.Inline>
    
    val strong: MarkdownInlineBuilder<Markdig.Syntax.Inlines.Inline>
    
    val codeSpan: value: string -> Markdig.Syntax.Inlines.Inline
    
    val softBreak: unit -> Markdig.Syntax.Inlines.Inline
    
    val hardBreak: unit -> Markdig.Syntax.Inlines.Inline
    
    val htmlInlineText: html: string -> Markdig.Syntax.Inlines.Inline
    
    val htmlInline: MarkdownChildrenBuilder<FSharp.ViewEngine.HtmlElement,Markdig.Syntax.Inlines.Inline>
    
    val autolink: url: string -> Markdig.Syntax.Inlines.Inline
    
    val emailLink: address: string -> Markdig.Syntax.Inlines.Inline
    
    val private linkBuilder: isImage: bool -> url: string -> title: string option -> MarkdownInlineBuilder<Markdig.Syntax.Inlines.Inline>
    
    val link: url: string -> MarkdownInlineBuilder<Markdig.Syntax.Inlines.Inline>
    
    val titledLink: url: string -> title: string -> MarkdownInlineBuilder<Markdig.Syntax.Inlines.Inline>
    
    val image: url: string -> MarkdownInlineBuilder<Markdig.Syntax.Inlines.Inline>
    
    val titledImage: url: string -> title: string -> MarkdownInlineBuilder<Markdig.Syntax.Inlines.Inline>
    
    val referenceLink: label: string -> MarkdownInlineBuilder<Markdig.Syntax.Inlines.Inline>
    
    val referenceDefinition: label: string -> url: string -> Markdig.Syntax.Block
    
    val quote: MarkdownBlockBuilder<Markdig.Syntax.Block>
    
    val thematicBreak: unit -> Markdig.Syntax.Block
    
    val fencedCodeWith: marker: CodeFenceMarker -> language: string -> source: string -> Markdig.Syntax.Block
    
    val fencedCode: language: string -> source: string -> Markdig.Syntax.Block
    
    val htmlBlockText: html: string -> Markdig.Syntax.Block
    
    val htmlBlock: MarkdownChildrenBuilder<FSharp.ViewEngine.HtmlElement,Markdig.Syntax.Block>
    
    val listItem: MarkdownBlockBuilder<MarkdownListItem>
    
    val list: marker: ListMarker -> spacing: ListSpacing -> MarkdownListBuilder
    
    val bulletList: MarkdownListBuilder
    
    val numberedList: MarkdownListBuilder
    
    val looseBulletList: MarkdownListBuilder
    
    val looseNumberedList: MarkdownListBuilder
    
    val document: MarkdownBlockBuilder<Markdig.Syntax.MarkdownDocument>
type Markdig.Syntax.MarkdownDocument with
  
  member asString: string

module FSharpSource =
  
  val TypeChecker: FSharp.Compiler.CodeAnalysis.FSharpChecker
type Fantomas.Core.SyntaxOak.Oak with
  
  member fantomasText: string
type Fantomas.Core.SyntaxOak.Node with
  
  member DescendantsAndSelf: Fantomas.Core.SyntaxOak.Node seq
type Fantomas.Core.SyntaxOak.Node with
  
  member hasXmlDocProperty: bool
type Fantomas.Core.SyntaxOak.Node with
  
  member hasPrecedingComment: bool
type Fantomas.Core.SyntaxOak.Node with
  
  member hasXmlDocumentation: bool

type XmlDocContent =
  {
    summary: string option
    remarks: string option
  }
  
  static member empty: XmlDocContent

type SymbolOccurrence =
  {
    symbolNode: Fantomas.Core.SyntaxOak.Node
    symbolUse: FSharp.Compiler.CodeAnalysis.FSharpSymbolUse
    semanticReferent: SemanticReferent
    pragmaticContext: PragmaticContext
    syntacticRole: SyntacticRole
  }
  
  member commandName: string
  
  member displayName: string
  
  member range: FSharp.Compiler.Text.range
  
  member symbol: FSharp.Compiler.Symbols.FSharpSymbol
  
  member tryConstructors: FSharp.Compiler.Symbols.FSharpMemberOrFunctionOrValue seq
  
  member tryEntity: FSharp.Compiler.Symbols.FSharpEntity option
  
  member tryFunction: FSharp.Compiler.Symbols.FSharpMemberOrFunctionOrValue option
  
  member tryFunctions: FSharp.Compiler.Symbols.FSharpMemberOrFunctionOrValue seq
  
  member tryImplicitConstructor: FSharp.Compiler.Symbols.FSharpMemberOrFunctionOrValue option
  
  member tryImplicitConstructors: FSharp.Compiler.Symbols.FSharpMemberOrFunctionOrValue seq
  
  member tryInstanceMembers: FSharp.Compiler.Symbols.FSharpMemberOrFunctionOrValue seq
  
  member tryMember: FSharp.Compiler.Symbols.FSharpMemberOrFunctionOrValue option
  
  member tryMembers: FSharp.Compiler.Symbols.FSharpMemberOrFunctionOrValue seq
  
  member tryMethods: FSharp.Compiler.Symbols.FSharpMemberOrFunctionOrValue seq
  
  member tryParameters: FSharp.Compiler.Symbols.FSharpParameter seq
  
  member tryProperties: FSharp.Compiler.Symbols.FSharpMemberOrFunctionOrValue seq
  
  member tryStaticMembers: FSharp.Compiler.Symbols.FSharpMemberOrFunctionOrValue seq
  
  member tryValue: FSharp.Compiler.Symbols.FSharpMemberOrFunctionOrValue option
  
  member tryValues: FSharp.Compiler.Symbols.FSharpMemberOrFunctionOrValue seq
  
  member tryXmlDocSig: string option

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
  
  static member ofSymbolUse: symbolUse: FSharp.Compiler.CodeAnalysis.FSharpSymbolUse -> PragmaticContext
  
  member chooser: symbolUse: FSharp.Compiler.CodeAnalysis.FSharpSymbolUse -> FSharp.Compiler.CodeAnalysis.FSharpSymbolUse option
  
  member chooser: occurrence: SymbolOccurrence -> SymbolOccurrence option

and [<RequireQualifiedAccess>] SemanticReferent =
  | Namespace
  | Module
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
  | UnionCase
  | Field
  | RecordField
  | AnonymousRecordField
  | UnionCaseField
  | EnumCase
  | Constructor
  | ImplicitConstructor
  | Member
  | Method
  | Property
  | Event
  | ExtensionMethod
  | ExtensionProperty
  | Function
  | Value
  | ActivePattern
  | OtherMember
  | Parameter
  | GenericParameter
  | StaticallyResolvedTypeParameter
  | MeasureParameter
  | StaticParameter
  | GenericMemberConstraint
  | ActivePatternCase
  | Other
  
  static member ofSymbol: symbol: FSharp.Compiler.Symbols.FSharpSymbol -> SemanticReferent
  
  member chooser: occurrence: SymbolOccurrence -> SymbolOccurrence option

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
  
  static member ofNode: node: Fantomas.Core.SyntaxOak.Node -> SyntacticRole
  
  member chooser: occurrence: SymbolOccurrence -> SymbolOccurrence option

module SymbolOccurrence =
  
  val chooseContext: context: PragmaticContext -> occurrences: #seq<SymbolOccurrence> -> SymbolOccurrence seq
  
  val chooseReferent: referent: SemanticReferent -> occurrences: #seq<SymbolOccurrence> -> SymbolOccurrence seq
  
  val chooseReferentOfType: systemType: System.Type -> occurrences: #seq<SymbolOccurrence> -> SymbolOccurrence seq
  
  val chooseRole: role: SyntacticRole -> occurrences: #seq<SymbolOccurrence> -> SymbolOccurrence seq
  
  val filterName: name: string -> occurrences: #seq<SymbolOccurrence> -> SymbolOccurrence seq

type SymbolObservation =
  {
    linesAbove: SymbolOccurrence array
    currentLine: SymbolOccurrence array
    linesBelow: SymbolOccurrence array
  }
  
  member closestAbove: SymbolOccurrence option
  
  member closestBelow: SymbolOccurrence option

type FSharpScript =
  {
    checkFileResults: FSharp.Compiler.CodeAnalysis.FSharpCheckFileResults
    oak: Fantomas.Core.SyntaxOak.Oak
    cutoffLine: int
  }
  
  static member aboveLine: cutoffLine: int -> FSharpScript
  
  member BlockComment: text: string -> (SymbolOccurrence -> SymbolOccurrence)
  
  member BlockCommentAnchored: text: string -> (SymbolOccurrence -> SymbolOccurrence)
  
  member CommandCommentAfter: text: string -> (SymbolOccurrence -> SymbolOccurrence)
  
  member CommandCommentAfterAnchored: text: string -> (SymbolOccurrence -> SymbolOccurrence)
  
  member CommandCommentBefore: text: string -> (SymbolOccurrence -> SymbolOccurrence)
  
  member CommandCommentBeforeAnchored: text: string -> (SymbolOccurrence -> SymbolOccurrence)
  
  member DefineComment: occurrence: SymbolOccurrence -> SymbolOccurrence
  
  member HideComment: occurrence: SymbolOccurrence -> SymbolOccurrence
  
  member HtmlComment: occurrence: SymbolOccurrence -> (FSharp.ViewEngine.HtmlElement -> SymbolOccurrence)
  
  member IncludeComment: occurrence: SymbolOccurrence -> SymbolOccurrence
  
  member LineComment: text: string -> (SymbolOccurrence -> SymbolOccurrence)
  
  member LineCommentAnchored: text: string -> (SymbolOccurrence -> SymbolOccurrence)
  
  member MarkdownComment: occurrence: SymbolOccurrence -> (Markdig.Syntax.MarkdownDocument -> SymbolOccurrence)
  
  member RawBlockComment: occurrence: SymbolOccurrence -> (string -> SymbolOccurrence)
  
  member RawComment: occurrence: SymbolOccurrence -> SymbolOccurrence
  
  member SetXmlDoc: documentation: Fantomas.Core.SyntaxOak.XmlDocNode -> (Fantomas.Core.SyntaxOak.Node -> unit)
  
  member SummaryComment: summaryLines: #seq<string> -> (SymbolOccurrence -> SymbolOccurrence)
  
  member SummaryComment: summary: string -> (SymbolOccurrence -> SymbolOccurrence)
  
  member SummaryCommentAnchored: summaryLines: #seq<string> -> (SymbolOccurrence -> SymbolOccurrence)
  
  member SummaryCommentAnchored: summary: string -> (SymbolOccurrence -> SymbolOccurrence)
  
  member XmlDocComment: occurrence: SymbolOccurrence -> (LitXml.XmlPart -> SymbolOccurrence)
  
  member definitionOf: identifier: string -> SymbolOccurrence
  
  member nodeOfUse: symbolUse: FSharp.Compiler.CodeAnalysis.FSharpSymbolUse -> Fantomas.Core.SyntaxOak.Node
  
  member observe: [<System.Runtime.CompilerServices.CallerLineNumber; System.Runtime.InteropServices.Optional; System.Runtime.InteropServices.DefaultParameterValue ((0 :> obj))>] callerLine: int -> (string -> SymbolObservation)
  
  member occurrenceOfNode: node: Fantomas.Core.SyntaxOak.Node -> SymbolOccurrence
  
  member occurrenceOfUse: symbolUse: FSharp.Compiler.CodeAnalysis.FSharpSymbolUse -> SymbolOccurrence
  
  member occurrencesContainingName: name: string -> SymbolOccurrence array
  
  member occurrencesOfName: name: string -> SymbolOccurrence array
  
  member occurrencesOfType: systemType: System.Type -> SymbolOccurrence array
  
  member tryDefinitionOccurrenceOf: symbol: FSharp.Compiler.Symbols.FSharpSymbol -> SymbolOccurrence option
  
  member tryImplicitConstructorOccurrence: typeOccurrence: SymbolOccurrence -> SymbolOccurrence option
  
  member tryInstanceMemberOccurrences: occurrence: SymbolOccurrence -> SymbolOccurrence seq
  
  member tryParameterOccurrences: occurrence: SymbolOccurrence -> SymbolOccurrence seq
  
  member tryParentOf: occurrence: SymbolOccurrence -> SymbolOccurrence option
  
  member tryParentOf: childNode: Fantomas.Core.SyntaxOak.Node -> Fantomas.Core.SyntaxOak.Node option
  
  member tryXmlDocAnchor: occurrence: SymbolOccurrence -> Fantomas.Core.SyntaxOak.Node option
  
  member tryXmlDocCommentableNode: node: Fantomas.Core.SyntaxOak.Node -> Fantomas.Core.SyntaxOak.Node option
  
  member usageOccurrences: usages: FSharp.Compiler.CodeAnalysis.FSharpSymbolUse seq -> SymbolOccurrence seq
  
  member usageOf: node: Fantomas.Core.SyntaxOak.TypeDefnAbbrevNode -> FSharp.Compiler.CodeAnalysis.FSharpSymbolUse
  
  member usageOf: node: Fantomas.Core.SyntaxOak.ModuleAbbrevNode -> FSharp.Compiler.CodeAnalysis.FSharpSymbolUse
  
  member usageOf: node: Fantomas.Core.SyntaxOak.TypeDefnUnionNode -> FSharp.Compiler.CodeAnalysis.FSharpSymbolUse
  
  member usageOf: node: Fantomas.Core.SyntaxOak.TypeDefnRecordNode -> FSharp.Compiler.CodeAnalysis.FSharpSymbolUse
  
  member usageOf: node: Fantomas.Core.SyntaxOak.TypeDefnAugmentationNode -> FSharp.Compiler.CodeAnalysis.FSharpSymbolUse
  
  member usageOf: node: Fantomas.Core.SyntaxOak.NestedModuleNode -> FSharp.Compiler.CodeAnalysis.FSharpSymbolUse
  
  member usageOf: node: Fantomas.Core.SyntaxOak.BindingNode -> FSharp.Compiler.CodeAnalysis.FSharpSymbolUse
  
  member usageOf: node: Fantomas.Core.SyntaxOak.OpenModuleOrNamespaceNode -> FSharp.Compiler.CodeAnalysis.FSharpSymbolUse
  
  member useOfNode: node: Fantomas.Core.SyntaxOak.Node -> FSharp.Compiler.CodeAnalysis.FSharpSymbolUse
  
  member usesInRange: fcsNode: Fantomas.Core.SyntaxOak.Node -> FSharp.Compiler.CodeAnalysis.FSharpSymbolUse seq
  
  member inline usesInRange: oakNode: #Fantomas.Core.SyntaxOak.NodeBase -> FSharp.Compiler.CodeAnalysis.FSharpSymbolUse seq
  
  member definitionOccurrences: SymbolOccurrence seq
  
  member symbolUses: FSharp.Compiler.CodeAnalysis.FSharpSymbolUse seq
  
  member trySignatureText: FSharp.Compiler.Text.ISourceText option
  
  member uncommentedDefinitionOccurrences: SymbolOccurrence seq

val cutoffLine: int

val sourceFilePath: string

val signitureFilePath: string

val compiledFilePath: string

val docsFilePath: string

val thisScript: FSharpScript

type html = FSharp.ViewEngine.Html

val documentHeading: Markdig.Syntax.MarkdownDocument

module Ast =
  
  val MarkdownComment: markdownDocument: Markdig.Syntax.MarkdownDocument -> Fabulous.AST.WidgetBuilder<Fantomas.Core.SyntaxOak.Expr>
  
  val CommandComment: text: string -> Fabulous.AST.WidgetBuilder<Fantomas.Core.SyntaxOak.Expr>
  
  val DefineComment: commandName: string -> Fabulous.AST.WidgetBuilder<Fantomas.Core.SyntaxOak.Expr>
  
  val IncludeComment: occurrence: SymbolOccurrence -> Fabulous.AST.WidgetBuilder<Fantomas.Core.SyntaxOak.Expr>
  
  val IncludeMarkdownComment: occurrence: SymbolOccurrence -> markdownDocument: Markdig.Syntax.MarkdownDocument -> Fabulous.AST.WidgetBuilder<Fantomas.Core.SyntaxOak.Expr> seq

val consolew': SymbolOccurrence

val definitionSnippetAnchors: SymbolOccurrence array

val addDocumentHeading: node: Fantomas.Core.SyntaxOak.Node -> unit

val scriptModule: Fantomas.Core.SyntaxOak.ModuleOrNamespaceNode
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member childTypeNames: string array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member AsSelfIdentifierNodes: Fantomas.Core.SyntaxOak.AsSelfIdentifierNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member AttributeListNodes: Fantomas.Core.SyntaxOak.AttributeListNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member AttributeNodes: Fantomas.Core.SyntaxOak.AttributeNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member BindingListNodes: Fantomas.Core.SyntaxOak.BindingListNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member BindingNodes: Fantomas.Core.SyntaxOak.BindingNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member BindingReturnInfoNodes: Fantomas.Core.SyntaxOak.BindingReturnInfoNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ConstantMeasureNodes: Fantomas.Core.SyntaxOak.ConstantMeasureNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member EnumCaseNodes: Fantomas.Core.SyntaxOak.EnumCaseNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExceptionDefnNodes: Fantomas.Core.SyntaxOak.ExceptionDefnNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprAnonStructRecordNodes: Fantomas.Core.SyntaxOak.ExprAnonStructRecordNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprAppNodes: Fantomas.Core.SyntaxOak.ExprAppNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprAppSingleParenArgNodes: Fantomas.Core.SyntaxOak.ExprAppSingleParenArgNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprAppWithLambdaNodes: Fantomas.Core.SyntaxOak.ExprAppWithLambdaNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprArrayOrListNodes: Fantomas.Core.SyntaxOak.ExprArrayOrListNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprBeginEndNodes: Fantomas.Core.SyntaxOak.ExprBeginEndNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprCompExprBodyNodes: Fantomas.Core.SyntaxOak.ExprCompExprBodyNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprComputationNodes: Fantomas.Core.SyntaxOak.ExprComputationNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprConstantNodes: Fantomas.Core.SyntaxOak.ExprConstantNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprDotIndexedSetNodes: Fantomas.Core.SyntaxOak.ExprDotIndexedSetNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprDotNamedIndexedPropertySetNodes: Fantomas.Core.SyntaxOak.ExprDotNamedIndexedPropertySetNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprDynamicChainItemNodes: Fantomas.Core.SyntaxOak.ExprDynamicChainItemNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprDynamicChainNodes: Fantomas.Core.SyntaxOak.ExprDynamicChainNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprDynamicNodes: Fantomas.Core.SyntaxOak.ExprDynamicNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprForEachNodes: Fantomas.Core.SyntaxOak.ExprForEachNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprForNodes: Fantomas.Core.SyntaxOak.ExprForNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprIfThenElifNodes: Fantomas.Core.SyntaxOak.ExprIfThenElifNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprIfThenElseNodes: Fantomas.Core.SyntaxOak.ExprIfThenElseNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprIfThenNodes: Fantomas.Core.SyntaxOak.ExprIfThenNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprIndexFromEndNodes: Fantomas.Core.SyntaxOak.ExprIndexFromEndNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprIndexRangeNodes: Fantomas.Core.SyntaxOak.ExprIndexRangeNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprIndexWithoutDotNodes: Fantomas.Core.SyntaxOak.ExprIndexWithoutDotNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprInfixAppNodes: Fantomas.Core.SyntaxOak.ExprInfixAppNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprInheritRecordNodes: Fantomas.Core.SyntaxOak.ExprInheritRecordNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprInterpolatedStringExprNodes: Fantomas.Core.SyntaxOak.ExprInterpolatedStringExprNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprJoinInNodes: Fantomas.Core.SyntaxOak.ExprJoinInNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprLambdaNodes: Fantomas.Core.SyntaxOak.ExprLambdaNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprLazyNodes: Fantomas.Core.SyntaxOak.ExprLazyNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprLibraryOnlyStaticOptimizationNodes: Fantomas.Core.SyntaxOak.ExprLibraryOnlyStaticOptimizationNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprLongIdentSetNodes: Fantomas.Core.SyntaxOak.ExprLongIdentSetNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprMatchLambdaNodes: Fantomas.Core.SyntaxOak.ExprMatchLambdaNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprMatchNodes: Fantomas.Core.SyntaxOak.ExprMatchNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprNamedComputationNodes: Fantomas.Core.SyntaxOak.ExprNamedComputationNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprNamedIndexedPropertySetNodes: Fantomas.Core.SyntaxOak.ExprNamedIndexedPropertySetNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprNewNodes: Fantomas.Core.SyntaxOak.ExprNewNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprObjExprNodes: Fantomas.Core.SyntaxOak.ExprObjExprNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprOptVarNodes: Fantomas.Core.SyntaxOak.ExprOptVarNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprParenFunctionNameWithStarNodes: Fantomas.Core.SyntaxOak.ExprParenFunctionNameWithStarNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprParenLambdaNodes: Fantomas.Core.SyntaxOak.ExprParenLambdaNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprParenNodes: Fantomas.Core.SyntaxOak.ExprParenNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprPrefixAppNodes: Fantomas.Core.SyntaxOak.ExprPrefixAppNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprQuoteNodes: Fantomas.Core.SyntaxOak.ExprQuoteNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprRecordNodes: Fantomas.Core.SyntaxOak.ExprRecordNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprSameInfixAppsNodes: Fantomas.Core.SyntaxOak.ExprSameInfixAppsNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprSetNodes: Fantomas.Core.SyntaxOak.ExprSetNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprSingleNodes: Fantomas.Core.SyntaxOak.ExprSingleNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprSpreadNodes: Fantomas.Core.SyntaxOak.ExprSpreadNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprStructTupleNodes: Fantomas.Core.SyntaxOak.ExprStructTupleNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprTraitCallNodes: Fantomas.Core.SyntaxOak.ExprTraitCallNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprTripleNumberIndexRangeNodes: Fantomas.Core.SyntaxOak.ExprTripleNumberIndexRangeNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprTryFinallyNodes: Fantomas.Core.SyntaxOak.ExprTryFinallyNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprTryWithNodes: Fantomas.Core.SyntaxOak.ExprTryWithNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprTryWithSingleClauseNodes: Fantomas.Core.SyntaxOak.ExprTryWithSingleClauseNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprTupleNodes: Fantomas.Core.SyntaxOak.ExprTupleNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprTypeAppNodes: Fantomas.Core.SyntaxOak.ExprTypeAppNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprTypedNodes: Fantomas.Core.SyntaxOak.ExprTypedNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExprWhileNodes: Fantomas.Core.SyntaxOak.ExprWhileNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExternBindingNodes: Fantomas.Core.SyntaxOak.ExternBindingNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ExternBindingPatternNodes: Fantomas.Core.SyntaxOak.ExternBindingPatternNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member FieldNodes: Fantomas.Core.SyntaxOak.FieldNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member FillExprNodes: Fantomas.Core.SyntaxOak.FillExprNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member HashDirectiveListNodes: Fantomas.Core.SyntaxOak.HashDirectiveListNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member IdentListNodes: Fantomas.Core.SyntaxOak.IdentListNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ImplicitConstructorNodes: Fantomas.Core.SyntaxOak.ImplicitConstructorNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member InheritConstructorOtherNodes: Fantomas.Core.SyntaxOak.InheritConstructorOtherNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member InheritConstructorParenNodes: Fantomas.Core.SyntaxOak.InheritConstructorParenNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member InheritConstructorTypeOnlyNodes: Fantomas.Core.SyntaxOak.InheritConstructorTypeOnlyNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member InheritConstructorUnitNodes: Fantomas.Core.SyntaxOak.InheritConstructorUnitNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member InterfaceImplNodes: Fantomas.Core.SyntaxOak.InterfaceImplNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member MatchClauseNodes: Fantomas.Core.SyntaxOak.MatchClauseNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member MeasureDivideNodes: Fantomas.Core.SyntaxOak.MeasureDivideNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member MeasureOperatorNodes: Fantomas.Core.SyntaxOak.MeasureOperatorNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member MeasureParenNodes: Fantomas.Core.SyntaxOak.MeasureParenNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member MeasurePowerNodes: Fantomas.Core.SyntaxOak.MeasurePowerNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member MeasureSequenceNodes: Fantomas.Core.SyntaxOak.MeasureSequenceNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member MemberDefnAbstractSlotNodes: Fantomas.Core.SyntaxOak.MemberDefnAbstractSlotNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member MemberDefnAutoPropertyNodes: Fantomas.Core.SyntaxOak.MemberDefnAutoPropertyNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member MemberDefnExplicitCtorNodes: Fantomas.Core.SyntaxOak.MemberDefnExplicitCtorNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member MemberDefnInheritNodes: Fantomas.Core.SyntaxOak.MemberDefnInheritNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member MemberDefnInterfaceNodes: Fantomas.Core.SyntaxOak.MemberDefnInterfaceNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member MemberDefnPropertyGetSetNodes: Fantomas.Core.SyntaxOak.MemberDefnPropertyGetSetNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member MemberDefnSigMemberNodes: Fantomas.Core.SyntaxOak.MemberDefnSigMemberNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ModuleAbbrevNodes: Fantomas.Core.SyntaxOak.ModuleAbbrevNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ModuleDeclAttributesNodes: Fantomas.Core.SyntaxOak.ModuleDeclAttributesNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ModuleOrNamespaceHeaderNodes: Fantomas.Core.SyntaxOak.ModuleOrNamespaceHeaderNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ModuleOrNamespaceNodes: Fantomas.Core.SyntaxOak.ModuleOrNamespaceNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member MultipleAttributeListNodes: Fantomas.Core.SyntaxOak.MultipleAttributeListNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member MultipleTextsNodes: Fantomas.Core.SyntaxOak.MultipleTextsNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member NamePatPairNodes: Fantomas.Core.SyntaxOak.NamePatPairNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member NegateRationalNodes: Fantomas.Core.SyntaxOak.NegateRationalNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member NestedModuleNodes: Fantomas.Core.SyntaxOak.NestedModuleNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member OpenListNodes: Fantomas.Core.SyntaxOak.OpenListNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member OpenModuleOrNamespaceNodes: Fantomas.Core.SyntaxOak.OpenModuleOrNamespaceNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member OpenTargetNodes: Fantomas.Core.SyntaxOak.OpenTargetNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ParsedHashDirectiveNodes: Fantomas.Core.SyntaxOak.ParsedHashDirectiveNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member PatAndsNodes: Fantomas.Core.SyntaxOak.PatAndsNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member PatArrayOrListNodes: Fantomas.Core.SyntaxOak.PatArrayOrListNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member PatIsInstNodes: Fantomas.Core.SyntaxOak.PatIsInstNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member PatLongIdentNodes: Fantomas.Core.SyntaxOak.PatLongIdentNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member PatNamePatPairsNodes: Fantomas.Core.SyntaxOak.PatNamePatPairsNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member PatNamedNodes: Fantomas.Core.SyntaxOak.PatNamedNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member PatNamedParenStarIdentNodes: Fantomas.Core.SyntaxOak.PatNamedParenStarIdentNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member PatParameterNodes: Fantomas.Core.SyntaxOak.PatParameterNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member PatParenNodes: Fantomas.Core.SyntaxOak.PatParenNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member PatRecordNodes: Fantomas.Core.SyntaxOak.PatRecordNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member PatStructTupleNodes: Fantomas.Core.SyntaxOak.PatStructTupleNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member PatTupleNodes: Fantomas.Core.SyntaxOak.PatTupleNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member PropertyGetSetBindingNodes: Fantomas.Core.SyntaxOak.PropertyGetSetBindingNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member RationalNodes: Fantomas.Core.SyntaxOak.RationalNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member RecordFieldNodes: Fantomas.Core.SyntaxOak.RecordFieldNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member SingleTextNodes: Fantomas.Core.SyntaxOak.SingleTextNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member StaticOptimizationConstraintWhenTyparTyconEqualsTyconNodes: Fantomas.Core.SyntaxOak.StaticOptimizationConstraintWhenTyparTyconEqualsTyconNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member StringNodes: Fantomas.Core.SyntaxOak.StringNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TyparDeclNodes: Fantomas.Core.SyntaxOak.TyparDeclNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TyparDeclsPostfixListNodes: Fantomas.Core.SyntaxOak.TyparDeclsPostfixListNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TyparDeclsPrefixListNodes: Fantomas.Core.SyntaxOak.TyparDeclsPrefixListNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeAnonRecordNodes: Fantomas.Core.SyntaxOak.TypeAnonRecordNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeAppPostFixNodes: Fantomas.Core.SyntaxOak.TypeAppPostFixNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeAppPrefixNodes: Fantomas.Core.SyntaxOak.TypeAppPrefixNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeArrayNodes: Fantomas.Core.SyntaxOak.TypeArrayNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeConstraintDefaultsToTypeNodes: Fantomas.Core.SyntaxOak.TypeConstraintDefaultsToTypeNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeConstraintEnumOrDelegateNodes: Fantomas.Core.SyntaxOak.TypeConstraintEnumOrDelegateNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeConstraintSingleNodes: Fantomas.Core.SyntaxOak.TypeConstraintSingleNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeConstraintSubtypeOfTypeNodes: Fantomas.Core.SyntaxOak.TypeConstraintSubtypeOfTypeNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeConstraintSupportsMemberNodes: Fantomas.Core.SyntaxOak.TypeConstraintSupportsMemberNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeDefnAbbrevNodes: Fantomas.Core.SyntaxOak.TypeDefnAbbrevNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeDefnAugmentationNodes: Fantomas.Core.SyntaxOak.TypeDefnAugmentationNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeDefnDelegateNodes: Fantomas.Core.SyntaxOak.TypeDefnDelegateNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeDefnEnumNodes: Fantomas.Core.SyntaxOak.TypeDefnEnumNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeDefnExplicitBodyNodes: Fantomas.Core.SyntaxOak.TypeDefnExplicitBodyNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeDefnExplicitNodes: Fantomas.Core.SyntaxOak.TypeDefnExplicitNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeDefnRecordNodes: Fantomas.Core.SyntaxOak.TypeDefnRecordNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeDefnRegularNodes: Fantomas.Core.SyntaxOak.TypeDefnRegularNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeDefnUnionNodes: Fantomas.Core.SyntaxOak.TypeDefnUnionNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeFunsNodes: Fantomas.Core.SyntaxOak.TypeFunsNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeHashConstraintNodes: Fantomas.Core.SyntaxOak.TypeHashConstraintNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeIntersectionNodes: Fantomas.Core.SyntaxOak.TypeIntersectionNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeLongIdentAppNodes: Fantomas.Core.SyntaxOak.TypeLongIdentAppNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeMeasurePowerNodes: Fantomas.Core.SyntaxOak.TypeMeasurePowerNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeNameNodes: Fantomas.Core.SyntaxOak.TypeNameNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeOrNodes: Fantomas.Core.SyntaxOak.TypeOrNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeParenNodes: Fantomas.Core.SyntaxOak.TypeParenNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeSignatureParameterNodes: Fantomas.Core.SyntaxOak.TypeSignatureParameterNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeSpreadNodes: Fantomas.Core.SyntaxOak.TypeSpreadNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeStaticConstantExprNodes: Fantomas.Core.SyntaxOak.TypeStaticConstantExprNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeStaticConstantNamedNodes: Fantomas.Core.SyntaxOak.TypeStaticConstantNamedNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeStructTupleNodes: Fantomas.Core.SyntaxOak.TypeStructTupleNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeTupleNodes: Fantomas.Core.SyntaxOak.TypeTupleNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member TypeWithGlobalConstraintsNodes: Fantomas.Core.SyntaxOak.TypeWithGlobalConstraintsNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member UnionCaseNodes: Fantomas.Core.SyntaxOak.UnionCaseNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member UnitNodes: Fantomas.Core.SyntaxOak.UnitNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member UnitOfMeasureNodes: Fantomas.Core.SyntaxOak.UnitOfMeasureNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member ValNodes: Fantomas.Core.SyntaxOak.ValNode array
type Fantomas.Core.SyntaxOak.NodeBase with
  
  member XmlDocNodes: Fantomas.Core.SyntaxOak.XmlDocNode array
type Fantomas.Core.SyntaxOak.Oak with
  
  member scriptModule: Fantomas.Core.SyntaxOak.ModuleOrNamespaceNode

val sourceDeclarations: Fantomas.Core.SyntaxOak.ModuleDecl list

val docsOak: Fantomas.Core.SyntaxOak.Oak

val compiledDeclarations: Fantomas.Core.SyntaxOak.ModuleDecl list

val compiledOak: Fantomas.Core.SyntaxOak.Oak

val compiledModule: Fantomas.Core.SyntaxOak.ModuleOrNamespaceNode