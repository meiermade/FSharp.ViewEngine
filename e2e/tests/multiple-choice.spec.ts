import { expect, test, type Locator } from '@playwright/test'
import AxeBuilder from '@axe-core/playwright'

const crossBrowser = { tag: '@cross-browser' }

async function values(root: Locator, name: string) {
  return root.evaluate((element, name) => {
    const form = document.createElement('form')
    for (const input of element.querySelectorAll('input[type="hidden"]')) form.append(input.cloneNode(true))
    return new FormData(form).getAll(name)
  }, name)
}

test('nested Select searches collapsed accounts without losing expansion or selecting ancestors', crossBrowser, async ({ page }) => {
  await page.goto('/components/select')
  const root = page.locator('#components-select-nested-panel-preview')
  const input = root.getByRole('combobox', { name: 'Parent account' })
  const tree = root.getByRole('tree')
  const item = (name: string) => tree.getByRole('treeitem', { name, exact: true })
  await input.click()
  const expand = item('Current assets').locator('[data-fve-expand]')
  await expand.hover()
  await expect(item('Current assets')).not.toHaveAttribute('data-active', 'true')
  await expand.click()
  await expect(input).toBeFocused()
  await expect(item('Operating checking')).toBeHidden()
  await expect(item('Assets')).toHaveAttribute('aria-selected', 'false')
  await input.fill('checking')
  await expect(tree.getByRole('treeitem')).toHaveCount(5)
  for (const parent of ['Assets', 'Current assets', 'Reserves']) await expect(item(parent)).toHaveAttribute('aria-expanded', 'true')
  await expect(tree.locator('mark')).toHaveText(['checking', 'checking'])
  expect((await new AxeBuilder({ page }).include('#components-select-nested-panel-preview').analyze()).violations).toEqual([])
  await input.fill('')
  await expect(item('Current assets')).toHaveAttribute('aria-expanded', 'false')
  await expect(item('Reserves')).toHaveAttribute('aria-expanded', 'false')
  expect(await values(root, 'parentAccount')).toEqual([''])
  await input.fill('checking')
  await input.press('ArrowDown')
  await expect(input).toHaveAttribute('aria-activedescendant', (await item('Reserves').getAttribute('id'))!)
  await input.press('ArrowDown')
  await input.press('Enter')
  await expect(input).toHaveValue('Assets / Reserves / Reserve checking')
  expect(await values(root, 'parentAccount')).toEqual(['reserve'])
  await input.click()
  await expect(item('Reserve checking')).toHaveAttribute('aria-selected', 'true')
  await item('Reserves').getByText('Reserves', { exact: true }).click()
  await expect(input).toHaveValue('Assets / Reserves')
  expect(await values(root, 'parentAccount')).toEqual(['reserves'])
  await input.click()
  await expect(item('Liabilities')).toHaveAttribute('aria-disabled', 'true')
  await item('Liabilities').locator('[data-fve-expand]').click()
  await item('Business credit card').click()
  expect(await values(root, 'parentAccount')).toEqual(['card'])
})

test('nested Select can expand a disabled search result by keyboard without losing the query', crossBrowser, async ({ page }) => {
  await page.goto('/components/select')
  const root = page.locator('#components-select-nested-panel-preview')
  const input = root.getByRole('combobox', { name: 'Parent account' })
  const parent = root.getByRole('treeitem', { name: 'Liabilities' })
  const child = root.getByRole('treeitem', { name: 'Business credit card' })
  await input.fill('liab')
  await input.press('ArrowDown')
  await expect(input).toHaveAttribute('aria-activedescendant', (await parent.getAttribute('id'))!)
  await input.press('ArrowLeft')
  expect(await input.evaluate((el: HTMLInputElement) => el.selectionStart)).toBe(3)
  await input.press('Alt+ArrowRight')
  await expect(child).toBeVisible()
  await input.press('Alt+ArrowLeft')
  await expect(child).toBeHidden()
  await input.press('Alt+ArrowRight')
  await input.press('ArrowDown')
  await expect(input).toHaveValue('liab')
  expect(await values(root, 'parentAccount')).toEqual([''])
  await input.press('Enter')
  await expect(input).toHaveValue('Liabilities / Business credit card')
  expect(await values(root, 'parentAccount')).toEqual(['card'])
})

test('nested multiple Select reveals initial choices and selects parents independently', async ({ page }) => {
  await page.goto('/components/select?fixtures=1')
  const root = page.locator('#components-select-nested-multiple-panel-preview')
  const trigger = root.getByRole('button', { name: 'Accounts', exact: true })
  await expect(trigger).toContainText('Assets / Reserves / Savings')
  await trigger.click()
  const tree = root.getByRole('tree')
  const reserves = tree.getByRole('treeitem', { name: 'Reserves', exact: true })
  await expect(tree.getByRole('treeitem', { name: 'Savings' })).toHaveAttribute('aria-selected', 'true')
  await reserves.getByText('Reserves', { exact: true }).click()
  expect(await values(root, 'accounts')).toEqual(['savings', 'reserves'])
  await page.keyboard.press('ArrowLeft')
  await expect(reserves).toHaveAttribute('aria-expanded', 'false')
  await page.keyboard.press('ArrowRight')
  await expect(reserves).toHaveAttribute('aria-expanded', 'true')
  await page.keyboard.press('Enter')
  expect(await values(root, 'accounts')).toEqual(['savings'])
  await expect(tree.getByRole('treeitem', { name: 'Reserve checking' })).toHaveAttribute('aria-selected', 'false')
})

test('multiple Select separates active and selected options and submits ordered repeated values', crossBrowser, async ({ page }) => {
  const errors: string[] = []
  page.on('pageerror', error => errors.push(error.message))
  await page.goto('/components/select?fixtures=1')
  const example = page.locator('#components-select-multiple')
  const trigger = example.getByRole('button', { name: 'Team members', exact: true })
  const list = example.getByRole('listbox', { name: 'Team members', exact: true })
  await trigger.click()
  const selectAll = example.getByRole('button', { name: 'Select all Team members', exact: true })
  const clear = example.getByRole('button', { name: 'Clear Team members', exact: true })
  await expect(clear).toBeDisabled()
  await expect(selectAll).toBeEnabled()
  for (const action of [selectAll, clear]) {
    await expect(action).toHaveCSS('font-size', '12px')
    expect((await action.boundingBox())!.height).toBeGreaterThanOrEqual(32)
  }
  await selectAll.click()
  await expect.poll(() => values(example, 'memberIds')).toEqual(['alex', 'jamie', 'riley', 'taylor'])
  await expect(selectAll).toBeDisabled()
  const option = list.getByRole('option', { name: 'Alex Morgan', exact: true })
  const check = option.locator('[data-fve-select-check]')
  await expect(check).toBeVisible()
  const textEdges = (control: Locator) => control.evaluate(el => {
    const range = document.createRange()
    range.selectNodeContents(el)
    const bounds = range.getBoundingClientRect()
    return { left: bounds.left, right: bounds.right }
  })
  const [allText, clearText, itemText, checkText] = await Promise.all([
    textEdges(selectAll), textEdges(clear), textEdges(option.locator('span').first()), textEdges(check),
  ])
  expect(Math.abs(allText.left - itemText.left)).toBeLessThanOrEqual(0.5)
  expect(Math.abs(clearText.right - checkText.right)).toBeLessThanOrEqual(0.5)
  await clear.click()
  await expect(list).toBeFocused()
  await expect(list).toHaveAttribute('aria-multiselectable', 'true')
  await page.keyboard.press('ArrowDown')
  await page.keyboard.press('Space')
  await expect(list.getByRole('option', { name: 'Alex Morgan' })).toHaveAttribute('aria-selected', 'true')
  await page.keyboard.press('ArrowDown')
  await expect(list.getByRole('option', { name: 'Jamie Lee' })).toHaveAttribute('data-active', 'true')
  await expect(list.getByRole('option', { name: 'Jamie Lee' })).toHaveAttribute('aria-selected', 'false')
  await expect.poll(() => values(example, 'memberIds')).toEqual(['alex'])
  await page.keyboard.press('Space')
  await expect(list).toBeVisible()
  await page.keyboard.press('End')
  await expect(list.getByRole('option', { name: 'Taylor Brooks' })).toHaveAttribute('data-active', 'true')
  await expect(list.getByRole('option', { name: 'Sam Rivera' })).toBeDisabled()
  await page.keyboard.press('Home')
  await expect(list.getByRole('option', { name: 'Alex Morgan' })).toHaveAttribute('data-active', 'true')
  await page.keyboard.press('j')
  await expect(list.getByRole('option', { name: 'Jamie Lee' })).toHaveAttribute('data-active', 'true')
  await page.keyboard.press('Space')
  await expect.poll(() => values(example, 'memberIds')).toEqual(['alex'])
  await page.keyboard.press('Escape')
  await expect(trigger).toBeFocused()
  await expect(list).toBeHidden()
  await trigger.press('Enter')
  await expect(list).toBeFocused()
  await page.keyboard.press('ArrowDown')
  await page.keyboard.press('Tab')
  await expect(list).toBeHidden()
  await expect.poll(() => values(example, 'memberIds')).toEqual(['alex'])
  await trigger.click()
  await expect(clear).toBeEnabled()
  await clear.click()
  await expect(list).toBeFocused()
  await expect.poll(() => values(example, 'memberIds')).toEqual([])
  const selected = page.locator('#components-select-multiple-selected')
  await expect(selected.getByRole('button', { name: 'Assigned members', exact: true })).toContainText('Alex Morgan, Jamie Lee + 1 more')
  await expect.poll(() => values(selected, 'assignedIds')).toEqual(['alex', 'jamie', 'riley'])
  expect((await new AxeBuilder({ page }).include('#components-select-multiple').analyze()).violations).toEqual([])
  expect(errors).toEqual([])
})

test('composed Select children preserve grouped icon items, selection, and focus', crossBrowser, async ({ page }) => {
  await page.goto('/components/select')
  const example = page.locator('#components-select-composed')
  const trigger = example.getByRole('combobox', { name: 'Composed status', exact: true })
  await trigger.click()
  const list = example.getByRole('listbox', { name: 'Composed status', exact: true })
  await expect(example.locator('#composed-status-content')).toBeVisible()
  await expect(list).toBeVisible()
  await expect(trigger).toHaveAttribute('aria-controls', (await list.getAttribute('id'))!)
  await expect(list.getByRole('group', { name: 'Current', exact: true })).toBeVisible()
  await expect(list.getByRole('group', { name: 'Upcoming', exact: true }).getByRole('option')).toHaveCount(2)
  for (const name of ['Active', 'Pending', 'Scheduled']) {
    const option = list.getByRole('option', { name, exact: true })
    await expect(option.locator('svg')).toHaveAttribute('aria-hidden', 'true')
    await expect(option).toContainText(name)
  }
  const accessibility = await new AxeBuilder({ page }).include('#components-select-composed').withTags(['wcag2a', 'wcag2aa']).analyze()
  expect(accessibility.violations).toEqual([])
  await trigger.press('End')
  await trigger.press('Enter')
  await expect(trigger).toHaveText('Scheduled')
  await expect(trigger).toBeFocused()
  await expect.poll(() => values(example, 'composedStatus')).toEqual(['scheduled'])
  await trigger.click()
  await list.getByRole('option', { name: 'Pending', exact: true }).click()
  await expect(trigger).toHaveText('Pending')
  await expect.poll(() => values(example, 'composedStatus')).toEqual(['pending'])
  await expect(trigger).toBeFocused()
})

test('remote Select instances isolate queries and cancel a dismissed search without reopening after Escape', crossBrowser, async ({ page }) => {
  await page.goto('/components/select?fixtures=1')
  const example = page.locator('#components-select-search-isolation')
  const first = example.getByRole('combobox', { name: 'First item', exact: true })
  const second = example.getByRole('combobox', { name: 'Second item', exact: true })
  const firstPopup = example.locator('#fve-select-firstitem-popup')
  const secondPopup = example.locator('#fve-select-seconditem-popup')
  const query = (url: string, key: string, value: string) => {
    const target = new URL(url)
    return target.pathname === '/components/items/search' && JSON.parse(target.searchParams.get('datastar') || '{}')[key] === value
  }
  let releaseFirst!: () => void
  const held = new Promise<void>(resolve => { releaseFirst = resolve })
  await page.route(url => query(url.href, 'firstitem_query', 'proj'), async route => {
    await held
    await route.continue().catch(() => {}) // The input handler may already have aborted it.
  }, { times: 1 })
  try {
    await first.click()
    const firstRequest = page.waitForRequest(request => query(request.url(), 'firstitem_query', 'proj'))
    await first.fill('proj')
    await expect(firstPopup.getByRole('status')).toHaveText('Loading items')
    const pending = await firstRequest
    const cancelled = page.waitForEvent('requestfailed', { predicate: request => request === pending })
    await second.click()
    releaseFirst()
    await cancelled
  } finally {
    releaseFirst()
  }
  const secondRequest = page.waitForRequest(request => query(request.url(), 'seconditem_query', 'shared'))
  await second.fill('shared')
  const outgoing = new URL((await secondRequest).url())
  const signals = JSON.parse(outgoing.searchParams.get('datastar')!)
  expect(signals.seconditem_query).toBe('shared')
  expect(signals).not.toHaveProperty('firstitem_query')
  await secondPopup.getByRole('option', { name: 'Shared files', exact: true }).click()
  await expect.poll(() => values(example, 'seconditem')).toEqual(['102'])
  await expect.poll(() => values(example, 'firstitem')).toEqual([''])
  await first.click()
  await expect(first).toHaveValue('')
  await first.fill('proj')
  await firstPopup.getByRole('option', { name: 'Project notes', exact: true }).click()
  await expect.poll(() => values(example, 'firstitem')).toEqual(['101'])
  await expect.poll(() => values(example, 'seconditem')).toEqual(['102'])
  await first.click()
  await first.fill('arch')
  await first.press('Escape')
  await expect(first).toHaveValue('Project notes')
  // Wait beyond the example's debounce: its delayed action must not reopen the popup.
  await page.waitForTimeout(400)
  await expect(first).toHaveAttribute('aria-expanded', 'false')
  await expect(first).toBeFocused()
})

test('multiple searchable Select filters inline, toggles with Enter, and clears from its popup', crossBrowser, async ({ page }) => {
  const errors: string[] = []
  page.on('pageerror', error => errors.push(error.message))
  await page.goto('/components/select?fixtures=1')
  const example = page.locator('#components-select-search-multiple')
  const input = example.getByRole('combobox', { name: 'Search members', exact: true })
  const list = example.getByRole('listbox', { name: 'Search members', exact: true })
  await expect.poll(() => values(example, 'searchMemberIds')).toEqual(['alex', 'jamie'])
  await input.click()
  const selectAll = example.getByRole('button', { name: 'Select all Search members', exact: true })
  await expect(input).toBeFocused()
  await input.press('Tab')
  await expect(selectAll).toBeFocused()
  await page.keyboard.press('Shift+Tab')
  await expect(input).toBeFocused()
  await expect(input).toHaveValue('')
  await input.fill('Riley')
  await expect(list.getByRole('option', { name: 'Riley Chen' })).toBeVisible()
  await expect(list).toHaveAttribute('aria-multiselectable', 'true')
  await input.press('ArrowDown')
  await input.press('Enter')
  await expect(input).toHaveValue('Riley')
  await expect(input).toBeFocused()
  await expect(list).toBeVisible()
  await expect.poll(() => values(example, 'searchMemberIds')).toEqual(['alex', 'jamie', 'riley'])
  await input.press('Space')
  await expect(input).toHaveValue('Riley ')
  await expect.poll(() => values(example, 'searchMemberIds')).toEqual(['alex', 'jamie', 'riley'])
  await input.press('ArrowDown')
  await input.press('Enter')
  await expect.poll(() => values(example, 'searchMemberIds')).toEqual(['alex', 'jamie'])
  await example.getByRole('button', { name: 'Clear Search Search members', exact: true }).click()
  await expect(input).toHaveValue('')
  await input.press('Backspace')
  await expect.poll(() => values(example, 'searchMemberIds')).toEqual(['alex', 'jamie'])
  await example.getByRole('option', { name: 'Alex Morgan' }).click()
  await expect.poll(() => values(example, 'searchMemberIds')).toEqual(['jamie'])
  await example.getByRole('button', { name: 'Clear Search members', exact: true }).click()
  await expect.poll(() => values(example, 'searchMemberIds')).toEqual([])
  expect((await new AxeBuilder({ page }).include('#components-select-search-multiple').analyze()).violations).toEqual([])
  expect(errors).toEqual([])
})

for (const kind of ['select', 'combobox']) {
  test(`multiple ${kind} validates native POST values and preserves edits through form morphs`, crossBrowser, async ({ page }) => {
    await page.goto('/components/select?fixtures=1')
    const form = page.getByRole('form', { name: kind === 'select' ? 'Project reviewers' : 'Project assignees', exact: true })
    const control = form.getByRole(kind === 'select' ? 'button' : 'combobox', { name: kind === 'select' ? 'Reviewers' : 'Assignees', exact: true })
    const submit = form.getByRole('button', { name: kind === 'select' ? 'Validate reviewers' : 'Validate assignees' })
    await submit.click()
    await expect(form.getByRole('alert')).toHaveText('Choose one to three available members.')
    await expect(control).toHaveAttribute('aria-invalid', 'true')
    await control.click()
    await form.getByRole('option', { name: 'Alex Morgan' }).click()
    await form.getByRole('option', { name: 'Jamie Lee' }).click()
    await control.press('Escape')
    const response = page.waitForResponse(r => new URL(r.url()).pathname === `/components/choices/multiple-${kind}`)
    await submit.click()
    const result = await response
    expect(result.status()).toBe(200)
    const body = result.request().postData()!
    expect(body).toContain('alex')
    expect(body).toContain('jamie')
    const name = kind === 'select' ? 'reviewerIds' : 'assigneeIds'
    expect(result.request().headers()['content-type']).toContain('application/x-www-form-urlencoded')
    expect(new URLSearchParams(body).getAll(name)).toEqual(['alex', 'jamie'])
    await expect(page.locator(`#components-${kind === 'select' ? 'reviewers' : 'assignees'}-result`)).toHaveText('Validated 2 members.')
    await expect(form.getByRole('alert')).toHaveCount(0)
    await expect.poll(() => values(form, name)).toEqual(['alex', 'jamie'])
    await control.click()
    await form.getByRole('option', { name: 'Riley Chen' }).click()
    await form.getByRole('option', { name: 'Taylor Brooks' }).click()
    await control.press('Escape')
    await submit.click()
    await expect(form.getByRole('alert')).toHaveText('Choose one to three available members.')
    await expect.poll(() => values(form, name)).toEqual(['alex', 'jamie', 'riley', 'taylor'])
    expect((await new AxeBuilder({ page }).include(`#components-multiple-${kind}-form-region`).analyze()).violations).toEqual([])
  })
}

for (const remote of [false, true]) {
  test(`${remote ? 'remote' : 'static'} Select all reacts to clearing and changing search without changing selection`, crossBrowser, async ({ page }) => {
    await page.goto('/components/select?fixtures=1')
    const example = page.locator(remote ? '#components-select-search-multiple-remote' : '#components-select-search-multiple')
    const label = remote ? 'Remote members' : 'Search members'
    const input = example.getByRole('combobox', { name: label, exact: true })
    await input.click()
    const all = example.getByRole('button', { name: `${remote ? 'Select all results' : 'Select all'} ${label}`, exact: true })
    await example.getByRole('button', { name: `Clear ${label}`, exact: true }).click()
    await input.fill('Jamie')
    const jamie = example.getByRole('option', { name: 'Jamie Lee', exact: true })
    await expect(jamie).toBeVisible()
    await jamie.click()
    await expect(all).toBeDisabled()
    await example.getByRole('button', { name: `Clear Search ${label}`, exact: true }).click()
    await expect(example.getByRole('option', { name: 'Alex Morgan', exact: true })).toBeVisible()
    await expect(all).toBeEnabled()
    await input.fill('Nobody')
    await expect(example.getByRole('status').filter({ hasText: 'No matching options' })).toBeVisible()
    await expect(all).toBeDisabled()
    await input.fill('Riley')
    await expect(example.getByRole('option', { name: 'Riley Chen', exact: true })).toBeVisible()
    await expect(all).toBeEnabled()
    await all.click()
    await expect.poll(() => values(example, remote ? 'remoteMemberIds' : 'searchMemberIds')).toEqual(['jamie', 'riley'])
    await expect(all).toBeDisabled()
    await example.getByRole('button', { name: `Clear Search ${label}`, exact: true }).click()
    await expect(example.getByRole('option', { name: 'Alex Morgan', exact: true })).toBeVisible()
    await expect(all).toBeEnabled()
    await all.click()
    await expect.poll(() => values(example, remote ? 'remoteMemberIds' : 'searchMemberIds')).toEqual(['jamie', 'riley', 'alex', 'taylor'])
    await expect(all).toBeDisabled()
  })
}

test('remote multiple searchable Select retains selected labels across result, empty, error, and retry morphs', crossBrowser, async ({ page }) => {
  const errors: string[] = []
  page.on('pageerror', error => errors.push(error.message))
  await page.goto('/components/select?fixtures=1')
  const example = page.locator('#components-select-search-multiple-remote')
  const input = example.getByRole('combobox', { name: 'Remote members', exact: true })
  await input.click()
  const selectAll = example.getByRole('button', { name: 'Select all results Remote members', exact: true })
  await input.fill('Jamie')
  await expect(example.getByRole('option', { name: 'Jamie Lee' })).toBeVisible()
  await selectAll.click()
  await expect.poll(() => values(example, 'remoteMemberIds')).toEqual(['alex', 'jamie'])
  await expect(example.getByRole('button', { name: 'Clear Remote members', exact: true })).toBeEnabled()
  await input.fill('Nobody')
  await expect(example.getByRole('status').filter({ hasText: 'No matching options' })).toBeVisible()
  await expect.poll(() => values(example, 'remoteMemberIds')).toEqual(['alex', 'jamie'])
  await input.fill('error')
  await expect(example.getByRole('alert')).toHaveText('Members could not be loaded.')
  await example.getByRole('button', { name: 'Retry', exact: true }).click()
  await expect(example.getByRole('option', { name: 'Riley Chen' })).toBeVisible()
  await expect(example.getByRole('status').filter({ hasText: 'No matching options' })).toBeHidden()
  await expect(input).toBeFocused()
  await example.getByRole('option', { name: 'Riley Chen' }).click()
  await expect.poll(() => values(example, 'remoteMemberIds')).toEqual(['alex', 'jamie', 'riley'])
  expect(errors).toEqual([])
})

test('remote multiple searchable Select cancels stale results immediately and preserves current selection', crossBrowser, async ({ page }) => {
  const errors: string[] = []
  page.on('pageerror', error => errors.push(error.message))
  let release!: () => void
  const gate = new Promise<void>(resolve => { release = resolve })
  let received!: () => void
  const held = new Promise<void>(resolve => { received = resolve })
  let finished!: () => void
  const delivered = new Promise<void>(resolve => { finished = resolve })
  const query = (url: string) => JSON.parse(new URL(url).searchParams.get('datastar') || '{}').components_remote_members_query
  await page.route('**/components/members/search?*', async route => {
    if (query(route.request().url()) !== 'Jamie') return route.continue()
    const response = await route.fetch()
    received()
    await gate
    await route.fulfill({ response })
    finished()
  })
  await page.goto('/components/select?fixtures=1')
  const example = page.locator('#components-select-search-multiple-remote')
  const input = example.getByRole('combobox', { name: 'Remote members', exact: true })
  await input.click()
  await input.fill('Jamie')
  await held
  await expect(input).toHaveAttribute('aria-busy', 'true')
  const aborted = page.waitForEvent('requestfailed', { predicate: request => query(request.url()) === 'Jamie' })
  await input.fill('Riley')
  await aborted
  await example.getByRole('option', { name: 'Riley Chen' }).click()
  release()
  await delivered
  await expect(input).toHaveValue('Riley')
  await expect(input).toBeFocused()
  await expect(example.getByRole('option', { name: 'Jamie Lee' })).toHaveCount(0)
  await expect.poll(() => values(example, 'remoteMemberIds')).toEqual(['alex', 'riley'])
  expect(errors).toEqual([])
})

test('remote whole-field morph preserves query, focus, and selections absent from results', crossBrowser, async ({ page }) => {
  const errors: string[] = []
  page.on('pageerror', error => errors.push(error.message))
  let release!: () => void
  const gate = new Promise<void>(resolve => { release = resolve })
  let received!: () => void
  const held = new Promise<void>(resolve => { received = resolve })
  await page.route('**/components/members/field?*', async route => {
    const response = await route.fetch()
    received()
    await gate
    await route.fulfill({ response })
  })
  await page.goto('/components/select?fixtures=1')
  const example = page.locator('#components-select-search-multiple-remote')
  const input = example.getByRole('combobox', { name: 'Remote members', exact: true })
  await input.click()
  await input.fill('Jamie')
  await example.getByRole('option', { name: 'Jamie Lee' }).click()
  await example.getByRole('button', { name: 'Refresh members' }).click()
  await held
  const response = page.waitForResponse(r => new URL(r.url()).pathname === '/components/members/field')
  release()
  await response
  await input.click()
  await expect(input).toBeFocused()
  await expect(input).toHaveValue('Jamie')
  await expect.poll(() => values(example, 'remoteMemberIds')).toEqual(['alex', 'jamie'])
  await expect(example.getByRole('button', { name: 'Clear Remote members', exact: true })).toBeEnabled()
  await input.click()
  await expect(example.getByRole('option', { name: 'Jamie Lee' })).toHaveAttribute('aria-selected', 'true')
  await expect(example.getByRole('option', { name: 'Alex Morgan' })).toHaveCount(0)
  expect(errors).toEqual([])
})

test('a late remote response cannot update a new document', crossBrowser, async ({ page }) => {
  let release!: () => void
  const gate = new Promise<void>(resolve => { release = resolve })
  let received!: () => void
  const held = new Promise<void>(resolve => { received = resolve })
  let finished!: () => void
  const delivered = new Promise<void>(resolve => { finished = resolve })
  await page.route('**/components/members/search?*', async route => {
    const response = await route.fetch()
    received()
    await gate
    try { await route.fulfill({ response }) }
    catch { /* Native navigation can discard the request before it is fulfilled. */ }
    finally { finished() }
  })
  await page.goto('/components/select?fixtures=1')
  await page.evaluate(() => { (window as any).multipleChoiceSession = 'retained' })
  const input = page.getByRole('combobox', { name: 'Remote members', exact: true })
  await input.click()
  await input.fill('Jamie')
  await held
  try {
    // Navigate without dismissing the input first.
    const destination = await page.goto('/components/select')
    expect(destination?.request().isNavigationRequest()).toBe(true)
  } finally { release() }
  await delivered
  expect(await page.evaluate(() => (window as any).multipleChoiceSession)).toBeUndefined()
  await expect(page.getByRole('combobox', { name: 'Remote members', exact: true })).toHaveCount(0)
})

for (const [width, scale] of [[1440, 1], [390, 1], [320, 2]]) {
  test(`multiple Select modes and composed single Select remain accessible without overflow at ${width}px ${scale}x`, async ({ page }, testInfo) => {
    await page.setViewportSize({ width, height: 1000 })
    await page.goto('/components/select?fixtures=1')
    for (const [id, label, role] of [['components-select-multiple', 'Team members', 'button'], ['components-select-search-multiple', 'Search members', 'combobox'], ['components-select-composed', 'Composed status', 'combobox']] as const) {
      const example = page.locator(`#${id}`)
      for (const dark of [false, true]) {
        await page.evaluate(({ dark, scale }) => {
          document.documentElement.classList.toggle('dark', dark)
          document.documentElement.style.fontSize = `${100 * scale}%`
        }, { dark, scale })
        const control = example.getByRole(role, { name: label, exact: true })
        await control.click()
        await expect(example.getByRole('listbox')).toBeVisible()
        await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(1)
        const list = example.getByRole('listbox')
        expect(await list.evaluate(element => element.scrollWidth - element.clientWidth)).toBeLessThanOrEqual(1)
        const box = (await list.boundingBox())!
        expect(box.x).toBeGreaterThanOrEqual(0)
        expect(box.x + box.width).toBeLessThanOrEqual(width + 1)
        expect((await new AxeBuilder({ page }).include(`#${id}`).analyze()).violations).toEqual([])
        await control.press('Escape')
        await example.scrollIntoViewIfNeeded()
        await page.screenshot({ path: testInfo.outputPath(`${id}-${dark ? 'dark' : 'light'}-${width}-${scale}x.png`) })
      }
    }
  })
}
