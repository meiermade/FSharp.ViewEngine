import { test, expect } from '@playwright/test'
import AxeBuilder from '@axe-core/playwright'

for (const [surface, route, label] of [
  ['installation', '/components/button', 'Copy code'],
  ['article', '/getting-started/first-view', 'Copy code'],

  ['gallery', '/components/page-top-bar', 'Copy With breadcrumbs code'],
]) {
  test(`${surface} uses the shared copy icon and announces clipboard results @cross-browser`, async ({ page }) => {
    const errors: string[] = []
    page.on('pageerror', error => errors.push(error.message))
    await page.goto(route)
    if (surface === 'gallery') await page.getByRole('tab', { name: 'Code', exact: true }).first().click()
    await page.evaluate(() => {
      Object.defineProperty(navigator, 'clipboard', { configurable: true, value: {
        writeText: async (value: string) => {
          if ((window as any).__denyCopy) throw new Error('Clipboard denied')
          ;(window as any).__copiedSource = value
        },
      } })
    })
    const copy = page.getByRole('button', { name: label, exact: true }).first()
    const icon = (state: string) => copy.locator(`[data-docs-copy-icon="${state}"]`)
    const source = await copy.evaluate(button => button.closest('[data-docs-copyable-code="true"]')!.querySelector('[data-docs-copy-source]')!.textContent)
    await expect(copy).toHaveAttribute('data-fve-hint', label)
    await expect(copy).not.toHaveAttribute('title')
    await expect(copy).toHaveText('')
    await expect(copy).toHaveCSS('width', '32px')
    await expect(copy).toHaveCSS('height', '32px')
    await expect(icon('copy')).toBeVisible()
    await expect(icon('success')).toBeHidden()
    await expect(icon('error')).toBeHidden()
    await copy.focus()
    await page.keyboard.press('Enter')
    await expect(icon('success')).toBeVisible()
    await expect(icon('copy')).toBeHidden()
    await expect(copy.getByRole('status')).toHaveText('Copied')
    await expect(copy).toHaveAttribute('data-fve-hint', 'Copied')
    await expect(copy).toBeFocused()
    expect(await page.evaluate(() => (window as any).__copiedSource)).toBe(source)
    await page.evaluate(() => { (window as any).__denyCopy = true })
    await copy.click()
    await expect(icon('error')).toBeVisible()
    await expect(icon('success')).toBeHidden()
    await expect(copy.getByRole('status')).toHaveText('Copy failed')
    await expect(copy).toHaveAttribute('data-fve-hint', 'Copy failed')
    await expect(copy).toHaveAttribute('data-fve-hint', label)
    await expect(icon('copy')).toBeVisible()
    await expect(copy.getByRole('status')).toHaveText('')
    expect(errors).toEqual([])
  })
}

for (const [width, dark] of [[1440, false], [390, true]] as const) {
  test(`installation copy icons remain accessible at ${width}px`, async ({ page }, testInfo) => {
    await page.setViewportSize({ width, height: 900 })
    await page.emulateMedia({ colorScheme: dark ? 'dark' : 'light' })
    await page.goto('/components/button')
    const installation = page.locator('section').filter({ has: page.getByRole('heading', { name: 'Installation', level: 2, exact: true }) })
    const copies = installation.getByRole('button', { name: 'Copy code', exact: true })
    expect(await copies.count()).toBeGreaterThan(0)
    for (const copy of await copies.all()) await expect(copy).toBeVisible()
    expect((await new AxeBuilder({ page }).include('section#installation').analyze()).violations).toEqual([])
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
    await installation.screenshot({ path: testInfo.outputPath(`installation-copy-${width}.png`) })
  })
}
