namespace FSharp.ViewEngine.Components

open FSharp.ViewEngine
open type Html
open type Datastar

module internal CollectionPanel =
    type Content(count:int, body:HtmlElement) =
        inherit HtmlElement()
        member _.Count = count
        override _.Render(writer) = body.Render writer

    let clearAll =
        div {
            _class [Panel.toolbar; "justify-end"]
            fveButton { _type "button"; _variant ButtonVariant.Ghost; _data ("clear", ""); "Clear all" }
        }

    // One editor and one set of form fields across both breakpoints. A dialog can
    // open either as a light-dismiss popover or as a native modal bottom sheet.
    let render tag attrs (title:string) (icon:IconName) width (content:Content) =
        let count = content.Count
        let id = ComponentElement.required "id" attrs |> TextField.stableId
        let panel = id + "-panel"
        let anchor = "--collection-" + ComponentHtml.optionToken id
        let caption = if count = 0 then title else string count + " " + title.ToLowerInvariant() + (if count > 1 then "s" else "")
        ComponentElement.render tag [_id id; _class "inline-flex shrink-0"; _style $"anchor-name:{anchor}"] (ComponentHtml.safeAttributes ["id"] attrs) [
            fveButton {
                _id (id + "-trigger"); _type "button"; _popovertarget panel; _ariaHaspopup "dialog"; _ariaControls panel; _ariaExpanded false
                _ariaLabel caption; _data ("collection-trigger", ""); _dataPreserveAttr "aria-expanded"
                _class "max-sm:px-2!"
                _data ("collection-label", title)
                _class "data-[active=true]:bg-[var(--fve-brand-subtle)]! data-[active=true]:text-[var(--fve-brand-text)]!"
                _data ("active", if count > 0 then "true" else "false")
                fveIcon { _name icon; _variant IconVariant.Mini }
                span { _data ("caption", ""); _class "hidden whitespace-nowrap sm:inline"; caption }
                span { _data ("count", ""); _class "empty:hidden sm:hidden"; if count > 0 then string count }
            }
            dialog {
                _id panel; _ariaLabel title; _dataPreserveAttr "open"
                _data ("collection-panel", "")
                let classes = ComponentHtml.classes [
                    "open:flex flex-col max-h-[min(36rem,calc(100dvh-3rem))] max-w-full overflow-hidden sm:max-w-[calc(100vw-2rem)]"
                    "[&:modal]:[position-area:none]! [&:modal]:inset-x-0 [&:modal]:bottom-0 [&:modal]:my-0 [&:modal]:w-full [&:modal]:rounded-t-xl [&:modal]:rounded-b-none [&:modal]:pb-[env(safe-area-inset-bottom)] [&:modal]:backdrop:bg-[var(--fve-overlay-backdrop)]"
                    width ]
                for attr in PopoverPanel.attributes (Some anchor) PopoverPanel.finish "" classes do attr
                content
                div {
                    _data ("collection-error", ""); _hidden true; _role "alert"
                    _class [Panel.footer; "flex items-center justify-between gap-2 px-3 py-2 text-sm"]
                    "Could not update results."
                    fveButton { _type "button"; _data ("collection-retry", ""); "Retry" }
                }
                div {
                    _class [Panel.footer; "p-3 sm:hidden"]
                    fveButton { _type "button"; _data ("collection-close", ""); _class "w-full"; "Close" }
                }
            }
        ]
