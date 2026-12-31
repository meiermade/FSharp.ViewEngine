module Example.Application.Discovery

open Example.UI.Views.Model

let paths =
    [ yield! Marketing.View.paths
      yield! Example.UI.Views.Product.navigation |> List.map fst
      for account in Ledger.Domain.accounts do
          yield applicationUrl (ApplicationPage.Account account.id)
          if not (Ledger.Domain.isRoot account) then
              yield applicationUrl (ApplicationPage.EditAccount account.id)
              yield applicationUrl (ApplicationPage.DeleteAccount account.id)
      for workspace in Ledger.Domain.workspaces do
          yield applicationUrl (ApplicationPage.Workspace workspace.id)
          yield applicationUrl (ApplicationPage.EditWorkspace workspace.id)
      yield applicationUrl ApplicationPage.CreateAccount
      for transaction in Ledger.Domain.transactions do
          yield applicationUrl (ApplicationPage.Transaction transaction.id) ]
    |> List.distinct
