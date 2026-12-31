namespace Docs.Common

open System
open Docs.Common
open Giraffe
open Microsoft.Extensions.DependencyInjection
open StarFederation.Datastar
open StarFederation.Datastar.DependencyInjection
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open FSharp.ViewEngine.Components.Templates
open type Html
open type Svg
open type Datastar

module FramesExamples =
    let fixtureWindowControl (path: string) (id: string) (expanded: bool) =
        let label =
            (if expanded then "Restore " else "Expand ")
            + (if id = "browser-review" then
                   "Browser fixture"
               else
                   "Phone fixture")

        let separator = if path.Contains('?') then "&" else "?"

        fveLink {
            _id ("fve-fixture-" + id + (if expanded then "-restorer" else "-launcher"))
            _variant LinkVariant.Outline
            _color Color.Neutral
            _size Size.Small
            _href (
                if expanded then
                    path + separator + "fveAppReturn=" + id
                else
                    path + separator + "expanded=1"
            )

            _ariaLabel label
            _data ("fve-hint", "")

            if expanded then
                _data ("fve-app-mode-exit", "true")
            else
                _data ("review-expand", "true")

                _dataInit (
                    "if (new URL(location.href).searchParams.get('fveAppReturn') === "
                    + System.Text.Json.JsonSerializer.Serialize id
                    + ") { el.focus({preventScroll:true}); el.scrollIntoView({block:'center'}) }"
                )

            fveIcon {
                _name (if expanded then IconName.ArrowsPointingIn else IconName.ArrowsPointingOut)
                _variant IconVariant.Mini
            }
        }

    let fixtureAppearance (id: string) =
        let sync = "const input = el.querySelector('input'); const mode = window.fveColorMode.current(); if (input.value !== mode) { input.value = mode; input.dispatchEvent(new Event('input', {bubbles:true})) }"
        fveSelect {
            _id id
            _ariaLabel "Choose fixture theme"
            _value "system"
            _position SelectPosition.TriggerEnd
            _dataInit sync
            _dataOn ("fve-color-mode", ["window"], sync)
            _dataOn ("fve-select-change", "window.fveColorMode.set(evt.detail.value)")
            fveSelectTrigger {
                fveButton {
                    _variant ButtonVariant.Outline
                    _size Size.Small
                    "Theme"
                }
            }
            fveSelectContent {
                for value, label in [ "system", "System"; "light", "Light"; "dark", "Dark" ] do
                    fveSelectItem { _value value; _label label }
            }
        }
