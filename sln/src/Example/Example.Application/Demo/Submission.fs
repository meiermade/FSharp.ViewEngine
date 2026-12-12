namespace Example.Application.Web.Demo

open Example.UI.Views.Model

/// Response-only form outcome; private drafts never become URL or session values.
type Submission =
    { state: string
      selection: string list
      draft: EditorDraft option
      destination: ApplicationPage option
      updated: (Example.UI.Views.ViewData.Records * CollectionNotification option) option }

module Submission =
    let result state =
        { state = state; selection = []; draft = None; destination = None; updated = None }
