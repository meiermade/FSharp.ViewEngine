namespace Example.Specification.SpecificationPages

open System
open FSharp.ViewEngine
open Example.Components
open Example.UI.Views
open Example.Specification.Web
open type Html
open Model
open Workflow

module internal CreateAccount =
    let workflow: Workflow =
        { key = "accounts/create-account"
          label = "Create account"
          description = "Enter a name and choose a parent. The new account inherits its parent’s type."
          states = editorStates ApplicationPage.CreateAccount
          sequence =
            validateSequence
                "/examples/application/accounts/new"
                "/examples/application/accounts/new"
                "validateAccount (existingAccountId=None)"
          requirements = [] }
