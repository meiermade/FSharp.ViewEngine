namespace Docs.ComponentPages.Input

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
open Docs.ComponentPages.Button.View
open Docs.Common.SharedExamples
open Docs.Common.SamplesExamples
open Docs.Common.Gallery

open Docs.Common.Registration

module View =
    let inputRegistration =
        registration "components-input" "/components/input" "Input" "Input"

    let labelledInput =
        fveField {
            fveLabel {
                _for "exampleEmail"
                "Email"
            }

            fveInput {
                _id "exampleEmail"
                _name "exampleEmail"
            }
        }

    let nativeValidationAttributes key initiallyShown (message: string) =
        let checkedState = "$" + key + "_checked"
        let error = "$" + key + "_error"
        let refresh = error + " = el.validity.valid ? '' : " + System.Text.Json.JsonSerializer.Serialize(message)
        let validate = checkedState + " = true; " + refresh
        [ _attr ("data-signals__root__ifmissing", $"{{{key}_checked: false, {key}_error: ''}}")
          _dataOn ("blur", validate)
          _dataOn ("input", $"if ({checkedState}) {{ {refresh} }}")
          _dataOn ("invalid", validate)
          _dataOn ("reset", ["window"], $"if (evt.target === el.form) queueMicrotask(() => {{ if (!evt.defaultPrevented) {{ {checkedState} = false; {error} = ''; }} }})")
          _dataAttr ("aria-invalid", error + " ? 'true' : null")
          if initiallyShown then _dataInit validate ]

    let requiredInput =
        fveField {
            fveLabel { _for "requiredEmail"; "Email (required)" }
            fveInput {
                _id "requiredEmail"
                _name "requiredEmail"
                _type InputType.Email
                _required true
                _ariaDescribedby "required-email-help"
                yield! nativeValidationAttributes "_required_email" false "Enter a valid email address."
                _dataAttr ("aria-describedby", "$_required_email_error ? 'required-email-help required-email-error' : 'required-email-help'")
            }
            fveFieldDescription {
                _id "required-email-help"
                "Leave the field to check it. Correcting the email clears the error as you type."
            }
            fveFieldError {
                _id "required-email-error"
                _style "display:none"
                _dataShow "$_required_email_error"
                _dataText "$_required_email_error"
            }
        }

    let optionalInput =
        fveField {
            fveLabel {
                _for "company"
                "Company (optional)"
            }

            fveInput {
                _id "company"
                _name "company"
                _autocomplete "organization"
            }
        }

    let invalidInput =
        fveField {
            fveLabel { _for "invalidEmail"; "Email" }
            fveInput {
                _id "invalidEmail"
                _name "invalidEmail"
                _type InputType.Email
                _value "not-an-email"
                yield! nativeValidationAttributes "_invalid_email" true "Enter a valid email address."
                _dataAttr ("aria-describedby", "$_invalid_email_error ? 'invalidEmail-validation' : null")
            }
            fveFieldError {
                _id "invalidEmail-validation"
                _style "display:none"
                _dataShow "$_invalid_email_error"
                _dataText "$_invalid_email_error"
            }
        }

    let disabledInput =
        fveField {
            fveLabel {
                _for "disabledEmail"
                "Disabled email"
            }

            fveInput {

                _name "disabledEmail"
                _value "alex@fve.meiermade.com"
                _disabled true

                _id "disabledEmail"
            }
        }

    let readOnlyInput =
        fveField {
            fveLabel { _for "readOnlyEmail"; "Read-only email" }
            fveInput {
                _id "readOnlyEmail"
                _name "readOnlyEmail"
                _value "alex@fve.meiermade.com"
                _readonly true
            }
        }

    let searchInputExample =
        fveField {
            fveLabel {
                _for "field-search"
                "Search"
            }

            fveInput {

                _name "query"
                _id "field-search"
                _type "search"
                _placeholder "Search…"
                _autocomplete "off"
            }
        }

    let inputSizeExamples =
        div {
            _class "grid gap-4"
            for size, label in [ Size.ExtraSmall, "Extra small"; Size.Small, "Small"; Size.Medium, "Medium"; Size.Large, "Large"; Size.ExtraLarge, "Extra large" ] do
                let id = "size-" + label.ToLowerInvariant().Replace(" ", "-")
                fveField {
                    fveLabel { _for id; label }
                    fveInput { _id id; _size size; _placeholder "Search" }
                }
        }

    let controlSizingFixture =
        div {
            _class "grid min-w-0 gap-6"

            for size, name in [ Size.ExtraSmall, "Extra small"; Size.Small, "Compact"; Size.Medium, "Standard"; Size.Large, "Large"; Size.ExtraLarge, "Extra large" ] do
                let key = name.ToLowerInvariant().Replace(" ", "-")
                div {
                    _class (Size.className size + " flex flex-wrap items-end gap-3")

                    fveField {
                        fveLabel {
                            _for ("sizing-" + key)
                            Html.text (name + " search")
                        }

                        fveInput {
                            _id ("sizing-" + key)
                            _name ("sizing-" + key)
                            _type InputType.Search
                        }
                    }

                    fveField {
                        fveLabel {
                            _for ("sizing-type-" + key)
                            Html.text (name + " type")
                        }

                        fveSelect {
                            _id ("sizing-type-" + key)
                            _name ("sizing-type-" + key)
                            _value "all"

                            fveSelectContent {
                                for value, label, disabled in ([ ("all", "All types", false) ]) do
                                    fveSelectItem {
                                        _value value
                                        _label label
                                        _disabled disabled
                                    }
                            }
                        }
                    }

                    div {
                        _class "flex flex-wrap items-center gap-3"
                        fveButton { Html.text (name + " action") }

                        fveButton {
                            _ariaLabel (name + " refresh")

                            span {
                                _ariaHidden true
                                _class "inline-flex shrink-0"
                                refreshIcon
                            }
                        }
                    }
                }

            div {
                _class (Size.className Size.Small + " flex flex-wrap items-end gap-3")

                fveField {
                    fveLabel {
                        _for "override-search"
                        "Larger search in a compact region"
                    }

                    fveInput {
                        _id "override-search"
                        _name "override-search"
                        _type InputType.Search
                        _size Size.Large
                    }
                }

                fveField {
                    fveLabel {
                        _for "override-type"
                        "Larger type"
                    }

                    fveSelect {
                        _id "override-type"
                        _name "override-type"
                        _value "all"
                        _size Size.Large

                        fveSelectContent {
                            for value, label, disabled in ([ ("all", "All types", false) ]) do
                                fveSelectItem {
                                    _value value
                                    _label label
                                    _disabled disabled
                                }
                        }
                    }
                }

                div {
                    _class "flex flex-wrap items-center gap-3"

                    fveButton {
                        _size Size.Large
                        "Larger action"
                    }

                    fveButton {
                        _size Size.Large
                        _ariaLabel "Larger refresh"

                        span {
                            _ariaHidden true
                            _class "inline-flex shrink-0"
                            refreshIcon
                        }
                    }
                }
            }
        }

    let maskedInputs =
        div {
            _class "grid gap-4"
            fveField {
                fveLabel { _for "masked-password"; "Password" }
                fveInput {
                    _id "masked-password"
                    _name "password"
                    _masked true
                    _autocomplete "current-password"
                    _dataSignals ("_masked_demo_password", "'demo-password'")
                    _dataBind ("_masked_demo_password", ["root"])
                }
            }
            fveField {
                fveLabel { _for "masked-routing-number"; "Routing number" }
                fveInputGroup {
                    fveInput {
                        _id "masked-routing-number"
                        _name "routingNumber"
                        _masked true
                        _inputmode "numeric"
                        _dataSignals ("_masked_routing_number", ["ifmissing"], "'001234567'")
                        _dataBind ("_masked_routing_number", ["root"])
                        _required true
                    }
                }
            }
        }

    let streetInput =
        fveField {
            fveLabel { _for "street-address"; "Street address" }
            fveInput {
                _id "street-address"
                _name "street"
                _placeholder "Start typing an address"
                _dataOn ("fve-input-suggestion", "document.getElementById('address-city').value = evt.detail.option.dataset.city")
                fveInputSuggestions {
                    for street, city in [ "12 Main Street", "Boston"; "18 Main Street", "Cambridge"; "24 Park Avenue", "Somerville" ] do
                        fveInputSuggestion {
                            _value street
                            _label (street + ", " + city)
                            _data ("city", city)
                            strong { street }
                            span { _class "block text-sm text-[var(--fve-muted-text)]"; city }
                        }
                    fveInputSuggestionsFooter { "Sample addresses · Massachusetts" }
                }
            }
        }

    let addressExample =
        form {
            _class "grid gap-4"
            streetInput
            fveField {
                fveLabel { _for "address-city"; "City" }
                fveInput { _id "address-city"; _name "city" }
            }
            fveButton { _type "reset"; _variant ButtonVariant.Outline; "Reset address" }
        }

    let addressResults (session:Guid) (query:string) (results:(string * string) list option) =
        fveInputSuggestions {
            _id "address-suggestions"
            _query query
            if results.IsNone then _error "Suggestions unavailable. Enter your address manually."
            for placeId, description in results |> Option.defaultValue [] |> List.distinctBy snd do
                fveInputSuggestion {
                    _value description
                    _data ("place-id", placeId)
                    Html.text description
                }
            fveInputSuggestionsHeader {
                _class (if results |> Option.exists (not << List.isEmpty) then "flex items-center justify-end gap-[10px]" else "hidden")
                input { _type "hidden"; _name "session"; _value (string session) }
                "Powered by"
                // Official assets: https://developers.google.com/maps/documentation/places/web-service/policies#logo-attribution-variations
                for variant, visibility in [ "DarkGray", "dark:hidden"; "White", "hidden dark:block" ] do
                    img {
                        _src ($"/images/integrations/GoogleMaps_Logo_{variant}.svg")
                        _alt "Google Maps"; Html._width "87"; Html._height "16"
                        _class ("shrink-0 " + visibility)
                    }
            }
        }

    let addressPost path payload =
        $"@post('/components/input/{path}', {{payload:{payload}, requestCancellation:el.form.request = new AbortController(), retry:'never'}})"

    let addressStatus message =
        output { _id "address-status"; _class "text-sm text-[var(--fve-muted-text)]"; Html.text message }

    let googleAddress street city state zip status =
        let search = addressPost "places" "{query:el.value, session:el.form.elements.session?.value}"
        let select = addressPost "place" "{session:el.form.elements.session.value, place:evt.detail.option.dataset.placeId}"
        form {
            _id "google-address"
            _class "grid gap-4"
            _dataOn ("submit", "evt.preventDefault()")
            fveField {
                fveLabel { _for "google-street"; "Street address" }
                fveInput {
                    _id "google-street"; _name "street"; _maxlength 160; _filter false
                    _placeholder "Type a US address"
                    _value street
                    _dataOn ("input", "el.form.request?.abort()")
                    _dataOn ("input", ["debounce.300ms"],
                        $"if ((evt.isTrusted || evt.inputType !== 'insertReplacementText') && el.matches(':focus') && el.value.trim().length >= 3) {{ {search} }}")
                    _dataOn ("fve-input-suggestion", select)
                    fveInputSuggestions { _id "address-suggestions"; _query "" }
                }
            }
            fveField {
                fveLabel { _for "google-unit"; "Apartment or suite" }
                fveInput { _id "google-unit"; _name "unit"; _dataIgnoreMorph }
            }
            for key, label, value in [ "city", "City", city; "state", "State", state; "zip", "ZIP code", zip ] do
                fveField {
                    fveLabel { _for ("google-" + key); Html.text label }
                    fveInput { _id ("google-" + key); _name key; _value value }
                }
            addressStatus status
        }

    let private remoteSuggestions () =
        let example =
            sample "input-suggestions-remote" "Remote suggestions"
                [ "addressResults"; "addressPost"; "addressStatus"; "googleAddress" ] (fieldSurface (googleAddress "" "" "" "" ""))
        { example with
            source =
                String.concat "\n\n" [
                    "// View"
                    example.source
                    "// HTTP handlers"
                    "open Giraffe\nopen Microsoft.AspNetCore.Http\nopen System.Text.Json\nopen System.Threading\nopen System.Threading.Tasks"
                    SourceRegion.declarations [ "AddressSearchRequest"; "AddressSelectionRequest"; "addressRoutes" ] sourceText.Value
                    "// Google Places service: register addressRoutes origin Places.lookup Places.details in your Giraffe routes."
                ] }

    let requiredAndOptional =
        div {
            _class "grid w-full min-w-0 gap-5"
            requiredInput
            optionalInput
        }

    let inputStates =
        div {
            _class "grid w-full min-w-0 gap-5"
            disabledInput
            readOnlyInput
        }

    let examples () =
            [ sample "input" "Default" [ "labelledInput" ] (fieldSurface labelledInput)
              sample "input-sizes" "Sizes" [ "inputSizeExamples" ] (fieldSurface inputSizeExamples)
              sample "input-required" "Required and optional" [ "nativeValidationAttributes"; "requiredInput"; "optionalInput"; "requiredAndOptional" ] (fieldSurface requiredAndOptional)
              sample "input-validation" "Validation error" [ "nativeValidationAttributes"; "invalidInput" ] (fieldSurface invalidInput)
              |> note (p { "Show errors on blur or submit. Recheck the value on the server." })
              sample
                  "search-input"
                  "Search"
                  [ "searchInputExample" ]
                  (fieldSurface searchInputExample)
              sample "input-suggestions" "Local suggestions" [ "streetInput"; "addressExample" ] (fieldSurface addressExample)
              |> note (p { "Press Enter to accept the highlighted suggestion or Escape to keep your text." })
              remoteSuggestions ()
              |> note (p { "Request suggestions after three characters. Set "; Html.code { "_filter false" }; " to show server results without filtering them again. Users can still enter their own text." })
              sample "input-masked" "Masked values" [ "maskedInputs" ] (fieldSurface maskedInputs)
              |> note (p { Html.code { "_masked true" }; " hides the text on screen, not the submitted value." })
              sample "input-states" "States" [ "disabledInput"; "readOnlyInput"; "inputStates" ] (fieldSurface inputStates) ]


    let private galleryContent : Content =
        { description = "Enter a single line of text, with optional suggestions."
          usage = [
              p {
                  "Use "; Html.code { "fveField" }; " for labels and validation messages. For icons or actions inside the field, use "
                  fveLink { _href "/components/input-group"; _underline LinkUnderline.Always; "Input Group" }
                  "."
              }
          ]
          sections = []
          apiCategory = Some "input" }

    let inputPage = gallery inputRegistration galleryContent (examples ())

    let inputFixturePage =
        gallery inputRegistration galleryContent
            [ sample "control-sizing" "Size inheritance" [ "refreshIcon"; "controlSizingFixture" ] (detailsSurface controlSizingFixture) ]
