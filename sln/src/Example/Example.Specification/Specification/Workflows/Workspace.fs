namespace Example.Specification.SpecificationPages

open System
open FSharp.ViewEngine
open Example.Components
open Example.UI.Views
open Example.Specification.Web
open type Html
open Model
open Workflow

module internal Workspace =
    let workflow: Workflow =
        { key = "workspace"
          label = "Select workspace"
          description = "Choose an organization, workspace and ledger in the sidebar."
          states =
            [ state "default" "Current workspace" ApplicationPage.Home []
              state "sandbox" "Testing" ApplicationPage.Home [ "workspace", "testing" ]
              state
                  "ledger"
                  "Kella ledger"
                  ApplicationPage.Home
                  [ "organization", "meier-family"; "ledger", "kella" ]
              state
                  "organization"
                  "Aplazo"
                  ApplicationPage.Home
                  [ "organization", "aplazo"; "ledger", "operating-company" ] ]
          sequence =
            "sequenceDiagram\n  actor Operator\n  participant Browser\n  participant Server as Example.Application\n  participant Domain as Example.Domain\n  Operator->>Browser: Choose ledger, organization or workspace\n  Browser->>Server: GET /examples/application?organization=meier-family&workspace=testing&ledger=kella\n  Server->>Domain: Resolve available workspace context\n  Domain-->>Server: Organization, workspace and matching ledger\n  Server-->>Browser: 200 HTML — current workspace and sandbox notice"
          requirements = [] }
