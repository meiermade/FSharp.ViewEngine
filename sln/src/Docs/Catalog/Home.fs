namespace Docs.Pages

open Docs.Common

module Home =
    // docs-example:start transactions
    open System.Globalization
    open FSharp.ViewEngine
    open type Html

    let transactions =
        [ "Sep 18", "Client payment", 3200m
          "Sep 17", "Cloud hosting", -89m
          "Sep 16", "Team lunch", -42m
          "Sep 14", "Design software", -79m ]

    let netChange = transactions |> List.sumBy (fun (_, _, amount) -> amount)

    let money (amount: decimal) =
        amount.ToString("+$#,0.00;−$#,0.00;$0.00", CultureInfo.InvariantCulture)

    let view =
        section {
            _class "mx-auto max-w-lg text-sm tabular-nums"
            h3 { _class "mb-3 text-lg font-semibold"; "Operating checking" }
            dl {
                _class "divide-y divide-gray-200 dark:divide-gray-700"
                for date, description, amount in transactions do
                    div {
                        _class "flex flex-wrap justify-between gap-x-4 py-3"
                        dt {
                            span { _class "mr-3 text-gray-600 dark:text-gray-400"; date + " " }
                            description
                        }
                        dd {
                            if amount > 0m then _class "text-emerald-700 dark:text-emerald-400"
                            money amount
                        }
                    }
                div {
                    _class "flex flex-wrap justify-between gap-x-4 pt-3 font-semibold"
                    dt { "Net change" }
                    dd { money netChange }
                }
            }
        }

    let markup = Render.toString view
    // docs-example:end transactions

    let private quickExampleSource =
        SourceRegion.readEmbedded typeof<DocPage>.Assembly "Docs.Pages.Home.fs"
        |> SourceRegion.extract "transactions"

    let page =
        { id = "home"
          path = "/"
          aliases = []
          navLabel = "Introduction"
          category = "Getting started"
          title = "FSharp.ViewEngine"
          browserTitle = "FSharp.ViewEngine Documentation"
          nodes = [
            Paragraph [ Text "A minimal, fast view engine for F#. Inspired by "; Link("Giraffe.ViewEngine", "https://github.com/giraffe-fsharp/Giraffe.ViewEngine"); Text ", "; Link("Feliz.ViewEngine", "https://github.com/dbrattli/Feliz.ViewEngine"); Text ", "; Link("Oxpecker.ViewEngine", "https://github.com/Lanayx/Oxpecker"); Text ", and "; Link("Bolero", "https://github.com/fsbolero/Bolero"); Text "." ]
            Heading { id = "quick-example"; title = "Quick Example"; level = 2 }
            Example("intro-quick-example", "Transactions", "fsharp", quickExampleSource, view)
            Paragraph [ Text "This example uses core F# views and Tailwind CSS. Explore the "; Link("ready-to-use components", "/components"); Text " or see the "; Link("complete example application", "/examples/application"); Text "." ]
            Heading { id = "design"; title = "Design"; level = 2 }
            Paragraph [ Text "FSharp.ViewEngine uses "; Strong [ Text "computation expressions" ]; Text " to build HTML. Mix attributes, text and child elements in a single sequence. Attribute names start with an underscore, like "; InlineContent.Code "_class"; Text " and "; InlineContent.Code "_id"; Text ". Use ordinary F# loops and conditions to decide what to render." ]
            Heading { id = "key-features"; title = "Key Features"; level = 2 }
            UnorderedList [
                [ Strong [ Text "Type-safe HTML and SVG" ]; Text " written in F#" ]
                [ Strong [ Text "Composable views" ]; Text " built from ordinary functions" ]
                [ Strong [ Text "Built-in support for Datastar, HTMX, Alpine.js and Tailwind CSS" ] ]
                [ Strong [ Text "No JavaScript required" ]; Text " to render core HTML views" ]
            ]
            Heading { id = "getting-started"; title = "Getting Started"; level = 2 }
            Paragraph [ Text "Start with the "; Link("Installation", "/installation"); Text " guide, then "; Link("build your first view", "/getting-started/first-view"); Text "." ]
          ] }
