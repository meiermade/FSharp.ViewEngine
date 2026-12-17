namespace Docs.ComponentPages.Combobox

open Docs.Common
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open type Html
open Docs.Common.SamplesExamples
open Docs.Common.Gallery
open Docs.Common.Registration

module View =
    let comboboxRegistration = registration "components-combobox" "/components/combobox" "Combobox" "Combobox"

    let cityCombobox =
        fveCombobox {
            _id "destination-city"; _name "city"; _ariaLabel "Destination city"; _placeholder "Type a city"
            fveComboboxOption { _value "New Orleans" }
            fveComboboxOption { _value "New York" }
            fveComboboxOption { _value "Seattle" }
        }

    let customCombobox =
        fveCombobox {
            _id "shipping-region"; _name "region"; _ariaLabel "Shipping region"; _placeholder "Enter a region"
            fveComboboxOption { _value "NY"; "New York (NY)" }
            fveComboboxOption { _value "WA"; "Washington (WA)" }
        }

    let examples () =
        [ sample "combobox" "Free-form input" ["cityCombobox"] (centered cityCombobox)
          sample "combobox-value" "Custom suggestion labels" ["customCombobox"] (centered customCombobox) ]

    let private galleryContent : Content =
        { description = "Type a value or choose a suggestion. Arrow keys highlight an option, Enter accepts it and Escape keeps your text. For remote results, replace the options inside the listbox identified by the input ID plus -options."
          usage = []; sections = []; apiCategory = Some "combobox" }

    let comboboxPage = gallery comboboxRegistration galleryContent (examples ())
