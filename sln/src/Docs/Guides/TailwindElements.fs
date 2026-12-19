namespace Docs.Pages

open Docs.Common
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open type Html
open type FSharp.ViewEngine.TailwindElements

module TailwindElements =
    let private previewSurfaceWith height (content: HtmlElement) =
        div {
            _data("example-surface", "true")
            _data("tailwind-elements-preview", "true")
            _class [ "min-h-32 rounded-[0.65rem] bg-(--fve-surface-subtle) p-4 text-(--fve-text) min-[521px]:p-6"; height ]
            content
        }

    let private previewSurface = previewSurfaceWith "min-[521px]:min-h-40"
    let private floatingPreviewSurface = previewSurfaceWith "min-[521px]:min-h-52"

    let private buttonStyle =
        "group inline-flex min-h-10 cursor-pointer items-center justify-center gap-[0.45rem] rounded-lg border px-[0.8rem] py-[0.55rem] \
         border-(--fve-border) bg-(--fve-surface) text-[0.875rem] font-[650] text-(--fve-text) shadow-xs \
         hover:border-(--fve-brand-ring) hover:bg-(--fve-surface-hover) aria-expanded:border-(--fve-brand-ring) aria-expanded:bg-(--fve-surface-hover) \
         focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--fve-brand-ring)"

    let private floatingPanel =
        "rounded-[0.6rem] border border-(--fve-border) bg-(--fve-surface) text-(--fve-text) shadow-[0_12px_30px_rgb(0_0_0/0.18)] \
         [--anchor-gap:0.375rem] transition-[opacity,scale] transition-discrete duration-100 ease-[ease] data-closed:scale-98 data-closed:opacity-0"

    let private optionStyle =
        "flex min-h-9 w-full cursor-pointer items-center rounded-[0.4rem] px-[0.65rem] py-2 text-left text-[0.875rem] text-(--fve-muted-text) \
         hover:bg-(--fve-brand-subtle) hover:text-(--fve-brand-text) focus:bg-(--fve-brand-subtle) focus:text-(--fve-brand-text) focus:outline-none \
         aria-selected:bg-(--fve-brand-subtle) aria-selected:text-(--fve-brand-text)"

    let private option (value: string) (label: string) =
        elOption { _value value; _class optionStyle; label }

    let private chevron =
        fveIcon {
            _name IconName.ChevronDown
            _variant IconVariant.Mini
            _class "size-4 flex-none text-(--fve-muted-text) transition-transform ease-[ease] group-aria-expanded:transform-[rotate(180deg)]"
        }

    let private shortcut (key: string) =
        kbd {
            _class "rounded-[0.3rem] border border-(--fve-border) bg-(--fve-surface-subtle) px-[0.35rem] py-[0.12rem] font-sans text-[0.6875rem] text-(--fve-muted-text)"
            key
        }

    let private command id (label: string) =
        button {
            if id <> "" then _id id
            _type "button"
            _hidden true
            _class [ "flex w-full cursor-pointer items-center justify-between rounded-[0.45rem] px-[0.65rem] py-[0.55rem]"
                     "text-left text-[0.875rem] text-(--fve-muted-text) focus:bg-(--fve-brand-subtle) focus:text-(--fve-brand-text) focus:outline-none"
                     "aria-selected:bg-(--fve-brand-subtle) aria-selected:text-(--fve-brand-text)" ]
            span { label }
            shortcut "↵"
        }

    let private panelCopy (title: string) (description: string) =
        fragment {
            h3 { _class "text-[1rem] font-bold text-(--fve-text)"; title }
            p { _class "mt-[0.4rem] text-sm leading-[1.55] text-(--fve-muted-text)"; description }
        }

    let private componentPreview id =
        match id with
        | "autocomplete" ->
            floatingPreviewSurface (
                elAutocomplete {
                    _class "relative block max-w-md"
                    input {
                        _name "preview-user"
                        _placeholder "Search people…"
                        _class [ "min-h-11 w-full rounded-lg border border-(--fve-border) bg-(--fve-surface) py-[0.65rem] pr-11 pl-[0.8rem]"
                                 "text-[0.875rem] text-(--fve-text) shadow-[0_1px_2px_rgb(0_0_0/0.04)] placeholder:text-(--fve-muted-text)"
                                 "focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--fve-brand-ring)" ]
                    }
                    button {
                        _type "button"
                        _ariaLabel "Show people"
                        _class "group absolute top-1 right-1 grid size-9 cursor-pointer place-items-center rounded-md text-(--fve-muted-text) hover:bg-(--fve-surface-hover) hover:text-(--fve-text)"
                        chevron
                    }
                    elOptions {
                        _popover; _anchor "bottom start"
                        _class [ floatingPanel; "w-[var(--input-width,var(--button-width))] p-[0.3rem]" ]
                        option "wade" "Wade Cooper"
                        option "jane" "Jane Doe"
                        option "ariana" "Ariana Bell"
                    }
                })
        | "command-palette" ->
            previewSurface (
                elCommandPalette {
                    _name "preview-command"
                    _class "block max-w-lg overflow-hidden rounded-xl border border-(--fve-border) bg-(--fve-surface) shadow-[0_12px_30px_rgb(0_0_0/0.08)]"
                    div {
                        _class "flex items-center gap-[0.65rem] border-b border-(--fve-border) px-[0.8rem] focus-within:shadow-[inset_0_-2px_var(--fve-brand-ring)]"
                        fveIcon { _name IconName.MagnifyingGlass; _size Size.Medium; _class "size-[1.15rem] flex-none text-(--fve-muted-text)" }
                        input {
                            _placeholder "Search commands…"
                            _class "min-h-12 min-w-0 flex-1 text-[0.875rem] text-(--fve-text) outline-none placeholder:text-(--fve-muted-text)"
                        }
                        shortcut "⌘K"
                    }
                    elCommandList {
                        _class "block p-[0.35rem]"
                        elDefaults { command "" "Recent command" }
                        elCommandGroup {
                            command "preview-open-file" "Open file"
                            command "preview-search-project" "Search project"
                        }
                    }
                    elNoResults { _hidden true; _class "block p-4 text-center text-[0.8125rem] text-(--fve-muted-text)"; "No results found." }
                    elCommandPreview {
                        _for "preview-open-file"
                        _class "block border-t border-(--fve-border) px-4 py-[0.65rem] text-[0.8125rem] text-(--fve-muted-text)"
                        "Open a file from the current project"
                    }
                })
        | "copy-button" ->
            previewSurface (
                div {
                    _class "flex max-w-[38rem] flex-col gap-3 rounded-[0.65rem] border border-(--fve-border) bg-(--fve-surface) p-[0.65rem] min-[521px]:flex-row min-[521px]:items-center"
                    elCopyable {
                        _id "preview-install-command"
                        _class "min-w-0 flex-1 overflow-x-auto text-[0.8125rem] whitespace-nowrap text-(--fve-muted-text)"
                        "dotnet add package FSharp.ViewEngine"
                    }
                    button {
                        _type "button"; _command "--copy"; _commandfor "preview-install-command"
                        _class [ buttonStyle; "max-[521px]:self-end" ]
                        fveIcon { _name IconName.DocumentDuplicate; _size Size.Medium; _class "size-4" }
                        span { _class "in-data-copied:hidden"; "Copy" }
                        span { _class "not-in-data-copied:hidden"; "Copied" }
                    }
                })
        | "dialog" ->
            previewSurface (
                div {
                    button { _type "button"; _command "show-modal"; _commandfor "preview-delete-profile"; _class buttonStyle; "Delete profile" }
                    elDialog {
                        dialog {
                            _id "preview-delete-profile"
                            _class "size-full max-h-none max-w-none overflow-visible bg-transparent backdrop:bg-transparent"
                            elDialogBackdrop { _class "fixed inset-0 z-0 bg-[#0f172a]/55 backdrop-blur-[2px] transition-opacity ease-[ease] data-closed:opacity-0" }
                            elDialogPanel {
                                _class [ "fixed top-1/2 left-1/2 z-1 w-[min(28rem,calc(100vw-2rem))] -translate-1/2 rounded-[0.8rem]"
                                         "border border-(--fve-border) bg-(--fve-surface) p-5 text-(--fve-text) shadow-[0_24px_60px_rgb(0_0_0/0.32)]"
                                         "transition-[opacity,translate,scale] ease-[ease] data-closed:-translate-y-[48%] data-closed:scale-97 data-closed:opacity-0" ]
                                form {
                                    _method "dialog"
                                    _class "grid grid-cols-[auto_minmax(0,1fr)] gap-[0.85rem]"
                                    div {
                                        _class "grid size-10 place-items-center rounded-full bg-[#fef2f2] text-[#dc2626] dark:bg-[#450a0a] dark:text-[#fca5a5]"
                                        fveIcon { _name IconName.ExclamationCircle; _size Size.Medium; _class "size-5" }
                                    }
                                    div { panelCopy "Delete profile?" "This action cannot be undone. All profile data will be permanently removed." }
                                    div {
                                        _class "col-span-full mt-2 flex flex-col-reverse justify-end gap-2 min-[521px]:flex-row"
                                        button { _type "button"; _command "close"; _commandfor "preview-delete-profile"; _class buttonStyle; "Cancel" }
                                        button {
                                            _type "submit"
                                            _class [ "inline-flex min-h-10 cursor-pointer items-center justify-center rounded-lg border px-[0.8rem] py-[0.55rem]"
                                                     "border-[#dc2626] bg-[#dc2626] text-[0.875rem] font-[650] text-white shadow-xs hover:border-[#b91c1c] hover:bg-[#b91c1c]"
                                                     "focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--fve-brand-ring)" ]
                                            "Delete"
                                        }
                                    }
                                }
                            }
                        }
                    }
                })
        | "disclosure" ->
            previewSurface (
                div {
                    _class "max-w-xl rounded-[0.65rem] border border-(--fve-border) bg-(--fve-surface) p-4"
                    button {
                        _type "button"; _command "--toggle"; _commandfor "preview-answer"
                        _class "group flex w-full cursor-pointer items-center justify-between gap-4 text-left text-[0.875rem] font-bold text-(--fve-text) focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--fve-brand-ring)"
                        span { "What does the answer mean?" }
                        chevron
                    }
                    elDisclosure {
                        _id "preview-answer"; _hidden true
                        _class "block pt-3 text-sm leading-[1.6] text-(--fve-muted-text) transition-opacity duration-120 ease-[ease] data-closed:opacity-0"
                        "The answer is 42 — a playful reference to The Hitchhiker’s Guide to the Galaxy."
                    }
                })
        | "dropdown-menu" ->
            floatingPreviewSurface (
                elDropdown {
                    _class "inline-block"
                    button { _type "button"; _class buttonStyle; "Options"; chevron }
                    elMenu {
                        _popover; _anchor "bottom start"
                        _class [ floatingPanel; "min-w-44 p-[0.3rem]" ]
                        button { _type "button"; _class optionStyle; "Edit" }
                        button { _type "button"; _class optionStyle; "Duplicate" }
                        hr { _role "none"; _class "my-[0.3rem] h-px border-0 bg-(--fve-border)" }
                        button { _type "button"; _class optionStyle; span { _class "text-[#dc2626] dark:text-[#fca5a5]"; "Delete" } }
                    }
                })
        | "popover" ->
            floatingPreviewSurface (
                elPopoverGroup {
                    _class "inline-block"
                    button { _type "button"; _popovertarget "preview-account-menu"; _class buttonStyle; "Account"; chevron }
                    elPopover {
                        _id "preview-account-menu"; _popover; _anchor "bottom start"
                        _class [ floatingPanel; "grid w-68 grid-cols-[auto_minmax(0,1fr)] items-center gap-3 p-[0.85rem]" ]
                        div { _class "grid size-9 place-items-center rounded-full bg-(--fve-brand-subtle) text-[0.75rem] font-[750] text-(--fve-brand-text)"; "AS" }
                        div {
                            strong { _class "block text-[0.875rem]"; "Avery Stone" }
                            p { _class "mt-[0.15rem] text-[0.75rem] text-(--fve-muted-text)"; "avery@fve.meiermade.com" }
                        }
                        button {
                            _type "button"
                            _class "col-span-full cursor-pointer border-t border-(--fve-border) pt-[0.65rem] text-left text-[0.8125rem] font-[650] text-(--fve-brand-text) focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--fve-brand-ring)"
                            "View profile"
                        }
                    }
                })
        | "select" ->
            floatingPreviewSurface (
                elSelect {
                    _name "preview-status"; _value "active"; _class "block max-w-88"
                    button {
                        _type "button"
                        _class [ buttonStyle; "w-full justify-between!" ]
                        elSelectedContent { "Active" }
                        chevron
                    }
                    elOptions {
                        _popover; _anchor "bottom start"
                        _class [ floatingPanel; "w-(--button-width) p-[0.3rem]" ]
                        option "active" "Active"
                        option "inactive" "Inactive"
                        option "archived" "Archived"
                    }
                })
        | "tabs" ->
            previewSurface (
                elTabGroup {
                    _class "max-w-xl rounded-[0.65rem] border border-(--fve-border) bg-(--fve-surface) p-4"
                    elTabList {
                        _class "flex gap-5 border-b border-(--fve-border)"
                        for label in [ "Account"; "Security" ] do
                            button {
                                _type "button"
                                _class [ "cursor-pointer border-b-2 border-transparent pt-1 pb-[0.65rem] text-[0.875rem] font-[650] text-(--fve-muted-text)"
                                         "hover:text-(--fve-text) aria-selected:border-(--fve-brand-ring) aria-selected:text-(--fve-brand-text)"
                                         "focus-visible:rounded-t-[0.2rem] focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-(--fve-brand-ring)" ]
                                label
                            }
                    }
                    elTabPanels {
                        _class "block pt-4 text-(--fve-muted-text)"
                        div { panelCopy "Account settings" "Update your profile details and contact information." }
                        div { _hidden true; panelCopy "Security settings" "Manage your password and two-factor authentication." }
                    }
                })
        | _ -> previewSurface (div { "Component preview" })

    let private heading id title =
        Heading { id = id; title = title; level = 2 }

    let private componentNodes id title description source =
        [ heading id title;
          Paragraph [ Text description ];
          Example($"tailwind-elements-{id}", title, "fsharp", source, componentPreview id) ]

    let private nodes =
        [ [ Paragraph [ Text "FSharp.ViewEngine covers all 23 custom elements published by "; Link("Tailwind Plus Elements 1.0.22", "https://www.npmjs.com/package/@tailwindplus/elements/v/1.0.22"); Text ", a framework-independent library for the interactive behavior in Tailwind Plus HTML components." ];
            heading "setup" "Setup";
            Paragraph [ Text "Tailwind Plus Elements is separate from FVE components. Install it in your app, import it in "; InlineContent.Code "app.js"; Text ", and open the "; InlineContent.Code "TailwindElements"; Text " type in your views:" ];
            CodeBlock("shell", "npm install @tailwindplus/elements@1.0.22");
            CodeBlock("javascript", "import '@tailwindplus/elements'");
            CodeBlock("fsharp", """open FSharp.ViewEngine
open type Html
open type TailwindElements""");
            Paragraph [ Text "Elements targets modern browsers supported by Tailwind CSS v4: Chrome 111+, Safari 16.4+, and Firefox 128+." ];
            Paragraph [ Text "This page loads the pinned Elements 1.0.22 runtime, so each Preview tab below renders and operates the actual custom elements emitted by the F# builders." ];
            heading "shared-attributes" "Shared Attributes";
            Paragraph [ Text "Use the Elements-specific helpers for popover positioning. Anchor values follow the official grammar, such as "; InlineContent.Code "bottom start"; Text "." ];
            CodeBlock("fsharp", """elPopover {
    _popover
    _anchor "bottom start"
    _anchorStrategy "fixed"
}""");
            Paragraph [ Text "Invoker commands and other platform attributes already belong to "; InlineContent.Code "Html"; Text ". Use helpers such as "; InlineContent.Code "_command"; Text ", "; InlineContent.Code "_commandfor"; Text ", "; InlineContent.Code "_popovertarget"; Text ", "; InlineContent.Code "_open"; Text ", and "; InlineContent.Code "_hidden"; Text " alongside the custom element builders." ];
            Paragraph [ Text "Transition state attributes such as "; InlineContent.Code "data-closed"; Text ", "; InlineContent.Code "data-enter"; Text ", and "; InlineContent.Code "data-leave"; Text " are managed by Elements and should be treated as read-only styling hooks." ] ];

          componentNodes "autocomplete" "Autocomplete" "Combine elAutocomplete, elOptions, elOption, and elSelectedContent with native form controls." """elAutocomplete {
    input { _name "user" }
    button {
        _type "button"
        elSelectedContent { "Choose a user" }
    }
    elOptions {
        _popover
        _anchor "bottom start"
        elOption { _value "wade"; "Wade Cooper" }
        elOption { _value "jane"; "Jane Doe" }
    }
}""";

          componentNodes "command-palette" "Command Palette" "Use elCommandPalette with its list, defaults, grouping, empty-state, and preview helpers." """elCommandPalette {
    _name "command"
    input { _autofocus true; _placeholder "Search…" }
    elCommandList {
        elDefaults { button { _type "button"; "Recent command" } }
        elCommandGroup {
            button { _id "open-file"; _type "button"; "Open file" }
        }
    }
    elNoResults { _hidden true; "No results found." }
    elCommandPreview { _for "open-file"; "Open a file" }
}""";

          componentNodes "copy-button" "Copy Button" "Wrap copyable text with elCopyable and target it with the standard invoker-command helpers." """elCopyable {
    _id "install-command"
    "dotnet add package FSharp.ViewEngine"
}
button {
    _type "button"
    _command "--copy"
    _commandfor "install-command"
    "Copy"
}""";

          componentNodes "dialog" "Dialog" "Nest a native dialog inside elDialog, then use elDialogBackdrop and elDialogPanel for transitionable presentation." """button {
    _type "button"
    _command "show-modal"
    _commandfor "delete-profile"
    "Delete profile"
}
elDialog {
    dialog {
        _id "delete-profile"
        elDialogBackdrop { _class "fixed inset-0 bg-black/50" }
        elDialogPanel {
            form {
                _method "dialog"
                p { "Delete this profile?" }
                button {
                    _type "button"
                    _command "close"
                    _commandfor "delete-profile"
                    "Cancel"
                }
                button { _type "submit"; "Delete" }
            }
        }
    }
}""";

          componentNodes "disclosure" "Disclosure" "Pair elDisclosure with show, hide, or toggle invoker commands." """button {
    _type "button"
    _command "--toggle"
    _commandfor "answer"
    "Show answer"
}
elDisclosure {
    _id "answer"
    _hidden true
    "The answer is 42."
}""";

          componentNodes "dropdown-menu" "Dropdown Menu" "Use elDropdown to connect a native trigger button with an anchored elMenu." """elDropdown {
    button { _type "button"; "Options" }
    elMenu {
        _popover
        _anchor "bottom start"
        button { _type "button"; "Edit" }
        button { _type "button"; "Delete" }
    }
}""";

          componentNodes "popover" "Popover" "Use elPopover for arbitrary floating content and elPopoverGroup to keep related popovers open while focus moves within the group." """elPopoverGroup {
    button {
        _type "button"
        _popovertarget "account-menu"
        "Account"
    }
    elPopover {
        _id "account-menu"
        _popover
        _anchor "bottom end"
        _anchorStrategy "fixed"
        "Account options"
    }
}""";

          componentNodes "select" "Select" "Build an accessible custom select with elSelect, elSelectedContent, elOptions, and elOption." """elSelect {
    _name "status"
    _value "active"
    button {
        _type "button"
        elSelectedContent { "Active" }
    }
    elOptions {
        _popover
        _anchor "bottom start"
        elOption { _value "active"; "Active" }
        elOption { _value "inactive"; "Inactive" }
        elOption { _value "archived"; "Archived" }
    }
}""";

          componentNodes "tabs" "Tabs" "Place native tab buttons in elTabList and corresponding direct-child panels in elTabPanels." """elTabGroup {
    elTabList {
        button { _type "button"; "Account" }
        button { _type "button"; "Security" }
    }
    elTabPanels {
        div { "Account settings" }
        div { _hidden true; "Security settings" }
    }
}""";

          [ heading "runtime-readiness" "Runtime Readiness";
            Paragraph [ Text "If application JavaScript needs to call component methods, first check "; InlineContent.Code "customElements.get"; Text " or wait for the "; InlineContent.Code "elements:ready"; Text " window event. Rendering helpers only produce markup; they do not install or initialize the Elements runtime." ] ] ]
        |> List.concat

    let page =
        { id = "tailwind-elements"
          path = "/extensions/tailwind-elements"
          aliases = []
          navLabel = "Tailwind Plus Elements"
          category = "Extensions"
          title = "Tailwind Plus Elements"
          browserTitle = "Tailwind Plus Elements - FSharp.ViewEngine"
          nodes = nodes }
