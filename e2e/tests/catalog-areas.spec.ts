import { expect, test } from '@playwright/test'
import AxeBuilder from '@axe-core/playwright'

const crossBrowser = { tag: '@cross-browser' }

test('directory links keep Docs mounted and example shortcuts open a new tab', crossBrowser, async ({ page }) => {
  await page.goto('/')
  const nav = page.locator('#side-nav')
  const origin = await page.evaluate(() => performance.timeOrigin)
  await nav.getByRole('link', { name: 'Integrations', exact: true }).click()
  await expect(page).toHaveURL('/integrations')
  const cards = page.locator('main a:has(img[src^="/images/integrations/"])')
  await expect(cards).toHaveCount(6)
  await cards.filter({ hasText: 'Datastar Pro' }).click()
  await expect(page).toHaveURL('/extensions/datastar-pro')
  await page.goBack()
  await expect(page).toHaveURL('/integrations')
  await nav.getByLabel('Toggle Examples section', { exact: true }).click()
  const shortcuts = nav.locator('a[href^="/examples/"][target="_blank"]')
  await expect(shortcuts).toHaveCount(6)
  const documentation = nav.getByRole('link', { name: 'Documentation', exact: true })
  await expect(documentation).toHaveAccessibleDescription('Opens in a new tab')
  await expect(documentation.locator('svg')).toBeVisible()
  const [example] = await Promise.all([page.waitForEvent('popup'), documentation.click()])
  await expect(example).toHaveURL('/examples/documentation')
  await example.close()
  await expect(page).toHaveURL('/integrations')
  expect(await page.evaluate(() => performance.timeOrigin)).toBe(origin)
})

test('flat component catalog supports Datastar navigation and history', crossBrowser, async ({ page }) => {
  const errors: string[] = []
  page.on('pageerror', error => errors.push(error.message))
  await page.goto('/components')
  const cards = page.locator('#page-content section')
  for (const [name, path] of [['Button', '/components/button'], ['Page top bar', '/components/page-top-bar'], ['Field group', '/components/field-group']]) {
    await expect(cards.locator(`a[href="${path}"]`)).toHaveAccessibleName(new RegExp(`^${name} `))
  }
  await expect(cards.locator('a[href="/components/primitives"], a[href="/components/application"], a[href="/docs"]')).toHaveCount(0)
  const sidebar = await page.locator('#side-nav [data-fve-side-nav-content]').elementHandle()
  await sidebar!.evaluate(node => { node.setAttribute('data-test-sidebar-identity', 'before-navigation') })
  const destination = page.waitForResponse(response => response.request().headers()['datastar-request'] === 'true' && new URL(response.url()).pathname === '/components/button')
  await cards.locator('a[href="/components/button"]').click()
  expect((await destination).headers()['content-type']).toContain('text/event-stream')
  await expect(page.getByRole('heading', { name: 'Button', level: 1, exact: true })).toBeVisible()
  expect(await sidebar!.evaluate(node => node === document.querySelector('#side-nav [data-fve-side-nav-content]'))).toBe(true)
  await page.goBack()
  await expect(page).toHaveURL('/components')
  await expect(cards.locator('a[href="/components/button"]')).toBeVisible()
  expect(errors).toEqual([])
})

test('search reaches a dedicated component and Examples exposes the Geldos experiences', crossBrowser, async ({ page }) => {
  await page.goto('/components')
  await page.getByRole('button', { name: 'Search documentation', exact: true }).click()
  const dialog = page.getByRole('dialog', { name: 'Search documentation', exact: true })
  await dialog.getByRole('combobox').fill('Page top bar')
  const result = dialog.locator('[data-fve-command-item][href="/components/page-top-bar"]')
  await expect(result).toBeVisible()
  await result.focus()
  await page.keyboard.press('Enter')
  await expect(page.getByRole('heading', { name: 'Page top bar', level: 1, exact: true })).toBeVisible()
  await page.getByRole('link', { name: 'Examples', exact: true }).click()
  const cards = page.locator('a[data-example-template]')
  await expect(cards).toHaveCount(6)
  for (const path of ['/examples/marketing', '/examples/ecommerce', '/examples/presentation', '/examples/application', '/examples/specification', '/examples/documentation']) {
    await expect(cards.and(page.locator(`a[href="${path}"]`))).toBeVisible()
  }
  const presentation = cards.and(page.locator('a[href="/examples/presentation"]'))
  await expect(presentation).toHaveAttribute('target', '_blank')
  const popupPromise = page.waitForEvent('popup')
  await presentation.click()
  const popup = await popupPromise
  await expect(popup.getByRole('heading', { name: 'Geldos · Product overview', exact: true })).toBeVisible()
  await expect(popup.getByRole('link', { name: 'View example source on GitHub' })).toHaveAttribute('href', /^https:\/\/github\.com\/meiermade\/FSharp\.ViewEngine/)
  await expect(popup.getByRole('link', { name: 'Application', exact: true })).toHaveAttribute('href', '/examples/application')
  await popup.close()
})

test('example previews follow Docs appearance rather than OS or example preferences', crossBrowser, async ({ page }) => {
  await page.goto('/examples')
  await page.evaluate(async () => {
    await document.fonts.ready
    localStorage.setItem('financial-example-appearance', 'light')
  })
  const cards = page.locator('a[data-example-template]')
  await expect(cards).toHaveCount(6)
  const dimensions = new Map<string, { width: number, height: number }>()
  for (const [os, mode] of [['light', 'dark'], ['dark', 'light'], ['light', 'dark']] as const) {
    await page.emulateMedia({ colorScheme: os })
    await page.evaluate(mode => (window as any).fveColorMode.set(mode), mode)
    for (const card of await cards.all()) {
      const name = (await card.getAttribute('href'))!.split('/').pop()!
      const image = card.getByRole('img')
      await expect(image).toHaveCount(1)
      await expect(image).toHaveAttribute('src', `/images/examples/${name}${mode === 'dark' ? '-dark' : ''}.png`)
      await expect.poll(() => image.evaluate((el: HTMLImageElement) => el.complete && el.naturalWidth === 1200 && el.naturalHeight === 800)).toBe(true)
      const box = (await image.boundingBox())!
      const current = { width: box.width, height: box.height }
      if (dimensions.has(name)) expect(current).toEqual(dimensions.get(name))
      dimensions.set(name, current)
    }
  }
})

test('component and example indexes reflow with narrow enlarged text', async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 960 })
  for (const path of ['/components', '/integrations', '/core-concepts', '/examples']) {
    await page.goto(path)
    await page.evaluate(() => {
      document.documentElement.classList.add('dark')
      document.documentElement.style.fontSize = '200%'
    })
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(1)
    expect((await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa']).analyze()).violations).toEqual([])
  }
  await page.getByRole('button', { name: 'Open navigation', exact: true }).click()
  await expect(page.getByRole('link', { name: 'Examples', exact: true })).toBeVisible()
  await page.keyboard.press('Escape')
  await expect(page.getByRole('button', { name: 'Open navigation', exact: true })).toBeFocused()
})
