namespace Docs.ComponentPages.NumberInput

open Docs.Common
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open type Html
open Docs.Common.SamplesExamples
open Docs.Common.Gallery
open Docs.Common.Registration

module View =
    let numberInputRegistration = registration "components-number-input" "/components/number-input" "Number Input" "Number Input"

    let boundedNumber =
        fveNumberInput {
            _ariaLabel "Guests"
            _name "guests"
            _attr ("min", "1")
            _attr ("max", "8")
            _value "2"
            _required true
        }

    let decimalNumber =
        fveNumberInput {
            _ariaLabel "Hours"
            _attr ("min", "0")
            _attr ("step", "0.25")
            _value "1.5"
        }

    let lockedNumbers =
        div {
            _class "flex flex-wrap gap-4"
            fveNumberInput { _ariaLabel "Reserved"; _value "4"; _readonly true }
            fveNumberInput { _ariaLabel "Unavailable"; _value "0"; _disabled true }
        }

    let examples () =
        [ sample "number-input-default" "Range" ["boundedNumber"] (centered boundedNumber)
          sample "number-input-step" "Decimal steps" ["decimalNumber"] (centered decimalNumber)
          sample "number-input-locked" "Read-only and disabled" ["lockedNumbers"] (centered lockedNumbers) ]

    let private galleryContent : Content =
        { description = "Type a number or use the buttons and arrow keys. Native min, max and step constraints apply on submission."
          usage = []; sections = []; apiCategory = Some "number-input" }

    let numberInputPage = gallery numberInputRegistration galleryContent (examples ())
