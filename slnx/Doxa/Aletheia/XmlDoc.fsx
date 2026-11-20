#time on
fsi.PrintLength <- 10
fsi.PrintSize <- 1000
fsi.ShowDeclarationValues <- true

// For more information see https://aka.ms/fsharp-console-apps


open System
open System.Xml

#r "nuget: TextCopy"
#r "nuget: LitXml"

open LitXml

/// <summary>
///     <para>The compiler verifies the syntax of the elements followed by a single * in the following list.</para>
///     <para>Visual Studio provides IntelliSense for the tags verified by the compiler and all tags followed by ** in the following list.</para>
///     <para>In addition to the tags listed here, the compiler and Visual Studio validate the<c>&lt;b&gt;, &lt;i&gt;, &lt;u&gt;, &lt;br/&gt;, and &lt;a&gt;</c> tags.</para>
///     <para>The compiler also validates<c>&lt;tt&gt;</c>, which is deprecated HTML.</para>
///     <seealso href="https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/xmldoc/recommended-tags">recommended-tags</seealso>
/// </summary>
module xmldoc =
    let _name (name: string) = attr "name" name
    let _type (typeName: string) = attr "type" typeName
    let _href (httpReference: string) = attr "href" httpReference

    let _cref (fullyQualifiedXmlDocIdentifier: string) =
        attr "cref" fullyQualifiedXmlDocIdentifier

    let _file (filePath: string) = attr "file" filePath
    let _path (xpathExpression: string) = attr "path" xpathExpression
    let _langword (keyword: string) = attr "langword" keyword
    let _index (index: int) = attr "index" (string index)
    let tt = elem "tt"

    // General Tags used for multiple elements - These tags are the minimum set for any API.

    /// <summary>: The value of this element is displayed in IntelliSense in Visual Studio.
    let summary = elem "summary"
    /// <remarks> **
    let remarks = elem "remarks"

    // Tags used for members - These tags are used when documenting methods and properties.

    /// <returns>: The value of this element is displayed in IntelliSense in Visual Studio.
    let returns = elem "returns"
    /// <param> *: The value of this element is displayed in IntelliSense in Visual Studio.
    let param = elem "param"
    /// <paramref>
    let paramref = elem "paramref"
    /// <exception> *
    let exception' = elem "exception"
    /// <value>: The value of this element is displayed in IntelliSense in Visual Studio.
    let value = elem "value"

    // Format documentation output - These tags provide formatting directions for tools that generate documentation.

    /// <para>
    let para = elem "para"
    /// <list>
    let list' = elem "list"
    let listheader = elem "listheader"
    let item = elem "item"
    let description = elem "description"
    let term = elem "term"

    /// <c>
    let c = elem "c"
    /// <code>
    let code = elem "code"
    /// <example> **
    let example = elem "example"
    /// <b>
    let b = elem "b"
    /// <i>
    let i = elem "i"
    /// <u>
    let u = elem "u"
    /// <br/>
    let br = elem "br"
    /// <a>
    let a = elem "a"

    // Reuse documentation text - These tags provide tools that make it easier to reuse XML comments.

    /// <inheritdoc> **
    let inheritdoc = elem "inheritdoc"
    /// <include> *
    let include' = elem "include"

    // Generate links and references - These tags generate links to other documentation.

    /// <see> *
    let see = elem "see"
    /// <seealso> *
    let seealso = elem "seealso"

    // Tags for generic types and methods - Use these tags only on generic types and methods.

    /// <typeparam> *: IntelliSense in Visual Studio shows the value of this element.
    let typeparam = elem "typeparam"
    /// <typeparamref>
    let typeparamref = elem "typeparamref"
    // Additional .NET documentation elements
    let permission = elem "permission"
    let safety = elem "safety"

    // FSharp.Formatting extensions
    let namespacedoc = elem "namespacedoc"
    let exclude = elem "exclude"
    let category = elem "category"

type String with
    static member Clipboard = new TextCopy.Clipboard()

type TextCopy.Clipboard with
    member this.clip(text: string) = this.SetText text

    member this.clip(lines: #seq<string>) =
        lines |> String.concat "\n" |> this.SetText

    member this.clip(documentation: XmlPart) =
        let settings = XmlWriterSettings()
        settings.OmitXmlDeclaration <- true
        settings.ConformanceLevel <- ConformanceLevel.Fragment
        settings.Indent <- true
        settings.IndentChars <- "    "

        documentation
        |> ElementBuilder.writeToStringWith settings
        |> fun xml -> xml.Split([| "\r\n"; "\n" |], StringSplitOptions.None)
        |> Seq.map (fun line -> "/// " + line)
        |> this.clip
(*
xmldoc.summary {
    xmldoc.para { "The compiler verifies the syntax of the elements followed by a single * in the following list." }

    xmldoc.para {
        "Visual Studio provides IntelliSense for the tags verified by the compiler and all tags followed by ** in the following list."
    }

    xmldoc.para {
        "In addition to the tags listed here, the compiler and Visual Studio validate the"
        xmldoc.c { "<b>, <i>, <u>, <br/>, and <a>" }
        " tags."
    }

    xmldoc.para {
        "The compiler also validates"
        xmldoc.c { "<tt>" }
        ", which is deprecated HTML."
    }

    xmldoc.seealso {
        xmldoc._href "https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/xmldoc/recommended-tags"
        "recommended-tags"
    }

}
|> String.Clipboard.clip

*)
