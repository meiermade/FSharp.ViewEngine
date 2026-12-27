namespace Example.UI.Views

open System
open FSharp.ViewEngine
open Example.Components
open Example.UI.Views
open type Html
open type Svg
open type Datastar
open Model
open ViewData
open Controls
open Overlay

module internal AccountEditor =
    let private accountForm (query: Query) existing =
        let account = query.records.accounts |> List.tryFind (fun row -> Some row.id = existing)
        let excluded = account |> Option.map (subtree query.records) |> Option.defaultValue []
        let parents = query.records.accounts |> List.filter (fun row -> not (List.contains row excluded))

        let page =
            existing
            |> Option.map ApplicationPage.EditAccount
            |> Option.defaultValue ApplicationPage.CreateAccount

        let invalid = query.state = "invalid"
        let duplicate = query.state = "duplicate-name"

        let seededName =
            if duplicate then
                query.records.accounts |> List.find (fun item -> Some item.id <> existing) |> _.name
            elif invalid then
                ""
            else
                account |> Option.map _.name |> Option.defaultValue ""

        let draft =
            match query.editorDraft with
            | Some(EditorDraft.Account draft) -> Some draft
            | _ -> None

        let enteredName = draft |> Option.map _.name |> Option.defaultValue seededName
        let nameId = elementId query "template-account-name"

        let nameError =
            if duplicate then
                Some($"An account named “{enteredName.Trim()}” already exists.")
            elif invalid then
                Some "Enter a name between 1 and 80 characters."
            else
                None

        let name =
            fveField {
                fveLabel {
                    _for nameId
                    "Name"
                }

                fveInput {
                    _id nameId
                    _name "name"
                    _value enteredName
                    _required true
                    _maxlength "80"
                    _autofocus (invalid || duplicate)
                    _ariaInvalid nameError.IsSome

                    if nameError.IsSome then
                        _ariaDescribedby (nameId + "-validation")
                }

                match nameError with
                | Some message ->
                    fveFieldError {
                        _id (nameId + "-validation")
                        message
                    }
                | None -> ()
            }

        let invalidParent = query.state = "invalid-parent"

        let parentId =
            draft
            |> Option.map _.parentId
            |> Option.defaultWith (fun () ->
                if invalidParent then ""
                else
                    parents |> List.tryFind (fun row -> string row.id = query.parent)
                    |> Option.map _.id
                    |> Option.orElseWith (fun () -> account |> Option.bind _.parentId)
                    |> Option.defaultWith (fun () -> parents |> List.find isRoot |> _.id)
                    |> string)

        let parentField = elementId query "template-editor-parentId"

        form {
            _id (elementId query "template-account-form")
            _dataIndicator ("_example_account_pending", ["root"])
            _dataOn ("submit", query.submitAction "_example_account_pending")
            _method "post"
            _action (collectionHref query page)
            _ariaLabel (if existing.IsSome then "Edit account" else "Create account")
            _class "grid gap-5"
            editorContextFields query
            name

            fveField {
                fveLabel { _for parentField; "Parent account" }
                fveSelect {
                    _id parentField
                    _name "parentId"
                    _searchable true
                    _value parentId
                    _ariaInvalid invalidParent
                    if invalidParent then _ariaDescribedby (parentField + "-validation")
                    accountOptions parents parentId
                }
                if invalidParent then
                    fveFieldError {
                        _id (parentField + "-validation")
                        "Choose an available parent outside this account’s branch."
                    }
            }
        }

    let private accountFormActions query existing =
        let page =
            existing
            |> Option.map ApplicationPage.EditAccount
            |> Option.defaultValue ApplicationPage.CreateAccount

        fragment {
            cancelLink query page (elementId query "template-account-editor-cancel")

            formSubmit
                Color.Primary
                [ _dataAttr ("disabled", "$_example_account_pending")
                  _dataAttr ("aria-busy", "$_example_account_pending ? 'true' : null")
                  _form (elementId query "template-account-form") ]
                (if existing.IsSome then "Update" else "Create")
        }

    let accountEditor (query: Query) (existing: int option) =
        editorDrawer
            query
            "template-account-editor"
            (if existing.IsSome then "Edit account" else "Create account")
            "template-account-name"
            (accountForm query existing)
            (accountFormActions query existing)
