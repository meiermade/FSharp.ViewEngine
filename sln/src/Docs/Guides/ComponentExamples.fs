namespace Docs.Pages

open Docs.Common
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open FSharp.ViewEngine.Components.Templates
open type Html
open type Datastar

module ComponentGuideExamples =
    let usingSignals =
        div {
            _class "grid gap-4"
            _attr ("data-signals__root__ifmissing", "{_guide_name: ''}")

            fveField {
                fveLabel {
                    _for "guide-name"
                    "Name"
                }

                fveInput {
                    _id "guide-name"
                    _name "name"
                    _dataBind ("_guide_name", ["root"])
                }
            }

            p {
                "Preview: "
                span { _dataText "$_guide_name || 'Untitled'" }
            }

            fveButton {
                _class "justify-self-start"
                _dataOn ("click", "$_guide_name = ''")
                _dataAttr ("disabled", "$_guide_name === ''")
                "Reset"
            }
        }

    let actionVisibility =
        div {
            _class "flex flex-wrap items-center justify-center gap-4"
            _attr ("data-signals__root__ifmissing", "{actionVisible: false}")
            fveButton { _dataOn("click", "$actionVisible = !$actionVisible"); "Toggle action visibility" }
            fveButton {
                _dataShow "$actionVisible"
                _ariaLabel "Refresh visible action"
                _dataOn("click", "$actionVisible = false")
                fveIcon { _name IconName.ArrowPath; _variant IconVariant.Mini }
            }
        }

    let themedControls =
        let theme =
            ComponentsTheme.emerald
            |> ComponentsTheme.withRadius Radius.Large
            |> ComponentsTheme.withControlSize Size.Small

        div {
            _class ("grid gap-4 " + ComponentsTheme.className theme)

            fveField {
                fveLabel {
                    _for "theme-name"
                    "Name"
                }

                fveInput {
                    _id "theme-name"
                    _name "name"
                    _placeholder "Your name"
                }
            }

            fveButton {
                _class "justify-self-start"
                _color Color.Primary
                _variant ButtonVariant.Solid
                "Save"
            }
        }

    let customRadius =
        div {
            _style "--fve-radius-control:1rem"
            fveButton { "Rounded action" }
        }

    let scopedTokens =
        div {
            _id "theming-scoped-controls"
            _class (ComponentsTheme.className ComponentsTheme.emerald + " grid gap-4")
            _style "--fve-radius-control:0.75rem;--fve-hover-wash:light-dark(rgb(0 0 0 / 0.07),rgb(255 255 255 / 0.12));--fve-pressed-wash:light-dark(rgb(0 0 0 / 0.12),rgb(255 255 255 / 0.18));--fve-primary-hover:light-dark(#166534,#34d399);--fve-primary-active:light-dark(#14532d,#10b981)"
            fveButton { _color Color.Primary; _variant ButtonVariant.Solid; "Save changes" }
            fveLink { _href "/components/button"; _color Color.Neutral; _variant LinkVariant.Outline; "Button reference" }
        }

    let appearanceHead =
        head {
            ColorMode.assets "my-app-appearance" ColorMode.System

            link {
                _rel "stylesheet"
                _href "/css/output.css"
            }
        }

    let appearancePicker =
        fveRadioGroup {
            _attr ("data-signals__root__ifmissing", "{_guide_appearance: window.fveColorMode.current()}")
            _dataOn ("fve-color-mode", ["window"], "$_guide_appearance = window.fveColorMode.current()")
            yield! ColorMode.nativeChoiceAttributes
            fveFieldLegend { "Appearance" }

            for value, label in [ "system", "System"; "light", "Light"; "dark", "Dark" ] do
                let selected = value = "system"

                fveLabel {
                    fveRadio {
                        _name "guide-appearance"
                        _value value
                        _checked selected
                        _dataBind ("_guide_appearance", ["root"])
                    }

                    label
                }
        }

    let private sourceText =
        lazy (SourceRegion.readEmbedded typeof<DocPage>.Assembly "Docs.Pages.ComponentGuideExamples.fs")

    let source name =
        "open FSharp.ViewEngine\nopen Acme.Components\nopen type Html\nopen type Datastar\n\n"
        + SourceRegion.declarations [ name ] sourceText.Value

    let copiedSources () =
        [ for name in
              [ "usingSignals"
                "actionVisibility"
                "themedControls"
                "customRadius"
                "scopedTokens"
                "appearanceHead"
                "appearancePicker" ] do
              "guide-" + name, source name ]

    let private prose (text: string) =
        p {
            _class "m-0 text-base leading-relaxed [overflow-wrap:anywhere]"
            text
        }

    let private link href (text: string) =
        fveLink {
            _href href
            _underline LinkUnderline.Always
            text
        }

    let private code language (text: string) =
        fveCodeBlock {
            _language language
            text
        }

    let private example name title (preview: HtmlElement) =
        fveExample {
            _name ("guide-" + name)
            _label title
            _variant ExampleVariant.Lead
            _language "fsharp"
            fveExampleCode { source name }

            div {
                _class "grid max-w-md gap-4 p-6"
                preview
            }
        }

    let signalsPage (registration: DocPage) =
        DocumentationPage.create registration.id registration.title
        |> DocumentationPage.withDescription
            "Bind component values to a signal, react to changes, and handle a button action."
        |> DocumentationPage.withSections
            [ DocumentationSection.create
                  "binding"
                  "Bind a value and handle an action"
                  [ example "usingSignals" "Name preview" usingSignals
                    prose
                        "Type a name to update the preview. Reset clears the same signal; its disabled state follows that value. Datastar attributes compose directly with component attributes."
                    p {
                        "The "
                        link "/extensions/datastar" "Datastar guide"
                        " covers signal syntax and modifiers. Complete "
                        link "/components/installation" "Installation"
                        " first; its shared runtime already includes Datastar."
                    } ]
              DocumentationSection.create
                  "visibility"
                  "Button visibility"
                  [ example "actionVisibility" "Show and hide a button" actionVisibility ]
              DocumentationSection.create
                  "next"
                  "Related examples"
                  [ p {
                        "For a real request and pending state, see "
                        link "/components/button" "Button"
                        ". For server-backed search and selection, see "
                        link "/components/select" "Select"
                        ". Validate submitted values and permissions on the server."
                    } ] ]

    // Only the guide needs to enumerate the fieldless public theme choices.
    let private choices<'a> () =
        Microsoft.FSharp.Reflection.FSharpType.GetUnionCases typeof<'a>
        |> Array.map (fun case -> case.Name, Microsoft.FSharp.Reflection.FSharpValue.MakeUnion(case, [||]) :?> 'a)
        |> Array.toList

    let themePreview (get:string -> string) =
        let choose key fallback =
            choices () |> List.tryFind (fun (name,_) -> get key = name) |> Option.map snd |> Option.defaultValue fallback
        let surface = choose "base" BaseColor.Gray
        let primary = choose "primary" PrimaryColor.Sky
        let radius = choose "radius" Radius.Large
        let density = choose "density" Density.Comfortable
        let size = choose "size" Size.Medium
        let theme =
            ComponentsTheme.create surface primary
            |> ComponentsTheme.withRadius radius
            |> ComponentsTheme.withDensity density
            |> ComponentsTheme.withControlSize size
        let snippet = $"ComponentsTheme.create BaseColor.{surface} PrimaryColor.{primary}\n|> ComponentsTheme.withRadius Radius.{radius}\n|> ComponentsTheme.withDensity Density.{density}\n|> ComponentsTheme.withControlSize Size.{size}"
        div {
            _id "theme-result"; _class "grid min-w-0 gap-4"
            div {
                _id "theme-preview"
                _class (ComponentsTheme.className theme + " grid min-w-0 gap-4 rounded-[var(--fve-radius-panel)] border border-[var(--fve-border)] bg-[var(--fve-background)] p-5 text-[var(--fve-text)]")
                match get "mode" with
                | "Light" -> _attr("data-fve-color-mode", "light")
                | "Dark" -> _attr("data-fve-color-mode", "dark")
                | _ -> _dataAttr("data-fve-color-mode", "window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light'")
                div {
                    _class "flex min-h-[var(--fve-navigation-min-height)] items-center rounded-[var(--fve-radius-control)] bg-[var(--fve-brand-subtle)] px-3 text-sm font-semibold text-[var(--fve-brand-text)]"
                    "Workspace"
                }
                fveField {
                    fveLabel { _for "preview-name"; "Project name" }
                    fveInput { _id "preview-name"; _value "Design system" }
                }
                div {
                    _class "flex flex-wrap items-center gap-3"
                    fveButton { _color Color.Primary; _variant ButtonVariant.Solid; "Create project" }
                    fveButton { _variant ButtonVariant.Outline; "Cancel" }
                    fveBadge { _color Color.Primary; "Draft" }
                }
            }
            code "fsharp" snippet
        }

    let private configurator =
        let colors name caption current names =
            fieldset {
                _class "min-w-0"
                legend {
                    _class "mb-1 text-sm font-semibold"
                    text caption
                    span { _class "ml-2 font-normal text-[var(--fve-muted-text)]"; _dataText ("$_theme" + name + " || '" + current + "'"); text current }
                }
                _dataSignals ("_theme" + name, "'" + current + "'")
                _dataOn("change", "$_theme" + name + " = evt.target.value")
                div {
                    _class "flex flex-wrap gap-1"
                    for color:string in names do
                        fveColorSwatch {
                            _name name; _value color; _ariaLabel color; _checked (color.Equals current)
                            _swatch ("var(--color-" + color.ToLowerInvariant() + "-700)")
                        }
                }
            }
        let picker name caption current names =
            let id = "theme-" + name
            fveField {
                _class "min-w-0"
                fveLabel { _for id; text caption }
                fveSelect {
                    _id id; _name name; _value current
                    fveSelectContent { for option:string in names do fveSelectItem { _value option; option } }
                }
            }
        div {
            _class "grid min-w-0 gap-6"
            form {
                _id "theme-settings"; _class "grid min-w-0 gap-4"
                _dataOn("change", "el.pending?.abort(); el.pending = new AbortController(); @get('/guides/theming/patch', {contentType:'form', requestCancellation: el.pending, retry:'never'})")
                colors "base" "Base color" "Gray" (choices<BaseColor>() |> List.map fst)
                colors "primary" "Primary color" "Sky" (choices<PrimaryColor>() |> List.map fst)
                div {
                    _class "grid min-w-0 gap-3 sm:grid-cols-2"
                    picker "radius" "Radius" "Large" (choices<Radius>() |> List.map fst)
                    picker "density" "Density" "Comfortable" (choices<Density>() |> List.map fst)
                    picker "size" "Control size" "Medium" (choices<Size>() |> List.map fst)
                    picker "mode" "Preview appearance" "System" ["System"; "Light"; "Dark"]
                }
            }
            themePreview (fun _ -> "")
        }

    let themingPageFor state (registration: DocPage) =
        DocumentationPage.create registration.id registration.title
        |> DocumentationPage.withDescription
            "Apply a shared theme, override a token, and let the user choose light, dark or system appearance."
        |> DocumentationPage.withSections
            [ DocumentationSection.create
                  "configure"
                  "Build a theme"
                  [ prose "Choose one of nine neutral palettes for surfaces and text, then any of the 26 Tailwind palettes for primary actions. The preview appearance is local and independent of the catalog. Keep Tailwind’s default color variables available in your stylesheet."
                    configurator ]
              DocumentationSection.create
                  "theme"
                  "Apply a theme to a region"
                  [ example "themedControls" "Shared theme and size" themedControls
                    prose
                        "A theme applies to its owning region and its components. This example selects Emerald, larger corners and Small controls; it does not change the surrounding page." ]
              DocumentationSection.create
                  "customization"
                  "Override only what you need"
                  [ example "customRadius" "Custom control radius" customRadius
                    prose
                        "Use ordinary classes and semantic CSS variables for local changes. Edit the installed source when the component structure itself needs to change."
                    prose "Neutral interactive controls paint a translucent background wash without fading their content or replacing their selected color. --fve-hover-wash defaults to black at 5% in light mode and white at 10% in dark mode; --fve-pressed-wash uses 10% and 15%. Override these on the owning region, not the opaque --fve-surface or --fve-surface-hover tokens."
                    code "css" ".quiet-region {\n  --fve-hover-wash: light-dark(rgb(0 0 0 / 0.05), rgb(255 255 255 / 0.10));\n  --fve-pressed-wash: light-dark(rgb(0 0 0 / 0.10), rgb(255 255 255 / 0.15));\n}"
                    p {
                        "Table rows keep an opaque hover fill so sticky cells match. Use "
                        link "/components/table#components-table-hover" "Table’s --fve-table-row-hover override"
                        " for a table-specific color."
                    }
                    p {
                        "For an action-specific color palette, see "
                        link "/components/button" "Button"
                        ". The "
                        link "/components/installation#updating" "update instructions"
                        " explain how local edits are preserved."
                    } ]
              DocumentationSection.create
                  "scoped-overrides"
                  "Scope CSS variables to a region"
                  [ prose "Put overrides on the owning ComponentsTheme region or the specific component. A nested theme resets its own defaults; an explicit component _size or _density can set more-local values. Ordinary inherited overrides never need a new theme or a JavaScript observer."
                    example "scopedTokens" "Scoped light/dark overrides" scopedTokens
                    prose "The F# example uses _style for locality. The equivalent stylesheet can target the same region ID; light-dark() follows that region’s color-scheme, including manual appearance preferences."
                    code "css" "#theming-scoped-controls {\n  --fve-radius-control: 0.75rem;\n  --fve-hover-wash: light-dark(rgb(0 0 0 / 0.07), rgb(255 255 255 / 0.12));\n  --fve-pressed-wash: light-dark(rgb(0 0 0 / 0.12), rgb(255 255 255 / 0.18));\n  --fve-primary-hover: light-dark(#166534, #34d399);\n  --fve-primary-active: light-dark(#14532d, #10b981);\n}" ]
              DocumentationSection.create
                  "css-variables"
                  "CSS-variable reference"
                  [ prose "These are the supported customization variables. Defaults below come from ComponentsTheme.sky with its default Medium controls and Comfortable density, before application overrides. BaseColor controls surfaces, borders and text. PrimaryColor controls the brand values; changing appearance selects the corresponding mode. The catalog itself uses Compact density."
                    prose "Search by variable name, purpose or scope, or filter to theme defaults, action palettes or component overrides. Each variable appears once, with ten results per page."
                    prose "Each of the seven built-in action colors has independently overridable fields. The reference reads the actual palette fallbacks and shared Sky semantic defaults; var(...) defaults follow the owning theme. Neutral, Warning and Info text variables also serve their corresponding semantic controls. Neutral Outline/Ghost actions use the shared background-wash tokens instead of the opaque Soft fills. Color.Custom uses its supplied ColorPalette, rather than these built-in token defaults."
                    ThemeTokens.reference state ]
              DocumentationSection.create
                  "internal-variables"
                  "Internal variables"
                  [ prose "Variables prefixed --fve-internal- are component-managed implementation details. Use the customization variables listed above." ]
              DocumentationSection.create
                  "appearance"
                  "Add an appearance picker"
                  [ code "shell" "dotnet fve add color-mode radio-group --config src/Acme.Components/fve.json"
                    p { "Load "; Html.code { "ColorMode.assets" }; " before your stylesheet. Use the same storage key across pages to share the preference." }
                    code "fsharp" (source "appearanceHead")
                    example "appearancePicker" "Appearance" appearancePicker
                    prose "Choose System to follow your device’s appearance. This preview changes the Docs theme."
                    p {
                        _class "[overflow-wrap:anywhere]"
                        "If your site requires a nonce, use "
                        Html.code { "ColorMode.assetsWithNonce" }
                        " with your "
                        link "/extensions/datastar#content-security-policy" "CSP setup"
                        ". See the "
                        link "/examples/application/profile" "Profile example"
                        " for a working picker."
                    } ]
              DocumentationSection.create
                  "api-reference"
                  "Theme API"
                  [ fveFSharpApiReference {
                        yield! FSharpApiReference.forCategory "theming" (typeof<ButtonBuilder>)
                    } ] ]

    let themingPage registration = themingPageFor (ThemeTokens.select "" "all" 1) registration
