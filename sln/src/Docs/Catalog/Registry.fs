namespace Docs.Pages

open Docs.Common

module Registry =
    let changelogUrl = "https://github.com/meiermade/FSharp.ViewEngine/blob/main/CHANGELOG.md"
    let packagesUrl = "https://www.nuget.org/packages?q=FSharp.ViewEngine"
    let projectLinks = [ "changelog", "Changelog", changelogUrl; "packages", "Packages", packagesUrl ]

    let private directory path label summary pages =
        let landing =
            { id = path + "-overview"
              path = "/" + path
              aliases = []
              navLabel = "Overview"
              category = label
              title = label
              browserTitle = label + " · FSharp.ViewEngine"
              nodes = [ Paragraph [ Text summary ] ] }
        { label = label; pages = landing :: pages; sections = [] }

    let navigation =
        [ directory "getting-started" "Getting started"
              "Start with a short example, install the library and build your first view."
              [ Home.page; Installation.page; CoreGuides.firstView ]
          directory "core-concepts" "Core concepts"
              "Learn how F# values, functions and control flow fit together in an HTML view."
              [ CoreGuides.elementsAndAttributes; CoreGuides.composition; CoreGuides.rendering; CoreGuides.encoding; CoreGuides.accessibility; Custom.page ]
          directory "integrations" "Integrations"
              "Add graphics and interactivity to your F# views with these integrations."
              [ Svg.page; Datastar.page; DatastarPro.page; Htmx.page; Alpine.page; TailwindElements.page ]
          { label = "Components"
            pages = [ Docs.Catalog.ComponentRegistry.overviewRegistration; Docs.ComponentPages.Installation.View.installationRegistration ]
            sections = Catalog.navigation }
          directory "guides" "Guides"
              "Use FSharp.ViewEngine in scripts and web apps, customize components or build a presentation."
              [ Scripting.page; Usage.page; Docs.Guides.ComponentPages.interactionRegistration; Docs.Guides.ComponentPages.themingRegistration; Presentations.page ]
          directory "project" "Project"
              "Explore benchmarks, review recent changes and find published packages."
              [ Benchmarks.page ]
          { label = "Examples"; pages = [ Examples.registration ]; sections = [] } ]

    let rec private sectionPages section =
        section.pages @ (section.sections |> List.collect sectionPages)

    let all = navigation |> List.collect sectionPages

    let aliases =
        all
        |> List.collect (fun page -> page.aliases |> List.map (fun alias -> alias, page.path))
