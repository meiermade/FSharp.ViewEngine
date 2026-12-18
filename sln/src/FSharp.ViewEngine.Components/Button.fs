namespace FSharp.ViewEngine.Components

open System
open System.Text.RegularExpressions
open FSharp.ViewEngine
open type Html
open type Datastar

module internal Button =

    let private indicatorSignal (attribute:HtmlAttribute) =
        let parts = attribute.Name.ToLowerInvariant().Split([|"__"|], StringSplitOptions.None)
        let name = parts[0]
        let signal =
            if name.StartsWith("data-indicator:", StringComparison.Ordinal) then
                let camel (value:string) = Regex.Replace(value, "-([a-z])", fun (matched:Match) -> matched.Groups[1].Value.ToUpperInvariant())
                let cases =
                    parts |> Array.tryFindBack (fun part -> part.StartsWith("case.", StringComparison.Ordinal))
                    |> Option.map (fun part -> part.Substring(5).Split('.'))
                    |> Option.defaultValue [|"camel"|]
                (name.Substring("data-indicator:".Length), cases)
                ||> Array.fold (fun value casing ->
                    match casing with
                    | "camel" -> camel value
                    | "snake" -> value.Replace('-', '_')
                    | "pascal" when value.Length > 0 -> value.Substring(0,1).ToUpperInvariant() + camel (value.Substring(1))
                    | _ -> value)
                |> Some
            elif name = "data-indicator" then Some (attribute.Value |> ValueOption.defaultValue "")
            else None
        signal |> Option.map (fun value ->
            if not (Regex.IsMatch(value, @"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*$")) then
                invalidArg "attributes" "A Datastar indicator must name a signal without '$'."
            value)

    let private nativeControl authored children =
        let attributes = ComponentElement.attributes authored
        let attribute name = ComponentElement.attribute name attributes
        let value name = ComponentElement.value name attributes
        let kind = ComponentElement.choice "type" "button" ["button"; "submit"; "reset"] attributes
        if (attribute "href").IsSome then invalidArg "attributes" "Button cannot have href; use fveLink."
        if (attribute "role").IsSome then invalidArg "attributes" "Button supplies one native button role; do not override it."
        if (attribute "aria-label").IsSome && (value "aria-label" |> Option.forall String.IsNullOrWhiteSpace) then
            invalidArg "attributes" "An accessible button label cannot be empty."
        let indicator = attributes |> List.choose indicatorSignal |> List.tryLast
        let disabledBinding =
            if (attribute "disabled").IsSome && (indicator.IsSome || (attribute "data-attr:disabled").IsSome) then Some "true"
            elif (attribute "data-attr:disabled").IsSome then None
            else indicator |> Option.map (fun signal -> "$" + signal)
        let busyBinding =
            if (attribute "data-attr:aria-busy").IsSome then None
            else indicator |> Option.map (fun signal -> $"${signal} ? 'true' : null")
        let variant = ComponentElement.choice "variant" "outline" ["solid"; "soft"; "outline"; "ghost"] attributes
        let quietInteraction =
            if value "color" |> Option.defaultValue "neutral" = "neutral" then ComponentColors.neutralInteraction
            else ComponentColors.softInteraction
        let appearance =
            match variant with
            | "solid" -> ComponentColors.solid + " " + ComponentColors.solidInteraction
            | "soft" -> ComponentColors.soft + " " + ComponentColors.softInteraction
            | "outline" -> "[--fve-internal-control-border-width:1px] border border-[color-mix(in_srgb,var(--fve-internal-color-border)_20%,transparent)] " + ComponentColors.ghost + " " + quietInteraction
            | _ -> ComponentColors.ghost + " " + quietInteraction
        ComponentElement.render "button"
            [ _type kind
              _data ("fve-button-control", "")
              _data ("fve-group-control", if variant = "outline" then "outline" else "plain")
              _class (ComponentHtml.classes [
                  ActionStyles.baseClasses
                  ActionStyles.geometryClasses
                  "relative [&[aria-busy=true]>[data-fve-button-content]]:opacity-0 [&[aria-busy=true]>[data-fve-button-spinner]]:flex forced-colors:focus-visible:outline-solid forced-colors:focus-visible:outline-2 forced-colors:focus-visible:-outline-offset-2 forced-colors:focus-visible:outline-[Highlight]"
                  ComponentHtml.controlSizeClass (ComponentElement.size None attributes)
                  appearance
                  if variant <> "ghost" then "shadow-xs"
                  if variant <> "solid" && value "color" <> Some "custom" then ComponentColors.quietTextInteraction
                  ComponentColors.focus ])
              _style (ComponentElement.actionStyle attributes)
              match disabledBinding with Some expression -> _dataAttr ("disabled", expression) | None -> ()
              match busyBinding with Some expression -> _dataAttr ("aria-busy", expression) | None -> () ]
            (ComponentHtml.safeAttributes
                (["color"; "variant"; "size"; "padding"; "palette"; "type"; "data-fve-button-control"; "data-fve-group-control"]
                 @ (if disabledBinding.IsSome then ["data-attr:disabled"] else [])
                 @ (if busyBinding.IsSome then ["data-attr:aria-busy"] else [])) attributes)
            [ span {
                  _data ("fve-button-content", "")
                  _class "inline-flex min-w-0 items-center justify-center gap-2"
                  yield! children }
              span {
                  _ariaHidden true
                  _data ("fve-button-spinner", "")
                  _class "pointer-events-none absolute inset-0 hidden items-center justify-center"
                  span { _class "size-[var(--fve-control-icon-size,1rem)] shrink-0 animate-spin rounded-full border-2 border-current border-r-transparent motion-reduce:animate-none" }
              } ]

    let render attributes children =
        let element = nativeControl attributes children
        ComponentControlElement(attributes, (fun attributes -> nativeControl attributes children), element) :> HtmlElement

/// <summary>Real HTML attributes and ordinary content for a server-rendered native button.</summary>
/// <category>button</category>
type ButtonBuilder internal () =
    inherit ComponentElementBuilder(Button.render)

/// <category>button</category>
[<AutoOpen>]
module ButtonDsl =
    /// Render a styled native button. Import Assets/button.js once for keyboard feedback and focus recovery.
    let fveButton = ButtonBuilder()
