import { test, expect } from '@playwright/test'
import AxeBuilder from '@axe-core/playwright'

test('Table selection publishes caller keys and supports keyboard and select all @cross-browser', async ({ page }) => {
  await page.goto('/components/table')
  const selection = page.locator('#team-member-selection')
  await selection.evaluate(element => {
    element.addEventListener('fve-table-selection-change', event => {
      (window as any).selectedKeys = (event as CustomEvent).detail.keys
    })
  })
  const all = selection.getByRole('checkbox', { name: 'Select all rows on this page' })
  const alex = selection.getByRole('checkbox', { name: 'Select Alex Morgan', exact: true })
  await alex.focus()
  await alex.press('Space')
  await expect(alex).toBeChecked()
  await expect.poll(() => page.evaluate(() => (window as any).selectedKeys)).toEqual(['1'])
  await expect(all).toBeChecked({ indeterminate: true })
  await all.check()
  await expect(selection.locator('tbody input:checked')).toHaveCount(4)
  await all.uncheck()
  await expect(selection.locator('input:checked')).toHaveCount(0)
})

test('financial mobile records keep select-all visible and align row selection with its identity', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 1000 })
  await page.goto('/examples/application/transactions')
  await page.locator('html').evaluate(element => element.style.fontSize = '200%')
  const table = page.getByRole('table', { name: 'Transactions', exact: true })
  const heading = table.locator('thead .fve-table-selection')
  expect((await heading.boundingBox())!.width).toBeGreaterThanOrEqual(28)
  const row = table.locator('tbody tr').first()
  const selection = (await row.locator('.fve-table-selection').boundingBox())!
  const identity = (await row.getByRole('rowheader').boundingBox())!
  expect(Math.abs(selection.y + selection.height / 2 - identity.y - identity.height / 2)).toBeLessThanOrEqual(2)
  const all = table.getByRole('checkbox', { name: 'Select all rows on this page', exact: true })
  await all.check()
  await expect(table.locator('tbody input:checked')).toHaveCount(await table.locator('tbody tr').count())
  await all.uncheck()
  await expect(table.locator('tbody input:checked')).toHaveCount(0)
})

test('account roots link to real details and internal transfers net to zero @cross-browser', async ({ page, request }) => {
  await page.goto('/examples/application/accounts')
  const table = page.getByRole('table', { name: 'Account hierarchy', exact: true })
  const root = table.getByRole('row', { name: /Expand Assets/ })
  await expect(root.getByRole('cell', { name: '$0.00', exact: true })).toBeVisible()
  await expect(root.getByRole('cell', { name: '$36,616.00', exact: true })).toBeVisible()
  const child = table.getByRole('link', { name: 'Operating checking', exact: true })
  await expect(child).toBeHidden()
  await root.getByRole('button', { name: 'Expand Assets', exact: true }).click()
  await expect(child).toBeVisible()
  await table.getByRole('link', { name: 'Assets', exact: true }).click()
  await expect(page.getByRole('heading', { name: 'Assets', level: 1, exact: true })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Edit account', exact: true })).toHaveCount(0)
  await page.getByRole('link', { name: 'Create child', exact: true }).click()
  const editor = page.getByRole('dialog', { name: 'Create account', exact: true })
  const parent = editor.getByRole('combobox', { name: 'Parent account', exact: true })
  await expect(parent).toHaveValue('Assets')
  await parent.fill('sav')
  await expect(editor.getByRole('option', { name: 'Savings', exact: true })).toBeVisible()
  await parent.press('Escape')
  await expect(parent).toHaveValue('Assets')
  await editor.getByRole('link', { name: 'Cancel', exact: true }).click()
  await expect(editor).toBeHidden()
  expect((await request.get('/examples/application/accounts/1/edit')).status()).toBe(404)
  expect((await request.get('/examples/application/accounts/1/delete')).status()).toBe(404)

  await page.goto('/examples/application/accounts/1?startDate=2026-07-10&endDate=2026-07-10')
  const transfer = page.getByRole('table', { name: 'Assets transactions', exact: true }).getByRole('row', { name: /Savings transfer/ })
  await expect(transfer).toHaveCount(1)
  await expect(transfer.getByRole('cell', { name: '$0.00', exact: true })).toBeVisible()
  await transfer.getByRole('link', { name: 'Savings transfer', exact: true }).click()
  await expect(page.getByRole('heading', { name: 'Savings transfer', level: 1, exact: true })).toBeVisible()
  const details = page.getByRole('region', { name: 'Details', exact: true })
  await expect(details.getByRole('link', { name: 'Tax reserve', exact: true })).toBeVisible()
  await expect(details.getByRole('link', { name: 'Savings', exact: true })).toBeVisible()
  await expect(details.getByRole('definition').filter({ hasText: '$500.00' })).toBeVisible()
})

test('financial table preserves native selection while recomposing into accessible mobile records', async ({ page }) => {
  await page.setViewportSize({ width: 1440, height: 1000 })
  await page.goto('/examples/application/accounts')
  await page.getByRole('button', { name: 'Expand Expenses', exact: true }).click()
  const table = page.getByRole('table', { name: 'Account hierarchy', exact: true })
  const selected = table.getByRole('checkbox', { name: 'Select Unassigned expense', exact: true })
  await selected.check()
  await expect(selected).toHaveAttribute('value', '105')
  const identity = await selected.elementHandle()
  await page.setViewportSize({ width: 390, height: 1000 })
  await page.locator('html').evaluate(el => el.style.fontSize = '200%')
  await expect(selected).toBeChecked()
  expect(await selected.evaluate((element, original) => element === original, identity)).toBe(true)
  const row = table.getByRole('row').filter({ has: page.getByRole('checkbox', { name: 'Select Unassigned expense', exact: true }) })
  await expect(row.getByRole('rowheader')).toContainText('Unassigned expense')
  await selected.scrollIntoViewIfNeeded()
  const label = row.locator('label')
  const target = await label.boundingBox()
  expect(target!.width).toBeGreaterThanOrEqual(24)
  expect(target!.height).toBeGreaterThanOrEqual(24)
  await label.click()
  await expect(selected).not.toBeChecked()
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
  expect((await new AxeBuilder({ page }).include('[data-fve-table]').analyze()).violations).toEqual([])
})

test('active search keeps focus, filters and one history entry on both collections @cross-browser', async ({ page }) => {
  const cases = [
    { kind: 'accounts', context: 'accountType=Asset&filters=accountType&sort=balance-asc', query: 'checking', match: 'Operating checking', other: 'Savings' },
    { kind: 'transactions', context: 'status=verified&filters=status&sort=date-asc', query: 'hosting', match: 'Cloud hosting', other: 'Client payment' },
  ]
  for (const { kind, context, query, match, other } of cases) {
    const path = `/examples/application/${kind}`
    await page.goto(`${path}?${context}`)
    const historyLength = await page.evaluate(() => history.length)
    const search = page.getByRole('searchbox', { name: `Search ${kind}`, exact: true })
    const result = page.getByRole('link', { name: match, exact: true })
    const excluded = page.getByRole('link', { name: other, exact: true })
    await expect(excluded).toBeVisible()

    // Insert a letter in the middle so a caret jump to the end is detectable.
    await search.fill(query.slice(0, 2) + query.slice(3))
    await search.evaluate(el => (el as HTMLInputElement).setSelectionRange(2, 2))
    await page.keyboard.insertText(query[2])
    await expect(page).toHaveURL(url => url.searchParams.get('search') === query)
    await expect(result).toBeVisible()
    await expect(excluded).toHaveCount(0)
    await expect(search).toBeFocused()
    expect(await search.evaluate(el => (el as HTMLInputElement).selectionStart)).toBe(3)
    for (const [key, value] of new URLSearchParams(context)) {
      expect(new URL(page.url()).searchParams.get(key)).toBe(value)
    }

    await search.fill('xyzzy')
    await search.press('Enter')
    await expect(page.getByText(`No matching ${kind}`, { exact: true })).toBeVisible()
    await expect(page.getByRole('status').filter({ hasText: `Matching ${kind}: 0` })).toBeAttached()
    await page.getByRole('button', { name: `Clear Search ${kind}`, exact: true }).click()
    await expect(excluded).toBeVisible()
    await expect(search).toBeFocused()
    await expect(page).toHaveURL(url => url.searchParams.get('search') === '')
    expect(await page.evaluate(() => history.length)).toBe(historyLength)
  }
})

test('active search cancels an older response as soon as typing resumes @cross-browser', async ({ page }) => {
  await page.goto('/examples/application/transactions')
  const search = page.getByRole('searchbox', { name: 'Search transactions', exact: true })
  const isOlder = (url: URL) => url.pathname.endsWith('/transactions') && url.searchParams.get('search') === 'Client'
  let ready!: () => void, release!: () => void, done!: () => void
  const olderReady = new Promise<void>(resolve => ready = resolve)
  const holdOlder = new Promise<void>(resolve => release = resolve)
  const olderDone = new Promise<void>(resolve => done = resolve)
  await page.route(isOlder, async route => {
    const response = await route.fetch()
    ready()
    await holdOlder
    try { await route.fulfill({ response }) } catch { /* The client has aborted the held request. */ }
    finally { done() }
  })
  await search.fill('Client')
  await olderReady
  const cancelled = page.waitForEvent('requestfailed', request => isOlder(new URL(request.url())))
  await search.fill('Cloud')
  release()
  await cancelled
  await olderDone
  await expect(page).toHaveURL(url => url.searchParams.get('search') === 'Cloud')
  await expect(page.getByRole('link', { name: 'Cloud hosting', exact: true })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Client payment', exact: true })).toHaveCount(0)
  await expect(search).toHaveValue('Cloud')
})

test('financial collection filters and selection commands preserve public URL context', async ({ page }) => {
  await page.goto('/examples/application/accounts?search=checking')
  const search = page.getByRole('searchbox', { name: 'Search accounts', exact: true })
  await expect(search).toHaveValue('checking')
  await expect(page.locator('[data-ledger-collection-toolbar]')).toHaveCSS('border-bottom-width', '0px')
  const headings = page.getByRole('table', { name: 'Account hierarchy', exact: true }).locator('thead tr')
  await expect(headings).toHaveCSS('border-top-width', '0px')
  await expect(headings).toHaveCSS('border-bottom-width', '1px')
  await expect(page.getByRole('button', { name: 'Delete selected', exact: true })).toBeHidden()
  await page.getByRole('button', { name: 'Add filter', exact: true }).click()
  await page.getByRole('menuitem', { name: 'Type', exact: true }).click()
  const typeFilter = page.getByRole('group', { name: 'Type filter', exact: true })
  const trigger = typeFilter.getByRole('button', { name: 'Type filter values', exact: true })
  await expect(trigger).toHaveAttribute('aria-expanded', 'true')
  for (const corner of ['border-top-left-radius', 'border-top-right-radius', 'border-bottom-left-radius', 'border-bottom-right-radius']) {
    await expect(trigger).toHaveCSS(corner, '0px')
  }
  await expect(trigger).toHaveCSS('border-inline-start-width', '0px')
  const removeFilter = typeFilter.getByRole('button', { name: 'Remove Type filter', exact: true })
  await expect(removeFilter).toHaveCSS('border-top-left-radius', '0px')
  await expect(removeFilter).toHaveCSS('border-inline-start-width', '0px')
  await expect(typeFilter.getByRole('menuitemcheckbox', { name: 'Asset', exact: true })).toHaveAttribute('aria-checked', 'false')
  await typeFilter.getByRole('menuitemcheckbox', { name: 'Asset', exact: true }).click()
  await expect.poll(() => new URL(page.url()).searchParams.get('accountType')).toBe('Asset')
  await expect(search).toHaveValue('checking')
  await expect(typeFilter.getByRole('menuitemcheckbox', { name: 'Asset', exact: true })).toBeFocused()
  await page.keyboard.press('Escape')
  const selected = page.getByRole('checkbox', { name: 'Select Operating checking', exact: true })
  await selected.check()
  await expect(page.locator('[data-ledger-selection-toolbar]')).toContainText('1 selected')
  await expect(search).toBeHidden()
  await expect(trigger).toBeVisible()
  await page.getByRole('button', { name: 'Clear selection', exact: true }).click()
  await expect(search).toBeFocused()
  await expect(selected).not.toBeChecked()
  await page.getByRole('link', { name: 'Clear all', exact: true }).click()
  await expect(search).toHaveValue('checking')
  await expect(typeFilter).toHaveCount(0)
  await page.getByRole('columnheader').getByRole('link', { name: 'Balance', exact: true }).click()
  await expect.poll(() => new URL(page.url()).searchParams.get('sort')).toBe('balance-asc')
  await selected.check()
  await page.getByRole('button', { name: 'Delete selected', exact: true }).click()
  const confirmation = page.getByRole('dialog', { name: 'Delete 1 account?', exact: true })
  await expect(confirmation).toBeVisible()
  await expect(confirmation.getByRole('button', { name: 'Delete', exact: true })).toBeDisabled()
  expect(new URL(page.url()).searchParams.get('search')).toBe('checking')
  expect(new URL(page.url()).searchParams.get('sort')).toBe('balance-asc')
  await confirmation.getByRole('button', { name: 'Cancel', exact: true }).click()
  await expect(confirmation).toBeHidden()
  await expect(selected).toBeChecked()
})
