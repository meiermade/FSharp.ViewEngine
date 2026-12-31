import { test, expect } from '../fixture'
import type { Locator } from '@playwright/test'

async function expectCenteredIcon(control: Locator, width: number) {
  await expect(control).toHaveCSS('width', `${width}px`)
  await expect(control).toHaveCSS('height', '32px')
  await expect.poll(() => control.evaluate(el => {
    const icon = [...el.querySelectorAll('svg')].find(svg => svg.getBoundingClientRect().width > 0)!
    const button = el.getBoundingClientRect(), bounds = icon.getBoundingClientRect()
    return Math.max(Math.abs(bounds.x + bounds.width / 2 - button.x - button.width / 2), Math.abs(bounds.y + bounds.height / 2 - button.y - button.height / 2))
  })).toBeLessThanOrEqual(0.5)
}

for (const [context, path] of [
  ['catalog', '/components/button'],
  ['Specification', '/examples/specification'],
  ['Docs', '/examples/documentation'],
]) {
  test(`${context} theme selector retains keyboard selection and focus @cross-browser`, async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 900 })
    await page.emulateMedia({ colorScheme: 'light' })
    await page.goto(path)
    const trigger = page.getByRole('button', { name: 'Choose color theme', exact: true })
    const width = 32
    await expectCenteredIcon(trigger, width)
    const repository = page.getByRole('link', { name: context === 'catalog' ? 'View repository on GitHub' : 'View example source on GitHub', exact: true })
    await expectCenteredIcon(repository, width)
    await trigger.focus()
    await page.keyboard.press('ArrowDown')
    const menu = page.getByRole('listbox', { name: 'Choose color theme', exact: true })
    const system = menu.getByRole('option', { name: 'System', exact: true })
    await expect(system).toHaveAttribute('aria-selected', 'true')
    await expect(menu).toBeFocused()
    await expect(menu).toHaveAttribute('aria-activedescendant', (await system.getAttribute('id'))!)
    await expect(trigger.locator('svg:visible')).toHaveCount(1)
    await page.keyboard.press('End')
    await expect(menu).toHaveAttribute('aria-activedescendant', (await menu.getByRole('option', { name: 'Dark', exact: true }).getAttribute('id'))!)
    await page.keyboard.press('Enter')
    await expect(menu).toBeHidden()
    await expect(trigger).toBeFocused()
    await expect(page.locator('html')).toHaveClass(/dark/)
    await expect(trigger.locator('svg:visible')).toHaveCount(1)
    await expectCenteredIcon(trigger, width)
    await trigger.press('ArrowDown')
    await expect(menu.getByRole('option', { name: 'Dark', exact: true })).toHaveAttribute('aria-selected', 'true')
    await page.keyboard.press('Escape')
    await expect(trigger).toBeFocused()
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(1)
  })
}
