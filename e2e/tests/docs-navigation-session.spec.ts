import { type Page } from '@playwright/test'
import { test, expect } from '../fixture'

async function galleryLink(page: Page, slug: string) {
  const link = page.locator(`#nav-components-${slug}`)
  const parents = await link.evaluate(el => {
    const ids: string[] = []
    for (let node = el.parentElement; node; node = node.parentElement) {
      if (node.tagName === 'DETAILS') ids.unshift(node.querySelector(':scope > summary')!.id)
    }
    return ids
  })
  for (const id of parents) {
    const button = page.locator(`summary[id="${id}"]`)
    if (await button.getAttribute('aria-expanded') === 'false') await button.click()
  }
  return link
}

async function openGallery(page: Page, slug: string) {
  const link = await galleryLink(page, slug)
  const response = page.waitForResponse(response => new URL(response.url()).pathname === `/components/${slug}` && response.request().headers()['datastar-request'] === 'true')
  await link.click()
  const result = await response
  expect(result.status(), `navigation to ${slug}`).toBe(200)
  expect(result.headers()['content-type']).toContain('text/event-stream')
  expect(new URL(result.url()).searchParams.has('datastar')).toBe(true)
  await expect(page).toHaveURL(`/components/${slug}`)
}

test('mobile Docs navigation scrolls external project links into view @cross-browser', async ({ page, context }) => {
  await page.setViewportSize({ width: 390, height: 640 })
  for (const url of ['https://github.com/meiermade/FSharp.ViewEngine/blob/main/CHANGELOG.md', 'https://www.nuget.org/packages?q=FSharp.ViewEngine']) {
    await context.route(url, route => route.fulfill({ status: 200, contentType: 'text/html', body: '<main>External destination</main>' }))
  }
  await page.goto('/components/button')
  await page.getByRole('button', { name: 'Open navigation', exact: true }).click()
  const drawer = page.locator('#docs-mobile-navigation')
  await drawer.getByLabel('Toggle Project section', { exact: true }).click()
  const content = drawer.locator('nav')
  expect(await content.evaluate(el => el.scrollHeight > el.clientHeight)).toBe(true)
  await page.evaluate(() => { document.documentElement.dataset.externalNavigation = 'retained' })
  for (const name of ['Changelog', 'Packages']) {
    const link = page.getByRole('link', { name, exact: true })
    await link.scrollIntoViewIfNeeded()
    const bounds = await link.boundingBox()
    expect(bounds).not.toBeNull()
    expect(bounds!.y).toBeGreaterThanOrEqual(48)
    expect(bounds!.y + bounds!.height).toBeLessThanOrEqual(640)
    const [popup] = await Promise.all([page.waitForEvent('popup'), link.click()])
    await popup.waitForLoadState()
    expect(popup.url()).toBe(await link.getAttribute('href'))
    expect(await popup.evaluate(() => window.opener)).toBeNull()
    await popup.close()
    await expect(page).toHaveURL(/\/components\/button$/)
    await expect(page.locator('html')).toHaveAttribute('data-external-navigation', 'retained')
  }
})

test('Docs sidebar brand and linked breadcrumbs navigate home in place @cross-browser', async ({ page }) => {
  await page.goto('/installation')
  await page.evaluate(() => { document.documentElement.dataset.homeNavigation = 'same-document' })
  const breadcrumbs = page.getByRole('navigation', { name: 'Breadcrumb', exact: true })
  const home = breadcrumbs.getByRole('link', { name: 'Home', exact: true })
  await expect(home).toHaveCSS('cursor', 'pointer')
  const group = breadcrumbs.getByRole('link', { name: 'Getting started', exact: true })
  await expect(group).toHaveAttribute('href', '/getting-started')
  await expect(group).toHaveCSS('cursor', 'pointer')
  await expect(breadcrumbs.getByText('Installation', { exact: true })).toHaveAttribute('aria-current', 'page')
  await home.press('Enter')
  await expect(page).toHaveURL('/')
  await expect(page.locator('html')).toHaveAttribute('data-home-navigation', 'same-document')

  await page.goBack()
  await expect(breadcrumbs.getByText('Installation', { exact: true })).toBeVisible()
  await page.locator('[data-docs-side-nav]').getByRole('link', { name: 'FSharp.ViewEngine', exact: true }).click()
  await expect(page).toHaveURL('/')
  await expect(page.locator('html')).toHaveAttribute('data-home-navigation', 'same-document')

})

test('Docs mobile drawer brand returns home without replacing the document @cross-browser', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 })
  await page.goto('/installation')
  await page.evaluate(() => { document.documentElement.dataset.homeNavigation = 'same-document' })
  await page.getByRole('button', { name: 'Open navigation', exact: true }).click()
  const drawer = page.getByRole('dialog', { name: 'Documentation navigation' })
  await drawer.getByRole('link', { name: 'FSharp.ViewEngine', exact: true }).click()
  await expect(page).toHaveURL('/')
  await expect(drawer).toBeHidden()
  await expect(page.locator('html')).toHaveAttribute('data-home-navigation', 'same-document')
})

test('Overflow breadcrumb destinations retain native modified clicks and enhance ordinary activation @cross-browser', async ({ page, context }) => {
  await page.setViewportSize({ width: 390, height: 844 })
  await page.goto('/components/description-list')
  await page.evaluate(() => { document.documentElement.dataset.homeNavigation = 'same-document' })
  const breadcrumbs = page.getByRole('navigation', { name: 'Breadcrumb', exact: true })
  const overflow = breadcrumbs.getByRole('button', { name: 'Show hidden breadcrumbs' })
  await expect(breadcrumbs.getByRole('link', { name: 'Home', exact: true })).toBeHidden()
  await overflow.press('ArrowDown')
  const home = breadcrumbs.getByRole('menuitem', { name: 'Home', exact: true })
  await expect(home).toBeFocused()
  const [newTab] = await Promise.all([context.waitForEvent('page'), home.click({ modifiers: ['ControlOrMeta'] })])
  await newTab.bringToFront()
  const destination = new URL('/', page.url()).href
  await expect(async () => {
    expect(await newTab.evaluate(() => location.href)).toBe(destination)
  }).toPass({ timeout: 10_000 })
  await newTab.close()
  await expect(page).toHaveURL('/components/description-list')

  await overflow.press('ArrowDown')
  await expect(home).toBeFocused()
  await home.press('Enter')
  await expect(page).toHaveURL('/')
  await expect(breadcrumbs.getByRole('menu')).toBeHidden()
  await expect(page.locator('html')).toHaveAttribute('data-home-navigation', 'same-document')
})

test('Components links directly to its landing page independently of the toggle @cross-browser', async ({page}) => {
  await page.goto('/components/select')
  const origin = await page.evaluate(() => performance.timeOrigin)
  const nav = page.locator('#side-nav')
  const link = nav.getByRole('link',{name:'Components', exact:true})
  const toggle = nav.getByLabel('Toggle Components section', {exact:true})
  await expect(link).toHaveAttribute('href','/components')
  await expect(nav.locator('a[href="/components"]')).toHaveCount(1)
  const row = (await link.boundingBox())!, arrow = (await toggle.boundingBox())!
  expect(arrow.x).toBeGreaterThanOrEqual(row.x)
  expect(arrow.x + arrow.width).toBeLessThan(row.x + row.width)
  const background = () => link.evaluate(el => getComputedStyle(el).backgroundColor)
  const idle = await background()
  await link.hover()
  await expect.poll(background).not.toBe(idle)
  await toggle.hover()
  await expect.poll(background).toBe(idle)
  await expect(toggle).not.toHaveCSS('background-color', 'rgba(0, 0, 0, 0)')
  await toggle.click()
  await expect(toggle).toHaveAttribute('aria-expanded','false')
  await expect(page).toHaveURL(/components\/select$/)
  await link.click()
  await expect(page).toHaveURL(/\/components$/)
  await expect(link).toHaveAttribute('aria-current','page')
  await toggle.hover()
  await expect.poll(background).not.toBe(idle)
  await expect(toggle).toHaveAttribute('aria-expanded','false')
  await page.goBack()
  await expect(page).toHaveURL(/components\/select$/)
  expect(await page.evaluate(() => performance.timeOrigin)).toBe(origin)
})

test('Introduction opens on core F# code and previews the transaction total', async ({ page }) => {
  await page.goto('/')
  const main = page.getByRole('main')
  await expect(main.getByText('Quick Example', { exact: true }).filter({ visible: true })).toHaveCount(1)
  const tabs = page.getByRole('tablist', { name: 'Transactions' })
  await expect(tabs.getByRole('tab', { name: 'Code' })).toHaveAttribute('aria-selected', 'true')
  const code = page.getByRole('tabpanel', { name: 'Code', exact: true })
  await expect(code).toContainText('open FSharp.ViewEngine')
  await expect(code).toContainText('List.sumBy')
  await expect(code).toContainText('Render.toString view')
  await expect(code).not.toContainText(/Datastar|fve[A-Z]|\.Components/)
  await expect(code.getByRole('button', { name: 'Copy Transactions code' })).toBeVisible()

  await tabs.getByRole('tab', { name: 'Preview' }).click()
  const preview = page.getByRole('tabpanel', { name: 'Preview', exact: true })
  await expect(preview.getByRole('heading', { name: 'Operating checking' })).toBeVisible()
  await expect(preview.locator('dd')).toHaveText(['+$3,200.00', '−$89.00', '−$42.00', '−$79.00', '+$2,990.00'])
  await expect(main.getByRole('link', { name: 'complete example application' })).toHaveAttribute('href', '/examples/application')
  await main.getByRole('link', { name: 'ready-to-use components' }).click()
  await expect(page).toHaveURL('/components')
})

test('Docs navigation keeps Preview and Copy working across pages @cross-browser', async ({ page }) => {
  const errors: string[] = []
  page.on('pageerror', error => errors.push(error.message))
  await page.goto('/components/button')
  await page.evaluate(() => {
    Object.defineProperty(navigator, 'clipboard', { configurable: true, value: { writeText: async (value: string) => { (window as any).__copiedExample = value } } })
  })
  const galleries = ['select', 'month-calendar', 'dropdown-menu', 'dialog', 'notice']
  for (const slug of galleries) {
    await openGallery(page, slug)
    const example = page.locator('[data-docs-example="true"]').first()
    const toolbar = example.locator(':scope > [data-docs-example-toolbar="true"]')
    await toolbar.getByRole('tab', { name: 'Code', exact: true }).click()
    const panel = example.getByRole('tabpanel', { name: 'Code', exact: true })
    await expect(panel).toBeVisible()
    await expect.poll(async () => (await panel.innerText()).trim().length).toBeGreaterThan(20)
    const previewTab = toolbar.getByRole('tab', { name: 'Preview', exact: true })
    const previewId = await previewTab.getAttribute('aria-controls')
    expect(previewId).toBeTruthy()
    await previewTab.click()
    await expect(page.locator(`#${previewId}`)).toBeVisible()
  }
  // All Notice examples must still be independently operable after the accumulated session.
  for (const example of await page.locator('[data-docs-example="true"]').all()) {
    const toolbar = example.locator(':scope > [data-docs-example-toolbar="true"]')
    await toolbar.getByRole('tab', { name: 'Code', exact: true }).click()
    const panel = example.getByRole('tabpanel', { name: 'Code', exact: true })
    await panel.getByRole('button', { name: /^Copy / }).click()
    await expect(panel.locator('[data-copied="true"]')).toHaveCount(1)
    expect(await page.evaluate(() => (window as any).__copiedExample)).toContain('fveNotice {')
    const previewTab = toolbar.getByRole('tab', { name: 'Preview', exact: true })
    const previewId = await previewTab.getAttribute('aria-controls')
    expect(previewId).toBeTruthy()
    await previewTab.click()
    await expect(page.locator(`#${previewId}`)).toBeVisible()
  }
  await page.goBack()
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Dialog')
  await page.goForward()
  await expect(page).toHaveURL('/components/notice')
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Notice')
  expect(errors).toEqual([])
})

test('Docs navigation preserves exact highlighted and copied source whitespace @cross-browser', async ({ page }) => {
  await page.addInitScript(() => {
    Object.defineProperty(navigator, 'clipboard', {
      configurable: true,
      value: { writeText: async (value: string) => { (window as any).__copiedSource = value } },
    })
  })
  const source = async (selector: string) => {
    const code = page.locator(selector).first()
    await expect(code.locator('.token').first()).toHaveCount(1)
    return (await code.textContent())!
  }
  const apiSelector = '#api-reference [data-docs-copy-source="true"]'
  const exampleSelector = '#components-button-variants [data-docs-copy-source="true"]'

  await page.goto('/components/button')
  const canonicalApi = await source(apiSelector)
  const canonicalExample = await source(exampleSelector)
  expect(canonicalApi.match(/\n\n/g)?.length).toBeGreaterThan(1)
  expect(canonicalExample).toContain('\n\n')

  await page.reload()
  await expect.poll(() => source(apiSelector)).toBe(canonicalApi)
  await expect.poll(() => source(exampleSelector)).toBe(canonicalExample)

  await openGallery(page, 'button-group')
  await openGallery(page, 'button')

  await expect.poll(() => source(apiSelector)).toBe(canonicalApi)
  await expect.poll(() => source(exampleSelector)).toBe(canonicalExample)
  const apiBlock = page.locator(apiSelector).first().locator('xpath=ancestor::*[@data-docs-copyable-code="true"]')
  await apiBlock.getByRole('button', { name: /^Copy / }).click()
  expect(await page.evaluate(() => (window as any).__copiedSource)).toBe(canonicalApi)

  const example = page.locator('#components-button-variants')
  await example.getByRole('tab', { name: 'Code', exact: true }).click()
  await example.getByRole('button', { name: /^Copy / }).click()
  expect(await page.evaluate(() => (window as any).__copiedSource)).toBe(canonicalExample)

  await page.goBack()
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Button group')
  await page.goForward()
  await expect(page).toHaveURL('/components/button')
  await expect.poll(() => source(apiSelector)).toBe(canonicalApi)
  await expect.poll(() => source(exampleSelector)).toBe(canonicalExample)
})

test('Docs fragment targets retain focus without browser outlines when keyboard modality changes @cross-browser', async ({ page }) => {
  for (const [path, id] of [
    ['/guides/accessibility', 'prefer-native-html'],
    ['/components/select', 'components-select-multiple'],
  ]) {
    await page.goto(path)
    const target = page.locator(`#${id}`)
    await page.locator(`[data-docs-toc-rail] a[href="#${id}"]`).click()
    await expect(page).toHaveURL(`${path}#${id}`)
    await expect(target).toBeFocused()
    await expect(target).toBeInViewport()
    await page.keyboard.press('Shift')
    await expect(target).toBeFocused()
    await expect(target).toHaveCSS('outline-style', 'none')
  }

  const example = page.locator('#components-select-multiple-panel-preview')
  await example.getByRole('button', { name: 'Assigned members', exact: true }).press('Enter')
  const clear = example.getByRole('button', { name: 'Clear all Assigned members', exact: true })
  await clear.focus()
  await expect(clear).toBeFocused()
  await expect.poll(() => clear.evaluate(el => getComputedStyle(el).boxShadow)).not.toBe('none')
})

test('Button Pending example is discoverable through fragments and demonstrates a real request @cross-browser', async ({ page }) => {
  await page.goto('/components/button#components-button-pending')
  const section = page.locator('#components-button-pending')
  const heading = section.getByRole('heading', { name: 'Pending', exact: true })
  await expect(heading).toBeInViewport()
  await expect(section.locator('p').filter({ hasText: '_dataIndicator' })).toBeVisible()
  await page.evaluate(() => document.documentElement.dataset.pendingExampleSession = 'same-document')
  await page.locator('[data-docs-main]').evaluate(el => { el.scrollTop = 0 })
  await page.locator('[data-docs-toc]').getByRole('link', { name: 'Pending', exact: true }).click()
  await expect(heading).toBeInViewport()
  await expect(page.locator('html')).toHaveAttribute('data-pending-example-session', 'same-document')

  const button = section.getByRole('button', { name: 'Sync', exact: true })
  await expect(button).toBeEnabled()
  await expect(button.locator('.animate-spin')).toBeHidden()
  const response = page.waitForResponse(response => new URL(response.url()).pathname === '/components/button/settled')
  await button.focus()
  await button.press('Enter')
  await expect(button).toBeDisabled()
  await expect(button).toHaveAttribute('aria-busy', 'true')
  await expect(button.locator('.animate-spin')).toBeVisible()
  expect((await response).ok()).toBe(true)
  await expect(button).toBeEnabled()
  await expect(button.locator('.animate-spin')).toBeHidden()

  await section.getByRole('tab', { name: 'Code', exact: true }).click()
  const source = section.locator('[data-docs-copy-source]')
  await expect(source).toContainText('fveButton {')
  await expect(source).toContainText('_dataIndicator')
  await expect(source).toContainText('_dataOn')
  await page.reload()
  await expect(heading).toBeInViewport()
})

test('sidebar preserves expanded groups across navigation and history @cross-browser', async ({ page }) => {
  await page.setViewportSize({ width: 1512, height: 825 })
  await page.goto('/components/browser')
  const sidebar = page.getByRole('complementary', { name: 'Documentation navigation' })
  const expandedGroups = ['Guides', 'Actions', 'Feedback', 'Form controls', 'Navigation', 'Overlays']
  for (const name of expandedGroups) {
    await sidebar.getByLabel(`Toggle ${name} section`, { exact: true }).click()
  }

  for (const slug of ['phone', 'dialog', 'select', 'browser']) {
    const link = await galleryLink(page, slug)
    await link.scrollIntoViewIfNeeded()
    await openGallery(page, slug)
    await expect(link).toHaveAttribute('aria-current', 'page')
    for (const name of expandedGroups) {
      await expect(sidebar.getByLabel(`Toggle ${name} section`, { exact: true })).toHaveAttribute('aria-expanded', 'true')
    }
    await expect(sidebar.getByLabel('Toggle Data display section', { exact: true })).toHaveAttribute('aria-expanded', 'false')
  }

  await page.goBack()
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Select')
  await page.goForward()
  await expect(page).toHaveURL('/components/browser')
  await page.reload()
  for (const name of expandedGroups) {
    await expect(sidebar.getByLabel(`Toggle ${name} section`, { exact: true })).toHaveAttribute('aria-expanded', 'true')
  }
  // An active destination must not override an explicit choice to collapse its group.
  await sidebar.getByLabel('Toggle Form controls section', { exact: true }).click()
  await page.goto('/components/input')
  await expect(page.getByRole('heading', { level: 1, name: 'Input', exact: true })).toBeVisible()
  await expect(sidebar.getByLabel('Toggle Form controls section', { exact: true })).toHaveAttribute('aria-expanded', 'false')
  await page.reload()
  await expect(sidebar.getByLabel('Toggle Form controls section', { exact: true })).toHaveAttribute('aria-expanded', 'false')
  await expect(sidebar.getByLabel('Toggle Feedback section', { exact: true })).toHaveAttribute('aria-expanded', 'true')
})

test('saved sidebar disclosures are restored before the application bundle can paint @cross-browser', async ({ page }) => {
  await page.goto('/components/select')
  const sidebar = page.locator('#side-nav')
  const form = sidebar.getByLabel('Toggle Form controls section', { exact: true })
  await expect(form).toHaveAttribute('aria-expanded', 'true')
  await form.click()
  await expect(form).toHaveAttribute('aria-expanded', 'false')
  const guides = sidebar.getByLabel('Toggle Guides section', { exact: true })
  await guides.click()
  await expect(guides).toHaveAttribute('aria-expanded', 'true')
  let release!: () => void
  const gate = new Promise<void>(resolve => { release = resolve })
  await page.route(/\/js\/app(?:-[A-Z0-9]{8})?\.js$/, async route => { await gate; await route.continue().catch(() => {}) })
  try {
    await page.reload({ waitUntil: 'commit' })
    await page.locator('#side-nav').waitFor({ state: 'visible' })
    // Force layout before releasing the bundle. WebKit can withhold animation frames
    // until a deferred module finishes, so waiting for rAF here would deadlock the gate.
    const initial = await page.locator('#side-nav').evaluate(nav => {
      nav.getBoundingClientRect()
      return ['Toggle Form controls section', 'Toggle Guides section'].map(label => {
        const summary = nav.querySelector(`summary[aria-label="${label}"]`)!
        return { expanded: summary.getAttribute('aria-expanded'), open: (summary.parentElement as HTMLDetailsElement).open }
      })
    })
    expect(initial).toEqual([{ expanded: 'false', open: false }, { expanded: 'true', open: true }])
    // Activate the native summary without rAF-dependent pointer actionability checks:
    // WebKit may not paint until the deliberately blocked module is released.
    await form.evaluate(el => (el as HTMLElement).click())
    await expect(form.locator('..')).toHaveAttribute('open', '')
  } finally { release() }
  await page.waitForLoadState('domcontentloaded')
  await expect(form).toHaveAttribute('aria-expanded', 'true')
  await expect(guides).toHaveAttribute('aria-expanded', 'true')
})

test('sidebar first-paint preparation keeps native defaults when storage is unavailable @cross-browser', async ({ browser, baseURL }) => {
  const blocked = await browser.newContext({ baseURL })
  await blocked.addInitScript(() => {
    Object.defineProperty(Storage.prototype, 'getItem', { value() { throw new DOMException('Unavailable', 'SecurityError') } })
    Object.defineProperty(Storage.prototype, 'setItem', { value() { throw new DOMException('Unavailable', 'SecurityError') } })
  })
  const page = await blocked.newPage(), errors: string[] = []
  page.on('pageerror', error => errors.push(error.message))
  await page.goto('/components/select')
  const form = page.locator('#side-nav').getByLabel('Toggle Form controls section', { exact: true })
  await expect(form).toHaveAttribute('aria-expanded', 'true')
  await form.click()
  await expect(form).toHaveAttribute('aria-expanded', 'false')
  await page.reload()
  await expect(form).toHaveAttribute('aria-expanded', 'true')
  expect(errors).toEqual([])
  await blocked.close()
})

test('page links preserve explicitly chosen themes and respect reduced motion @cross-browser', async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'light', reducedMotion: 'reduce' })
  await page.addInitScript(() => {
    localStorage.setItem('fsharp-viewengine-docs-navigation-color-mode', 'dark')
    window.addEventListener('pagereveal', event => {
      document.documentElement.dataset.hadTransition = String(Boolean((event as Event & { viewTransition?: unknown }).viewTransition))
    })
  })
  await page.goto('/components/button')
  await openGallery(page, 'select')
  await expect(page.locator('html')).toHaveClass(/dark/)
  await expect(page.locator('html')).not.toHaveAttribute('data-had-transition', 'true')
  await page.goBack()
  await expect(page.getByRole('heading', { level: 1, name: 'Button', exact: true })).toBeVisible()
  await expect(page.locator('html')).toHaveClass(/dark/)
})
