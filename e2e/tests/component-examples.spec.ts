import { test, expect } from '../fixture'
import AxeBuilder from '@axe-core/playwright'

const representativeComponents = ['button', 'select', 'page-top-bar', 'textarea', 'slide', 'presentation'] as const

test('representative component galleries share complete copyable code behavior', async ({ page, context }) => {
  await context.grantPermissions(['clipboard-write'])
  const errors: string[] = []
  page.on('pageerror', error => errors.push(error.message))
  await page.addInitScript(() => {
    const write = navigator.clipboard.writeText.bind(navigator.clipboard)
    navigator.clipboard.writeText = async text => {
      await write(text)
      ;(window as any).__copiedExample = text
    }
  })

  for (const id of representativeComponents) {
    await page.goto(`/components/${id}`)
    const gallery = page.locator('[data-docs-layout="gallery"]')
    await expect(gallery).toBeVisible()
    await expect(page.locator('[data-docs-toc="true"]')).toHaveCount(2)
    const example = gallery.locator('[data-docs-example="true"]').first()
    const toolbar = example.locator(':scope > [data-docs-example-toolbar="true"]')
    await expect(toolbar.getByRole('heading', { level: 2 })).toBeVisible()
    await expect(toolbar.getByRole('tab', { name: 'Preview', exact: true })).toHaveAttribute('aria-selected', 'true')
    const desktopPreset = toolbar.getByRole('button', { name: 'Desktop preview' })
    const mobilePreset = toolbar.getByRole('button', { name: 'Mobile preview' })
    const frame = example.locator('[data-docs-preview-frame="true"]')
    await expect(desktopPreset).toHaveAttribute('aria-pressed', 'true')
    await mobilePreset.click()
    await expect(mobilePreset).toHaveAttribute('aria-pressed', 'true')
    await expect(frame).toHaveCSS('width', '390px')
    const handle = example.getByRole('separator', { name: /^Resize .+ preview$/ })
    const handleBox = (await handle.boundingBox())!
    // A tall preview's full-height resize bar can have its center below the viewport.
    const handleY = (Math.max(0, handleBox.y) + Math.min(page.viewportSize()!.height, handleBox.y + handleBox.height)) / 2
    await page.mouse.move(handleBox.x + handleBox.width / 2, handleY)
    await page.mouse.down()
    await page.mouse.move(handleBox.x - 40, handleY)
    await page.mouse.up()
    await expect.poll(() => frame.evaluate(element => element.getBoundingClientRect().width)).toBeLessThan(390)
    await handle.focus()
    await handle.press('End')
    const fullWidth = await frame.evaluate(element => element.getBoundingClientRect().width)
    await handle.press('ArrowLeft')
    await expect.poll(() => frame.evaluate(element => element.getBoundingClientRect().width)).toBeLessThan(fullWidth)
    await toolbar.getByRole('tab', { name: 'Code', exact: true }).click()
    const code = example.locator('[data-docs-copy-source]')
    await expect(code).toBeVisible()
    const source = await code.textContent()
    const copy = example.getByRole('button', { name: /^Copy .+ code$/ })
    await copy.click()
    await expect(copy).toHaveAttribute('data-copied', 'true')
    expect(await page.evaluate(() => (window as any).__copiedExample)).toBe(source)
  }

  expect(errors).toEqual([])
})

test('documentation preview frame tracks the pointer and starts structural examples at full width @cross-browser', async ({ page }) => {
  await page.goto('/components/section-header')
  const example = page.locator('#components-sectionHeaderWithActions')
  await example.scrollIntoViewIfNeeded()
  const panel = example.locator('[data-docs-example-preview="true"]')
  const frame = example.locator('[data-docs-preview-frame="true"]')
  const handle = example.getByRole('separator', { name: 'Resize Description, actions and divider preview' })
  const section = frame.locator('[data-fve-section-header="true"]')

  const panelBox = await panel.boundingBox()
  const initialFrameBox = await frame.boundingBox()
  const initialSectionBox = await section.boundingBox()
  expect(initialFrameBox!.width).toBeCloseTo(panelBox!.width, 0)
  expect(initialSectionBox!.width).toBeCloseTo(await section.evaluate(element => {
    const parent = element.parentElement!
    const style = getComputedStyle(parent)
    return parent.clientWidth - parseFloat(style.paddingLeft) - parseFloat(style.paddingRight)
  }), 0)
  await expect(frame).toHaveCSS('border-right-width', '1px')
  await expect(panel).toHaveCSS('border-right-width', '0px')

  const initialHandleBox = await handle.boundingBox()
  const pointerY = Math.min(initialHandleBox!.y + initialHandleBox!.height / 2, page.viewportSize()!.height - 10)
  await page.mouse.move(initialHandleBox!.x + initialHandleBox!.width / 2, pointerY)
  await page.mouse.down()
  await page.mouse.move(initialHandleBox!.x + initialHandleBox!.width / 2 - 160, pointerY, { steps: 8 })
  await page.mouse.up()

  const resizedFrameBox = await frame.boundingBox()
  const resizedHandleBox = await handle.boundingBox()
  expect(resizedFrameBox!.width - initialFrameBox!.width).toBeCloseTo(-160, 0)
  expect(resizedHandleBox!.x - initialHandleBox!.x).toBeCloseTo(-160, 0)

  await example.getByRole('button', { name: 'Desktop preview' }).click()
  await expect.poll(async () => (await frame.boundingBox())!.width).toBeCloseTo(panelBox!.width, 0)
  await example.getByRole('button', { name: 'Mobile preview' }).click()
  await expect(frame).toHaveCSS('width', '390px')
})

test('Resizable panels support pointer and keyboard resizing @cross-browser', async ({ page }) => {
  await page.goto('/components/resizable')
  const panels = page.locator('#item-workspace-panels')
  const leading = panels.locator(':scope > div').first()
  const handle = panels.locator('[data-fve-resize-handle="true"]')
  await expect(handle).toHaveAttribute('role', 'separator')
  await expect(handle).toHaveAttribute('aria-orientation', 'vertical')
  await handle.focus()
  await handle.press('ArrowRight')
  await expect(handle).toHaveAttribute('aria-valuenow', '36')
  const keyboardWidth = await leading.evaluate(element => element.getBoundingClientRect().width)
  const handleBox = await handle.boundingBox()
  await page.mouse.move(handleBox!.x + handleBox!.width / 2, handleBox!.y + handleBox!.height / 2)
  await page.mouse.down()
  await page.mouse.move(handleBox!.x + 48, handleBox!.y + handleBox!.height / 2)
  await page.mouse.up()
  await expect.poll(() => leading.evaluate(element => element.getBoundingClientRect().width)).toBeGreaterThan(keyboardWidth)
  await handle.press('Enter')
  await expect(handle).toHaveAttribute('aria-valuenow', '0')
})

test('Free-form tags add, reject, remove, and submit repeated native values @cross-browser', async ({ page }) => {
  await page.goto('/components/tag-input')
  const example = page.locator('#components-tag-input-panel-preview')
  const entry = example.getByRole('textbox', { name: 'Tags', exact: true })
  await entry.fill('priority')
  await entry.press('Enter')
  await expect(example.getByRole('button', { name: 'Remove priority', exact: true })).toBeVisible()
  await expect(example.getByRole('status')).toHaveText('priority added.')

  await entry.fill('priority')
  await example.getByRole('button', { name: 'Add tag', exact: true }).click()
  await expect(example.getByRole('status')).toHaveText('That tag has already been added.')
  await expect(example.locator('input[type="hidden"][name="tags"][value="priority"]')).toHaveCount(1)

  await entry.evaluate(element => {
    const event = new Event('paste', { bubbles: true, cancelable: true })
    Object.defineProperty(event, 'clipboardData', { value: { getData: () => 'owner,\nblocked' } })
    element.dispatchEvent(event)
  })
  await expect(example.getByRole('button', { name: 'Remove owner', exact: true })).toBeVisible()
  await expect(example.getByRole('button', { name: 'Remove blocked', exact: true })).toBeVisible()

  await example.getByRole('button', { name: 'Remove priority', exact: true }).click()
  await expect(example.getByRole('button', { name: 'Remove priority', exact: true })).toHaveCount(0)
  await expect(entry).toBeFocused()
})

test('TagInput keeps successful values, reset and editing after server patches and reconnection @cross-browser', async ({ page }) => {
  await page.goto('/components/tag-input')
  const region = page.locator('#components-tag-form-region')
  const form = region.locator('form')
  const entry = region.getByRole('textbox', { name: 'Submitted tags', exact: true })
  const values = () => form.evaluate(form => new FormData(form as HTMLFormElement).getAll('submittedTags'))
  await entry.fill('priority')
  await entry.press('Enter')
  await expect.poll(values).toEqual(['reviewed', 'priority'])
  await form.evaluate(form => (form as HTMLFormElement).reset())
  await expect.poll(values).toEqual(['reviewed'])
  await entry.fill('priority')
  await entry.press('Enter')
  await region.getByRole('button', { name: 'Reset tags from server' }).click()
  await expect(region.getByRole('status').filter({ hasText: 'Tags reset.' })).toBeVisible()
  await expect.poll(values).toEqual(['reviewed'])
  await entry.fill('priority')
  await entry.press('Enter')
  await region.getByRole('button', { name: 'Save tags' }).click()
  await expect(region.getByRole('status').filter({ hasText: 'Saved tags: reviewed, priority.' })).toBeVisible()
  await region.getByRole('button', { name: 'Remove reviewed', exact: true }).click()
  await expect.poll(values).toEqual(['priority'])
  await entry.fill('<draft>')
  await entry.press('Enter')
  await expect.poll(values).toEqual(['priority', '<draft>'])
  await expect(region.getByRole('button', { name: 'Remove <draft>', exact: true })).toBeVisible()
  await form.locator('fve-tag-input').evaluate(host => {
    const marker = document.createComment('reconnect')
    host.replaceWith(marker)
    marker.replaceWith(host)
  })
  await entry.fill('final')
  await entry.press('Enter')
  await expect.poll(values).toEqual(['priority', '<draft>', 'final'])
  const pending = page.locator('#components-tag-input-pending-panel-preview')
  await expect(pending.getByRole('button', { name: 'Remove reviewed', exact: true })).toBeDisabled()
  expect(await pending.locator('fve-tag-input').evaluate(host => {
    const form = document.createElement('form')
    form.append(host.cloneNode(true))
    return new FormData(form).getAll('pendingTags')
  })).toEqual(['reviewed'])
})

test('Calendar component galleries stay focused without connected view switching @cross-browser', async ({ page }) => {
  await page.goto('/components/week-calendar')
  await expect(page.getByRole('heading', { name: 'Week calendar', level: 1, exact: true })).toBeVisible()
  await expect(page.getByRole('navigation', { name: /calendar view/ })).toHaveCount(0)
  const example = page.locator('#components-week-calendar-events-panel-preview')
  const event = example.getByRole('button', { name: /Beginner riding camp/ })
  await event.click()
  const details = example.getByRole('dialog', { name: 'Beginner riding camp', exact: true })
  await expect(details).toBeVisible()
  await expect(details).toContainText('Overlaps the trail lesson by one hour')
  await page.keyboard.press('Escape')
  await expect(details).not.toBeVisible()
  await expect(event).toBeFocused()
  await page.goto('/components/year-calendar')
  await expect(page.locator('#components-year-calendar-events-panel-preview [data-fve-month-calendar="compact"]')).toHaveCount(12)
})

test('Rich choice cards retain native selection and disabled semantics @cross-browser', async ({ page }) => {
  await page.goto('/components/choice-cards')
  const example = page.locator('#components-choice-cards-panel-preview')
  const selfService = example.getByRole('radio', { name: /Self-service/, exact: false })
  const assisted = example.getByRole('radio', { name: /Staff assisted/, exact: false })
  const unavailable = example.getByRole('radio', { name: /Managed service/, exact: false })
  await expect(assisted).toBeChecked()
  await selfService.check()
  await expect(selfService).toBeChecked()
  await expect(assisted).not.toBeChecked()
  await expect(unavailable).toBeDisabled()
  await page.setViewportSize({ width: 320, height: 1000 })
  await page.evaluate(() => { document.documentElement.style.fontSize = '200%' })
  const lines = await example.getByText('Staff assisted', { exact: true }).evaluate(title =>
    title.getBoundingClientRect().height / parseFloat(getComputedStyle(title).lineHeight))
  expect(lines).toBeLessThanOrEqual(2)
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
})

test('Hierarchical tables disclose only their matching descendants @cross-browser', async ({ page }) => {
  await page.goto('/components/table')
  const example = page.locator('#components-table-hierarchy-panel-preview')
  const checking = example.getByRole('link', { name: 'Project notes', exact: true })
  await expect(checking).toBeVisible()

  await example.getByRole('button', { name: 'Collapse Website', exact: true }).click()
  await expect(checking).toBeHidden()
  await expect(example.getByRole('link', { name: 'Research', exact: true })).toBeVisible()

  await example.getByRole('button', { name: 'Expand Website', exact: true }).click()
  await expect(checking).toBeVisible()
})

test('Progress preserves its native value', async ({ page }) => {
  await page.goto('/components/progress')
  await expect(page.getByRole('progressbar', { name: 'Example task', exact: true })).toHaveAttribute('value', '0')
})

test('Masked Input initializes its root binding and preserves the edited value through reveal and submit @cross-browser', async ({ page }) => {
  await page.goto('/components/input')
  const example = page.locator('#components-input-masked-panel-preview')
  const field = example.locator('#masked-routing-number')
  const toggle = example.getByRole('button', { name: 'Show Routing number', exact: true })
  await expect(field).toHaveAttribute('type', 'password')
  await expect(field).toHaveAttribute('inputmode', 'numeric')
  await expect(field).toHaveValue('001234567')
  await expect(example.getByLabel('Password', { exact: true })).toHaveValue('demo-password')
  const eyeInset = (inputId: string) => example.locator(`#${inputId}`).evaluate(input => {
    const frame = input.closest('.fve-input-group') ?? input
    const eye = input.closest('fve-masked-value')!.querySelector('button')!
    return frame.getBoundingClientRect().right - eye.getBoundingClientRect().right
  })
  await expect(example.getByRole('button', { name: 'Show Password', exact: true })).toBeVisible()
  await expect(toggle).toBeVisible()
  expect(await eyeInset('masked-routing-number')).toBeCloseTo(await eyeInset('masked-password'), 1)

  const native = await field.elementHandle()
  await field.evaluate(input => {
    const form = document.createElement('form')
    form.id = 'masked-test-form'
    form.setAttribute('data-attr:data-bound-value', '$_masked_routing_number')
    form.addEventListener('submit', event => {
      event.preventDefault()
      form.dataset.submitted = String(new FormData(form).get('routingNumber'))
    })
    document.body.append(form)
    input.setAttribute('form', form.id)
  })
  await field.fill('000987654')
  await toggle.press('Space')
  await expect(field).toHaveAttribute('type', 'text')
  await expect(field).toHaveValue('000987654')
  const hide = example.getByRole('button', { name: 'Hide Routing number', exact: true })
  await expect(hide).toBeFocused()
  await hide.press('Enter')
  await expect(field).toHaveAttribute('type', 'password')
  expect(await field.evaluate((input, original) => input === original, native)).toBe(true)
  const form = page.locator('#masked-test-form')
  await expect(form).toHaveAttribute('data-bound-value', '000987654')
  await expect(form).not.toHaveAttribute('data-submitted')
  await form.evaluate((element: HTMLFormElement) => element.requestSubmit())
  await expect(form).toHaveAttribute('data-submitted', '000987654')
})

test('Description List masks a value and copies it without revealing it @cross-browser', async ({ page, request }) => {
  const legacy = await request.get('/components/copy-reveal', { maxRedirects: 0 })
  expect(legacy.status()).toBe(301)
  expect(legacy.headers().location).toBe('/components/description-list#components-description-list-masked-panel-preview')
  await page.goto(legacy.headers().location)
  const example = page.locator('#components-description-list-masked-panel-preview')
  const value = example.locator('dd [data-fve-masked-text]')
  await expect(value).toHaveText('••••••••')
  await expect(example.locator('input')).toHaveCount(0)
  await expect(example.getByText('Illustrative payment details.')).toBeVisible()
  const copy = example.getByRole('button', { name: 'Copy Routing number' })
  await page.evaluate(() => Object.defineProperty(navigator, 'clipboard', { configurable: true, value: { writeText: () => Promise.reject(new Error('denied')) } }))
  await copy.click()
  await expect(example.getByRole('status')).toHaveText('Could not copy Routing number.')
  await page.evaluate(() => Object.defineProperty(navigator, 'clipboard', { configurable: true, value: { writeText: (text: string) => { document.body.dataset.copiedValue = text; return Promise.resolve() } } }))
  await copy.click()
  await expect(page.locator('body')).toHaveAttribute('data-copied-value', '001234567')
  await expect(example.getByRole('status')).toHaveText('Routing number copied.')
  await expect(value).toHaveText('••••••••')
  await example.getByRole('button', { name: 'Show Routing number' }).press('Space')
  await expect(value).toHaveText('001234567')
  await expect(example.getByRole('button', { name: 'Hide Routing number' })).toBeFocused()
  await example.getByRole('button', { name: 'Hide Routing number' }).press('Space')
  await expect(value).toHaveText('••••••••')
})

test('Masked controls have no inert actions without JavaScript', async ({ browser }) => {
  const context = await browser.newContext({ javaScriptEnabled: false })
  try {
    const page = await context.newPage()
    await page.goto('/components/input')
    const field = page.locator('#masked-routing-number')
    await field.fill('000987654')
    await expect(field).toHaveAttribute('type', 'password')
    await expect(field).toHaveValue('000987654')
    await expect(page.locator('#components-input-masked-panel-preview [data-fve-masked-action]').first()).toBeHidden()
    await page.goto('/components/description-list')
    const details = page.locator('#components-description-list-masked-panel-preview')
    await expect(details.locator('[data-fve-masked-text]')).toHaveText('••••••••')
    for (const action of await details.locator('[data-fve-masked-action]').all()) await expect(action).toBeHidden()
  } finally {
    await context.close()
  }
})

test('Bottom navigation remains visible native link navigation @cross-browser', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 })
  await page.goto('/components/bottom-navigation')

  const navigation = page.locator('#components-bottom-navigation-panel-preview').getByRole('navigation', { name: 'Primary navigation', exact: true })
  await navigation.evaluate(element => element.scrollIntoView({ block: 'end' }))
  await expect(navigation).toBeVisible()
  await expect(navigation.getByRole('link')).toHaveCount(4)
  await expect(navigation.getByRole('link', { name: 'Items', exact: true })).toHaveAttribute('aria-current', 'page')
  await expect(navigation.getByRole('link', { name: 'Items', exact: true })).toHaveAttribute('href', '/components/table')
  await expect(navigation.getByRole('tab')).toHaveCount(0)
  expect(await navigation.evaluate(element => {
    const bounds = element.getBoundingClientRect()
    return element.contains(document.elementFromPoint(bounds.left + bounds.width / 2, bounds.top + bounds.height / 2))
  })).toBe(true)
})

test('Card content remains readable in a narrow preview with 200% text @cross-browser', async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 1000 })
  await page.goto('/components/card')
  await page.evaluate(() => { document.documentElement.style.fontSize = '200%'; document.documentElement.classList.add('dark') })
  const card = page.locator('[data-fve-card]').filter({ hasText: 'Project review' })
  await card.scrollIntoViewIfNeeded()
  const clipped = await card.evaluate(card => {
    const bounds = card.getBoundingClientRect()
    const walker = document.createTreeWalker(card, NodeFilter.SHOW_TEXT)
    const clipped: string[] = []
    for (let node = walker.nextNode(); node; node = walker.nextNode()) {
      if (!node.textContent?.trim()) continue
      const range = document.createRange()
      range.selectNodeContents(node)
      if ([...range.getClientRects()].some(rect => rect.left < bounds.left - 1 || rect.right > bounds.right + 1)) clipped.push(node.textContent)
    }
    return clipped
  })
  expect(clipped).toEqual([])
})

for (const id of ['button', 'select', 'side-nav', 'bottom-navigation', 'table', 'input', 'breadcrumbs', 'page-top-bar', 'day-calendar', 'week-calendar', 'month-calendar', 'year-calendar', 'date-picker', 'command', 'notice', 'skeleton', 'metric', 'toggle-button', 'toggle-group', 'button-group', 'tabs', 'resizable']) {
  test(`${id} gallery remains accessible in narrow themes and resized text`, async ({ page }, testInfo) => {
    await page.setViewportSize({ width: 390, height: 1000 })
    await page.goto(`/components/${id}`)
    const gallery = page.locator('[data-docs-layout="gallery"]')
    for (const theme of ['Light', 'Dark']) {
      await page.getByRole('button', { name: 'Choose color theme' }).click()
      await page.getByRole('menuitemradio', { name: theme, exact: true }).click()
      await expect.poll(() => page.evaluate(() => document.getAnimations().filter(animation => animation instanceof CSSTransition && animation.playState === 'running').length)).toBe(0)
      expect((await new AxeBuilder({ page }).include('[data-docs-layout="gallery"]').analyze()).violations).toEqual([])
      if (['button', 'select', 'bottom-navigation', 'month-calendar', 'year-calendar', 'date-picker'].includes(id)) {
        await page.screenshot({ path: testInfo.outputPath(`${id}-${theme.toLowerCase()}-390.png`) })
      }
    }
    await page.setViewportSize({ width: 320, height: 1000 })
    await page.evaluate(() => { document.documentElement.style.fontSize = '200%' })
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
    if (id === 'tabs') {
      const code = gallery.getByRole('region', { name: 'Button F# code', exact: true })
      await code.focus()
      await page.keyboard.press('ArrowRight')
      await expect.poll(() => code.evaluate(el => el.scrollLeft)).toBeGreaterThan(0)
    }
    for (const toolbar of await gallery.locator('[data-docs-example-toolbar="true"]').all()) {
      for (const control of await toolbar.getByRole('tab').or(toolbar.getByRole('button', { name: /^Copy / })).all()) {
        const box = (await control.boundingBox())!
        expect(box.x).toBeGreaterThanOrEqual(0)
        expect(box.x + box.width).toBeLessThanOrEqual(321)
        await expect(control).toBeEnabled()
      }
    }
    if (id.endsWith('-calendar') || id === 'bottom-navigation') {
      const controls = await gallery.locator('[data-docs-example-preview="true"] a:not([role="grid"] a), [data-docs-example-preview="true"] button:not([role="grid"] button)').evaluateAll(elements =>
        elements.filter(el => el.checkVisibility()).map(el => {
          el.scrollIntoView({ block: 'nearest', inline: 'nearest', behavior: 'instant' })
          const box = el.getBoundingClientRect()
          const region = el.closest('.fve-calendar-body')?.getBoundingClientRect()
          return {
            left: box.left, right: box.right, text: el.textContent,
            scrollport: region ? { left: region.left, right: region.right } : null,
          }
        }))
      for (const { left, right, text, scrollport } of controls) {
        if (scrollport) {
          // A genuine two-dimensional grid may contain cards wider than the mobile viewport.
          expect(Math.min(right, scrollport.right) - Math.max(left, scrollport.left), text).toBeGreaterThan(0)
          expect(scrollport.left).toBeGreaterThanOrEqual(0)
          expect(scrollport.right).toBeLessThanOrEqual(321)
        } else {
          expect(left, text).toBeGreaterThanOrEqual(0)
          expect(right, text).toBeLessThanOrEqual(321)
        }
      }
    }
    if (id === 'button' || id === 'month-calendar') await page.screenshot({ path: testInfo.outputPath(`${id}-dark-320-200.png`) })
  })
}

test('denied gallery copying reports failure without losing the source @cross-browser', async ({ page }) => {
  await page.goto('/components/button')
  await page.evaluate(() => {
    navigator.clipboard.writeText = async () => { throw new DOMException('Permission denied', 'NotAllowedError') }
  })
  const example = page.locator('#components-button')
  await example.getByRole('tab', { name: 'Code', exact: true }).click()
  const copy = example.getByRole('button', { name: 'Copy Primary buttons code' })
  await copy.click()
  await expect(copy).toHaveAttribute('data-copy-error', 'true')
  await expect(copy).toHaveText('Copy failed')
  await example.getByRole('tab', { name: 'Code', exact: true }).click()
  await expect(example.locator('[data-docs-copy-source]')).toContainText('fveButton {')
  await example.getByRole('tab', { name: 'Preview', exact: true }).click()
  await expect(example.getByRole('button', { name: 'Create', exact: true })).toHaveCount(3)
})

test('gallery code switches preserve independent edited previews @cross-browser', async ({ page }) => {
  await page.goto('/components/input')
  const name = page.locator('#components-input-panel-preview').getByRole('textbox', { name: 'Email', exact: true })
  const query = page.getByRole('searchbox', { name: 'Search', exact: true })
  await name.fill('Alex Rivera')
  await query.fill('Savings')
  const formToolbar = page.locator('#components-input-panel-preview').locator('..').locator(':scope > [data-docs-example-toolbar="true"]')
  const searchToolbar = page.locator('#components-search-input [data-docs-example-toolbar="true"]')
  await formToolbar.getByRole('tab', { name: 'Code', exact: true }).click()
  await expect(query).toHaveValue('Savings')
  await searchToolbar.getByRole('tab', { name: 'Code', exact: true }).click()
  await formToolbar.getByRole('tab', { name: 'Preview', exact: true }).click()
  await expect(name).toHaveValue('Alex Rivera')
  await searchToolbar.getByRole('tab', { name: 'Preview', exact: true }).click()
  await expect(query).toHaveValue('Savings')
  await expect(page).toHaveURL(/\/components\/input$/)
})
