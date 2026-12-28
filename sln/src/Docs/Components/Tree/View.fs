namespace Docs.ComponentPages.Tree

open System
open Giraffe
open Microsoft.Extensions.DependencyInjection
open StarFederation.Datastar
open StarFederation.Datastar.DependencyInjection
open Docs.Common
open Docs.Common.SamplesExamples
open Docs.Common.Gallery
open Docs.Common.Registration
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open type Html
open type Datastar

module View =
    let treeRegistration = registration "components-tree" "/components/tree" "Tree" "Tree"

    let folderToggle =
        [ fveTreeBranchCollapsedIcon { fveIcon { _name IconName.FolderPlus; _variant IconVariant.Mini } }
          fveTreeBranchExpandedIcon { fveIcon { _name IconName.FolderMinus; _variant IconVariant.Mini } } ]

    let newFile (folder:string) =
        fveTreeButtonItem {
            _id ("new-" + folder.Replace('/', '-')); _ariaHaspopup "dialog"; _ariaControls "new-file-dialog"
            _data ("folder", folder)
            _dataOn ("click", """
                const dialog = document.getElementById('new-file-dialog');
                el.focus();
                dialog.querySelector('form').reset();
                dialog.querySelector('[name=folder]').value = el.dataset.folder;
                dialog.querySelector('[role=alert]').textContent = '';
                dialog.showModal()
            """)
            fveTreeItemIcon { fveIcon { _name IconName.Plus; _variant IconVariant.Mini } }
            "New file"
        }

    let fileTree (created:string list) =
        let files folder =
            [ for path in created do
                  if path.Substring(0, path.LastIndexOf('/')) = folder then
                      fveTreeChoiceItem {
                          _value path
                          fveTreeItemIcon { fveIcon { _name IconName.Document; _variant IconVariant.Mini } }
                          path.Substring(folder.Length + 1)
                      }
              newFile folder ]
        div {
            _id "project-file-preview"; _class "w-80 max-w-full"
            for path in created do input { _form "new-file-form"; _type "hidden"; _name "created"; _value path }
            fveTree {
                _id "project-files"; _ariaLabel "Project files"; _searchable true; _value "view"; _dataPreserveAttr "value"
                fveTreeBranch {
                    _expanded true
                    folderToggle
                    fveTreeChoiceItem {
                        _value "src"; "src"
                        fveTreeItemBadge { _class "ms-auto text-xs text-[var(--fve-muted-text)]"; $"{created.Length + 2} files" }
                    }
                    fveTreeBranchContent {
                        fveTreeBranch {
                            _expanded true
                            folderToggle
                            fveTreeChoiceItem { _value "views"; "Views" }
                            fveTreeBranchContent {
                                fveTreeChoiceItem {
                                    _value "view"; "Home.fs"
                                    fveTreeItemIcon { fveIcon { _name IconName.Document; _variant IconVariant.Mini } }
                                    fveTreeItemActions {
                                        fveButton {
                                            _type "button"; _ariaLabel "Copy file path"; _padding Padding.Uniform
                                            _dataOn ("click", "navigator.clipboard.writeText('src/Views/Home.fs')")
                                            fveIcon { _name IconName.Clipboard; _variant IconVariant.Micro }
                                        }
                                    }
                                }
                                files "src/Views"
                            }
                        }
                        fveTreeChoiceItem { _value "main"; "Program.fs"; fveTreeItemIcon { fveIcon { _name IconName.Document; _variant IconVariant.Mini } } }
                        files "src"
                    }
                }
                fveTreeBranch {
                    folderToggle
                    fveTreeChoiceItem { _value "tests"; _disabled true; "tests" }
                    fveTreeBranchContent {
                        fveTreeChoiceItem { _value "tests-home"; "HomeTests.fs"; fveTreeItemIcon { fveIcon { _name IconName.Document; _variant IconVariant.Mini } } }
                    }
                }
            }
        }

    let fileError (message:string) =
        p { _id "file-error"; _role "alert"; _class "text-sm text-[var(--fve-critical-text)] empty:hidden"; message }

    let fileExample =
        fragment {
            fileTree []
            fveDialog {
                _id "new-file-dialog"; _label "New file"
                form {
                    _id "new-file-form"; _method "post"; _action "/components/tree/files"; _class "grid gap-3"
                    _dataOn ("submit", "@post(el.action, {contentType:'form', retry:'never'})")
                    _dataIndicator ("_creating_file", ["root"])
                    fveLabel { _for "file-folder"; "Folder" }
                    fveInput { _id "file-folder"; _name "folder"; _readonly true }
                    fveLabel { _for "file-name"; "File name" }
                    fveInput {
                        _id "file-name"; _name "filename"; _autofocus true; _required true; _maxlength 80
                        _ariaDescribedby "file-error"; _placeholder "Details.fs"
                    }
                    fileError ""
                    div {
                        _class "mt-3 flex justify-end gap-3"
                        fveDialogClose { _ariaControls "new-file-dialog"; "Cancel" }
                        fveButton { _type "submit"; _variant ButtonVariant.Solid; _dataAttr ("disabled", "$_creating_file"); "Create file" }
                    }
                }
            }
        }

    let createFile (values:Microsoft.AspNetCore.Http.IFormCollection) : HttpHandler =
        fun _ context -> task {
            let folder = values["folder"].ToString()
            let name = values["filename"].ToString().Trim()
            let path = folder + "/" + name
            let created = values["created"] |> Seq.toList
            let valid (file:string) = Text.RegularExpressions.Regex.IsMatch(file, @"\Asrc/(Views/)?[^/\\\p{Cc}]{1,80}\z")
            let ds = context.RequestServices.GetRequiredService<IDatastarService>()
            let patch element = ds.PatchElementsAsync(Render.toString element, cancellationToken = context.RequestAborted)
            let error =
                if not (List.contains folder ["src"; "src/Views"]) || not (List.forall valid created) then "Invalid folder."
                elif name = "." || name = ".." || name.Contains('/') || not (valid path) then "Enter a file name without slashes."
                elif List.contains path ("src/Views" :: "src/Program.fs" :: "src/Views/Home.fs" :: created) then "That name already exists in this folder."
                else ""
            if error <> "" then
                do! patch (fileError error)
            else
                do! patch (fileTree (created @ [path]))
                do! ds.ExecuteScriptAsync("document.getElementById('new-file-dialog')?.close()", ExecuteScriptOptions(AutoRemove = true), context.RequestAborted)
            return Some context
        }

    let formControls loaded =
        fveTreeBranchContent {
            _id "tree-form-controls"
            if loaded then
                fveTreeLinkItem { _href "/components/input"; "Input" }
                fveTreeLinkItem { _href "/components/select"; "Select" }
            else fveTreeLabelItem { "Loading controls…" }
        }

    let navigationTree =
        fveTree {
            _class "w-72"; _ariaLabel "Component pages"
            fveTreeBranch {
                _expanded true
                fveTreeLinkItem { _href "/components/side-nav"; "Navigation" }
                fveTreeBranchContent {
                    fveTreeLinkItem { _href "/components/tree"; _ariaCurrent "page"; "Tree" }
                    fveTreeLinkItem { _href "/components/breadcrumbs"; "Breadcrumbs" }
                }
            }
            fveTreeBranch {
                fveTreeLabelItem { "Form controls" }
                _dataOn ("toggle", "if (el.open) @get('/components/tree/controls', {filterSignals:{exclude:/.*/}})")
                formControls false
            }
        }

    let controlsRoute : HttpHandler =
        Giraffe.Core.GET >=> route "/components/tree/controls"
        >=> fun next context -> htmlString (formControls true |> Render.toString) next context

    let examples () =
        [ serverSample "tree-files" "File tree" ["folderToggle";"newFile";"fileTree";"fileError";"fileExample";"createFile"] (connectedCentered fileExample)
          |> note (p { "Select a folder by name or expand it with the folder icon. New file adds a file to the preview without changing your selection." })
          serverSample "tree-navigation" "Navigation and lazy branches" ["formControls";"navigationTree";"controlsRoute"] (connectedCentered navigationTree)
          |> note (p { "Navigation links to a page. Form controls is a static label. Use the arrow beside either label to expand its branch." }) ]
    let treePage = gallery treeRegistration { description = "Browse nested items with independent actions and expandable branches."; usage = []; sections = []; apiCategory = Some "tree" } (examples ())
