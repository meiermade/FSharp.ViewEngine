import { test, expect } from '../fixture'

// A URL or content assertion alone also passes on a full document navigation.
for (const [title, path, destination, selector] of [
  ['Button search', '/components/button', '/components/icon', '#components-button-form-panel-preview button[type=submit]'],
  ['Calendar view', '/components/day-calendar', '/components/week-calendar', '#components-day-calendar-controls-panel-preview a[href^="/components/week-calendar"]'],
  ['Transaction deletion', '/examples/application/transactions/203/delete', '/examples/application/transactions', 'button[form="template-delete-record-form"]'],
] as const) {
  test(`${title} morphs the destination without replacing the document`, async ({ page }) => {
    await page.goto(path)
    const initialDocument = await page.evaluateHandle(() => document)
    const requested = page.waitForRequest(request => request.headers()['datastar-request'] === 'true' &&
      new URL(request.url()).pathname === (path.endsWith('/delete') ? path : destination))
    await page.locator(selector).first().click()
    await requested
    await expect(page).toHaveURL(url => url.pathname === destination)
    expect(await initialDocument.evaluate(initial => initial === document)).toBe(true)
    if (destination === '/components/icon') await expect(page.locator('#icon-search')).toHaveValue('Arrow')
    if (path.endsWith('/delete')) await expect(page.locator('[data-fve-notification]')).toContainText('deleted')
  })
}

test('Drawer validates and confirms a save without navigating', async ({ page }) => {
  await page.goto('/components/drawer')
  const initialDocument = await page.evaluateHandle(() => document)
  const trigger = page.getByRole('button', {name: 'Edit item', exact: true})
  await trigger.click()
  const drawer = page.locator('#item-editor-drawer')
  const name = drawer.locator('#item-editor-name')
  const save = drawer.getByRole('button', {name: 'Save changes'})
  await name.fill('   ')
  await save.click()
  await expect(drawer.getByRole('alert')).toHaveText('Enter an item name.')
  await expect(name).toBeFocused()
  await name.fill('Updated notes')
  await save.click()
  await expect(drawer).toBeHidden()
  await expect(trigger).toBeFocused()
  await expect(page.locator('#item-editor-result')).toContainText('Updated notes')
  await expect(page).toHaveURL(/\/components\/drawer$/)
  expect(await initialDocument.evaluate(initial => initial === document)).toBe(true)
})
