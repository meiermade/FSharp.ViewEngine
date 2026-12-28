namespace Docs.Pages

open System
open Docs.Common
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open FSharp.ViewEngine.Components.Templates
open type Html

module Examples =
    [<RequireQualifiedAccess>]
    type Template =
        | Ecommerce
        | Marketing
        | Presentation
        | Application
        | Specification
        | Documentation

    type ExampleTemplate =
        { template: Template
          name: string
          path: string
          description: string
          screenshot: string
          darkScreenshot: string }

    let templates =
        [ { template = Template.Marketing
            name = "Marketing"
            path = "/examples/marketing"
            description = "A product site with responsive navigation, product visuals, hosting options, pricing, and FAQs."
            screenshot = "/images/examples/marketing.png"
            darkScreenshot = "/images/examples/marketing-dark.png" }
          { template = Template.Presentation
            name = "Presentation"
            path = "/examples/presentation"
            description = "A five-slide product overview with an expandable viewer, standalone F# authoring, and PDF export."
            screenshot = "/images/examples/presentation.png"
            darkScreenshot = "/images/examples/presentation-dark.png" }
          { template = Template.Specification
            name = "Specification"
            path = "/examples/specification"
            description =
              "The Docs-shaped Spec shell: readable articles, contents rails, wide workflow fixtures, App mode, sequence diagrams, and rules."
            screenshot = "/images/examples/specification.png"
            darkScreenshot = "/images/examples/specification-dark.png" }
          { template = Template.Application
            name = "Application"
            path = "/examples/application"
            description =
              "A financial application with Home, Accounts, Transactions, workspace selection, Settings, and Profile."
            screenshot = "/images/examples/application.png"
            darkScreenshot = "/images/examples/application-dark.png" }
          { template = Template.Documentation
            name = "Documentation"
            path = "/examples/documentation"
            description =
              "Resource overviews and endpoint references, with parameters beside copyable cURL requests and JSON responses."
            screenshot = "/images/examples/documentation.png"
            darkScreenshot = "/images/examples/documentation-dark.png" }
          { template = Template.Ecommerce
            name = "Ecommerce"
            path = "/examples/ecommerce"
            description = "An example storefront with apparel, riding gear, a shopping cart, demo checkout, and order history."
            screenshot = "/images/examples/ecommerce.png"
            darkScreenshot = "/images/examples/ecommerce-dark.png" } ]

    let registration: DocPage =
        { id = "examples-gallery"
          path = "/examples"
          aliases = []
          navLabel = "Examples"
          category = "Examples"
          title = "Examples"
          browserTitle = "Examples · FSharp.ViewEngine"
          nodes = [] }

    let gallery =
        DocumentationPage.create registration.id registration.title
        |> DocumentationPage.withDescription
            "Explore a motocross storefront and a financial application with its marketing site, presentation, specification, and API docs. Copy the source and adapt it to your project."
        |> DocumentationPage.withRightRail NoRail
        |> DocumentationPage.withSections
            [ DocumentationSection.create
                  "templates"
                  "Templates"
                  [ div {
                        _class "grid min-w-0 gap-8 md:grid-cols-2"

                        for template in templates do
                            fveLink {
                                _variant LinkVariant.Plain
                                _href template.path
                                _target "_blank"
                                _rel "noopener"
                                _ariaLabel (template.name + " example (opens in a new tab)")
                                _attr ("data-example-template", template.name)

                                _class
                                    "group grid min-w-0 content-start gap-4 rounded-xl focus-visible:outline-[var(--fve-brand-ring)]"

                                for source, visibility in
                                    [ template.screenshot, "dark:hidden"
                                      template.darkScreenshot, "hidden dark:block" ] do
                                    img {
                                        _src source
                                        _alt (template.name + " template preview")
                                        _width "1200"
                                        _height "800"
                                        _class ("aspect-[3/2] w-full rounded-xl border border-[var(--fve-border)] object-cover object-top transition-shadow group-hover:shadow-lg " + visibility)
                                    }

                                div {
                                    _class "grid gap-2"

                                    h2 {
                                        _class "text-lg font-semibold text-[var(--fve-text)]"
                                        template.name
                                    }

                                    p {
                                        _class "text-sm leading-relaxed text-[var(--fve-muted-text)]"
                                        template.description
                                    }

                                    span {
                                        _class "text-sm font-semibold text-[var(--fve-brand-text)]"
                                        "Open example →"
                                    }
                                }
                            }
                    } ] ]

    let templateForPath (path: string) =
        templates
        |> List.tryFind (fun item -> path = item.path || path.StartsWith(item.path + "/", StringComparison.Ordinal))
