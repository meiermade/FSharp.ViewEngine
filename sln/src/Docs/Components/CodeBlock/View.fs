namespace Docs.ComponentPages.CodeBlock

open Docs.Common
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open FSharp.ViewEngine.Components.Templates
open type Html

open Docs.Common.BlockExamples

module View =
    let plainCodeBlock =
        fveCodeBlock {
            _language "text"
            "Build succeeded.\n0 warnings\n0 errors"
        }

    let syntaxExamples =
        div {
            _class "grid min-w-0 gap-3"
            for label, language, source in
                [ "F#", "fsharp", "let total = 42"
                  "Python", "python", "def total():\n    return 42"
                  "TypeScript", "typescript", "const total = 42"
                  "Bash", "bash", "if [ -f data ]; then\n  wc -l data\nfi"
                  "SQL", "sql", "SELECT 42 AS total;" ] do
                div {
                    _class "grid min-w-0 gap-2"
                    p { _class "text-sm font-medium"; label }
                    fveCodeBlock { _language language; source }
                }
        }

    let downloadableCodeBlock =
        fveCodeBlock {
            _fileName "src/Balance.fsx"
            _language "fsharp"
            _lineNumbers true
            _highlightLines [ 3; 4 ]
            _download true
            """let balances = [125.50M; 84.25M]

let total = balances |> List.sum
printfn "Total: %M" total"""
        }

    let highlightedCodeBlock =
        fveCodeBlock {
            _language "fsharp"
            _highlightLines [ 2 ]
            """let balances = [125.50M; 84.25M]
let total = balances |> List.sum
printfn "Total: %M" total"""
        }

    let codeBlockRegistration = registration "code-block" "Code block"

    let examples () =
            [ sample "plainCodeBlock" "Without highlighting" plainCodeBlock
              sample "syntaxExamples" "Syntax highlighting" syntaxExamples
              sample "downloadableCodeBlock" "File download" downloadableCodeBlock
              sample "highlightedCodeBlock" "Highlighted lines" highlightedCodeBlock ]

    let private codeBlockPage (registration: DocPage) =
        let items = examples ()

        let guideSection id (title: string) content =
            DocumentationSection.create
                id
                title
                (h2 {
                    _class "m-0 text-xl font-semibold tracking-tight text-[var(--fve-text)]"
                    title
                 }
                 :: content)

        DocumentationPage.create registration.id registration.title
        |> DocumentationPage.withLayout Gallery
        |> DocumentationPage.withRightRail TableOfContents
        |> DocumentationPage.withDescription "Display copyable code with PrismJS syntax highlighting, optional filenames, downloads and line numbers."
        |> Gallery.withLibraryLink "PrismJS" "https://prismjs.com/"
        |> DocumentationPage.withLead
            [ fveExample {
                  _name items.Head.id
                  _label items.Head.title
                  _variant ExampleVariant.Lead
                  _language "fsharp"
                  fveExampleCode { items.Head.source }

                  div {
                      _class "min-w-0 p-6"
                      items.Head.preview
                  }
              } ]
        |> DocumentationPage.withSections
            [ Docs.Common.Gallery.installationSection "code-block"
              guideSection
                  "usage"
                  "Usage"
                  [ fveCodeBlock {
                        _language "fsharp"
                        """fveCodeBlock {
    _language "fsharp"
    "let total = 125.50M + 84.25M"
}"""
                    }
                    p { "Set "; Html.code { "_language" }; " for syntax highlighting or use "; Html.code { "text" }; " for plain output." } ]
              guideSection
                  "file-and-lines"
                  "Files and line annotations"
                  [ p {
                        "Set "; Html.code { "_fileName" }; " to show a path and "; Html.code { "_download true" }; " to let readers save the source."
                    }
                    p {
                        "Set "; Html.code { "_lineNumbers true" }; " to show line numbers. "; Html.code { "_highlightLines" }; " counts from 1, even when numbers are hidden."
                    } ]
              for item in items.Tail do
                  DocumentationSection.create
                      item.id
                      item.title
                      [ fveExample {
                            _name item.id
                            _label item.title
                            _variant ExampleVariant.Gallery
                            _language "fsharp"
                            fveExampleCode { item.source }

                            div {
                                _class "min-w-0 p-6"
                                item.preview
                            }
                        } ]
              guideSection
                  "api-reference"
                  "API reference"
                  [ fveFSharpApiReference { yield! (FSharpApiReference.forCategory "code-block" (typeof<Size>)) } ] ]

    let page = codeBlockPage codeBlockRegistration
