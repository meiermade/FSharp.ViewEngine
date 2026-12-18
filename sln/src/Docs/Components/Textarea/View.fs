namespace Docs.ComponentPages.Textarea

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
open Docs.ComponentPages.Input.View
open Docs.Common.SamplesExamples
open Docs.Common.Gallery

open Docs.Common.Registration

module View =
    let textareaRegistration =
        registration "components-textarea" "/components/textarea" "Textarea" "Textarea"

    let labelledTextarea =
        fveField {
            fveLabel {
                _for "message"
                "Message"
            }

            fveTextarea {
                _id "message"
                _name "message"
            }
        }

    let composerTextarea =
        fveField {
            fveLabel {
                _for "reply"
                _class "sr-only"
                "Message"
            }

            fveTextarea {
                _id "reply"
                _name "reply"
                _rows 1
                _required true
                _placeholder "Write a message…"
            }
        }

    let invalidTextarea =
        fveField {
            fveLabel { _for "invalidMessage"; "Message" }
            fveTextarea {
                _id "invalidMessage"
                _name "invalidMessage"
                _required true
                yield! nativeValidationAttributes "_invalid_message" true "Enter a message before continuing."
                _dataAttr ("aria-describedby", "$_invalid_message_error ? 'invalidMessage-validation' : null")
            }
            fveFieldError {
                _id "invalidMessage-validation"
                _style "display:none"
                _dataShow "$_invalid_message_error"
                _dataText "$_invalid_message_error"
            }
        }

    let editableInstructions =
        fveField {
            fveLabel {
                _for "instructions-editable"
                "Instructions"
            }

            fveTextarea {
                _id "instructions-editable"
                _name "instructions"
                _value "Include the reference number when you reply."
                _maxlength 400
                _ariaDescribedby (String.concat " " [ ("instructions-editable") + "-description" ])
            }

            fveFieldDescription {
                _id ("instructions-editable" + "-description")
                "Maximum 400 characters."
            }
        }

    let readOnlyNotes =
        fveField {
            fveLabel { _for "readOnlyNotes"; "Read-only notes" }
            fveTextarea {
                _id "readOnlyNotes"
                _name "readOnlyNotes"
                _value "Please include reference ITEM-2048."
                _readonly true
            }
        }

    let unavailableNotes =
        fveField {
            fveLabel {
                _for "unavailableNotes"
                "Unavailable notes"
            }

            fveTextarea {
                _id "unavailableNotes"
                _name "unavailableNotes"
                _disabled true
            }
        }

    let textareaStates =
        div {
            _class "grid w-full min-w-0 gap-5"
            readOnlyNotes
            unavailableNotes
        }

    let examples () =
            [ sample "textarea" "Default" [ "labelledTextarea" ] (fieldSurface labelledTextarea)
              sample "textarea-composer" "Visually hidden label" [ "composerTextarea" ] (fieldSurface composerTextarea)
              sample "textarea-help" "With instructions" [ "editableInstructions" ] (fieldSurface editableInstructions)
              sample "textarea-validation" "Validation error" [ "nativeValidationAttributes"; "invalidTextarea" ] (fieldSurface invalidTextarea)
              |> note (p { "Show errors on blur or submit. Recheck the value on the server." })
              sample "textarea-states" "States" [ "readOnlyNotes"; "unavailableNotes"; "textareaStates" ] (fieldSurface textareaStates) ]


    let private galleryContent : Content =
        { description = "Enter multiple lines of text."
          usage = [
              p {
                  "Use "; Html.code { "fveField" }; " for labels and validation messages. For icons or actions inside the field, use "
                  fveLink { _href "/components/input-group"; _underline LinkUnderline.Always; "Input Group" }
                  "."
              }
          ]
          sections = []
          apiCategory = Some "textarea" }

    let textareaPage = gallery textareaRegistration galleryContent (examples ())
