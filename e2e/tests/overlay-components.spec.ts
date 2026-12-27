import { test, expect } from '../fixture'
import AxeBuilder from '@axe-core/playwright'

for (const [width, scale] of [[1440, 1], [390, 1], [320, 2]]) {
  test(`Floating panel minimizes, dismisses, restores and remains bounded at ${width}px ${scale}x text`, async ({ page }, testInfo) => {
    await page.setViewportSize({ width, height: 900 })
    await page.goto('/components/floating-panel')
    await page.evaluate(scale => { document.documentElement.style.fontSize = `${100 * scale}%` }, scale)
    const preview = page.locator('#components-floating-panel-panel-preview')
    const panel = preview.locator('#workspace-guide')
    await expect(panel).toBeVisible()
    await expect(panel).not.toHaveAttribute('role', 'dialog')
    await expect(page.locator('dialog[open]')).toHaveCount(0)
    await preview.locator('[data-fve-floating-panel-root]').evaluate(root => {
      ;(window as any).__floatingPanelStates = []
      root.addEventListener('fve-floating-panel-state', (event: Event) => {
        ;(window as any).__floatingPanelStates.push((event as CustomEvent).detail)
      })
    })
    const bounds = await panel.evaluate((element, preview) => {
      const panel = element.getBoundingClientRect()
      const boundary = document.querySelector(preview)!.getBoundingClientRect()
      return { left: panel.left, right: panel.right, top: panel.top, bottom: panel.bottom, boundary }
    }, '#components-floating-panel-panel-preview')
    expect(bounds.left).toBeGreaterThanOrEqual(bounds.boundary.left)
    expect(bounds.right).toBeLessThanOrEqual(bounds.boundary.right)
    expect(bounds.top).toBeGreaterThanOrEqual(bounds.boundary.top)
    expect(bounds.bottom).toBeLessThanOrEqual(bounds.boundary.bottom)
    expect(await panel.evaluate(element => element.scrollWidth - element.clientWidth)).toBeLessThanOrEqual(1)
    for (const action of await panel.getByRole('button').all()) {
      const actionBox = await action.boundingBox()
      expect(actionBox).not.toBeNull()
      expect(actionBox!.x).toBeGreaterThanOrEqual(bounds.left)
      expect(actionBox!.x + actionBox!.width).toBeLessThanOrEqual(bounds.right)
    }
    await preview.getByRole('button', { name: 'Minimize Workspace guide', exact: true }).click()
    const open = preview.getByRole('button', { name: 'Open Workspace guide', exact: true })
    await expect(open).toBeVisible()
    await expect(open).toBeFocused()
    await open.click()
    await expect(preview.getByRole('heading', { name: 'Workspace guide', exact: true })).toBeFocused()
    await preview.getByRole('button', { name: 'Dismiss Workspace guide', exact: true }).click()
    const restore = preview.getByRole('button', { name: 'Restore Workspace guide', exact: true })
    await expect(restore).toBeVisible()
    await expect(restore).toBeFocused()
    await restore.click()
    await expect(panel).toBeVisible()
    await expect(preview.getByRole('heading', { name: 'Workspace guide', exact: true })).toBeFocused()
    expect(await page.evaluate(() => (window as any).__floatingPanelStates)).toEqual([
      { id: 'workspace-guide', state: 'minimized' },
      { id: 'workspace-guide', state: 'open' },
      { id: 'workspace-guide', state: 'dismissed' },
      { id: 'workspace-guide', state: 'open' },
    ])
    for (const theme of ['light', 'dark']) {
      await page.evaluate(theme => {
        document.documentElement.classList.toggle('dark', theme === 'dark')
        document.documentElement.dataset.theme = theme
      }, theme)
      expect((await new AxeBuilder({ page }).include('#components-floating-panel-panel-preview').analyze()).violations).toEqual([])
      await preview.screenshot({ path: testInfo.outputPath(`floating-panel-${width}-${scale}-${theme}.png`) })
    }
  })
}

test('Navigation Drawer owns modality, dismissal and opener focus @cross-browser', async ({ page }) => {
  for (const width of [1440, 390]) {
    await page.setViewportSize({ width, height: 900 })
    await page.goto('/components/drawer')
    const open = page.locator('#components-drawer-navigation-panel-preview').getByRole('button', { name: 'Open navigation drawer', exact: true })
    const drawer = page.getByRole('dialog', { name: 'Project navigation', exact: true })
    await open.click()
    await expect(drawer).toBeVisible()
    await expect(drawer).toHaveCSS('padding', '0px')
    const close = drawer.getByRole('button', { name: 'Close navigation', exact: true })
    await expect(close).toBeFocused()
    await expect(drawer.getByRole('heading', { name: 'Project navigation' })).toHaveCSS('width', '1px')
    await page.keyboard.press('Shift+Tab')
    await expect(drawer.getByRole('link', { name: 'Side navigation', exact: true })).toBeFocused()
    await page.keyboard.press('Tab')
    await expect(close).toBeFocused()
    await page.keyboard.press('Escape')
    await expect(drawer).toBeHidden()
    await expect(open).toBeFocused()
    await open.click()
    await close.click()
    await expect(drawer).toBeHidden()
    await expect(open).toBeFocused()
    await open.click()
    await page.mouse.click(width - 5, 450)
    await expect(drawer).toBeHidden()
    await expect(open).toBeFocused()
  }
})

test('Create account drawer ignores drags that cross the backdrop @cross-browser', async ({ page }) => {
  await page.setViewportSize({ width: 1440, height: 900 })
  await page.goto('/examples/application/accounts/new')
  const drawer = page.getByRole('dialog', { name: 'Create account', exact: true })
  const name = drawer.getByRole('textbox', { name: 'Name', exact: true })
  await name.fill('Account draft')
  const field = (await name.boundingBox())!
  const panel = (await drawer.boundingBox())!
  const outside = panel.x - 30
  const inside = field.x + 65
  const y = field.y + field.height / 2
  for (const [start, end] of [[inside, outside], [outside, inside]]) {
    await page.mouse.move(start, y)
    await page.mouse.down()
    await page.mouse.move(end, y, { steps: 8 })
    await page.mouse.up()
    await expect(drawer).toHaveJSProperty('open', true)
    await expect(name).toHaveValue('Account draft')
  }
  await page.mouse.click(outside, y)
  await expect(drawer).toBeHidden()
  await expect(page).toHaveURL(/\/examples\/application\/accounts(?:\?|$)/)
})

for (const [key, fromClose] of [['Shift+Tab', true], ['Tab', false]] as const) {
  test(`Drawer wraps ${key} past disabled fieldset controls @cross-browser`, async ({ page }) => {
    await page.goto('/components/drawer')
    const preview = page.locator('#components-drawer-navigation-panel-preview')
    const drawer = preview.getByRole('dialog', { name: 'Project navigation', exact: true })
    await preview.getByRole('button', { name: 'Open navigation drawer', exact: true }).click()
    await expect(drawer).toBeVisible()
    await drawer.evaluate(dialog => {
      for (const edge of ['first', 'last']) {
        const fieldset = document.createElement('fieldset')
        fieldset.disabled = true
        const input = document.createElement('input')
        input.setAttribute('aria-label', `Disabled at ${edge} edge`)
        fieldset.append(input)
        if (edge === 'first') dialog.prepend(fieldset)
        else dialog.append(fieldset)
      }
    })
    await expect(drawer.getByRole('textbox', { name: 'Disabled at first edge' })).toBeDisabled()
    await expect(drawer.getByRole('textbox', { name: 'Disabled at last edge' })).toBeDisabled()
    const close = drawer.getByRole('button', { name: 'Close navigation', exact: true })
    const last = drawer.getByRole('link', { name: 'Side navigation', exact: true })
    await (fromClose ? close : last).focus()
    await page.keyboard.press(key)
    await expect(fromClose ? last : close).toBeFocused()
  })
}

test('Control tooltips preserve descriptions and disabled keyboard behavior @cross-browser', async ({ page, browserName }) => {
  await page.goto('/components/tooltip')
  const archive = page.locator('#components-tooltip-described-panel-preview').getByRole('button', { name: 'Archive' })
  await expect(archive).toHaveAccessibleDescription('Archived items remain searchable. Moves the item out of active lists.')
  const checkout = page.locator('#components-tooltip-disabled-panel-preview fve-tooltip')
  const submit = checkout.getByRole('button', { name: 'Checkout' })
  await expect(submit).toBeDisabled()
  await expect(submit).toHaveAccessibleDescription('Add a delivery address to check out.')
  await checkout.getByRole('group', { name: 'Checkout' }).hover()
  await expect(checkout.getByRole('tooltip')).toBeVisible()
  await page.mouse.move(0, 0)
  await expect(checkout.getByRole('tooltip')).toBeHidden()
  const delivery = page.locator('#delivery')
  const standard = delivery.getByRole('button', { name: 'Standard' })
  const pickup = delivery.getByRole('button', { name: 'Pickup' })
  await standard.focus()
  await page.keyboard.press('Tab')
  await expect(delivery.getByRole('tooltip')).toHaveText('Express delivery is unavailable in your area.')
  await page.keyboard.press('Enter')
  await page.keyboard.press('Escape')
  await expect(delivery.getByRole('tooltip')).toBeHidden()
  await expect(standard).toHaveAttribute('aria-pressed', 'true')
  await page.keyboard.press(browserName === 'webkit' ? 'Alt+Tab' : 'Tab')
  await expect(pickup).toBeFocused()
  await expect(pickup).toHaveAccessibleDescription('Collect from the store tomorrow.')
  await page.keyboard.press('ArrowLeft')
  await expect(standard).toBeFocused()
})

test('Activation dismisses pending and visible tooltips without blurring the trigger @cross-browser', async ({ page }) => {
  await page.clock.install()
  await page.goto('/components/tooltip')
  const preview = page.locator('#components-tooltip-described-panel-preview')
  const archive = preview.getByRole('button', { name: 'Archive' })
  const tooltip = preview.getByRole('tooltip')

  await archive.click()
  await page.clock.fastForward(500)
  await expect(tooltip).toBeHidden()
  await page.mouse.move(0, 0)
  await archive.hover()
  await expect(tooltip).toBeVisible()
  await page.mouse.down()
  await page.clock.fastForward(500)
  await expect(tooltip).toBeHidden()
  await page.mouse.up()

  await page.mouse.move(0, 0)
  await archive.blur()
  await archive.focus()
  await expect(tooltip).toBeVisible()
  await page.keyboard.press('Enter')
  await expect(tooltip).toBeHidden()
  await expect(archive).toBeFocused()
})

test('Only the first hover in a group waits; keyboard focus is immediate', async ({ page }) => {
  await page.clock.install({ time: new Date('2026-01-01T00:00:00Z') })
  await page.goto('/components/tooltip')
  await page.clock.pauseAt(new Date('2026-01-01T00:01:00Z'))
  const delivery = page.locator('#delivery')
  const tooltip = delivery.getByRole('tooltip')
  await delivery.getByRole('group', { name: 'Express' }).hover()
  await page.clock.runFor(399)
  await expect(tooltip).toBeHidden()
  await page.clock.runFor(1)
  await expect(tooltip).toBeVisible()
  await delivery.getByRole('button', { name: 'Pickup' }).hover()
  await page.clock.runFor(1)
  await expect(tooltip).toHaveText('Collect from the store tomorrow.')
  const preview = page.locator('#components-tooltip-panel-preview')
  await preview.getByRole('button', { name: 'Archive' }).focus()
  await page.clock.runFor(1)
  await expect(preview.getByRole('tooltip')).toBeVisible()
})

test.describe('Touch tooltips', () => {
  test.use({ hasTouch: true, viewport: { width: 320, height: 720 } })
  test('a full-width button retains its layout and follows disabled fieldsets', async ({ page }) => {
    await page.goto('/components/tooltip')
    await page.locator('#components-tooltip-disabled-panel-preview fve-tooltip').evaluate(host => {
      const fieldset = document.createElement('fieldset')
      fieldset.id = 'checkout-fieldset'
      fieldset.style.cssText = 'position:fixed;top:200px;left:10px;width:300px;padding:0;border:0;margin:0;z-index:100'
      const trigger = host.querySelector('button')!
      trigger.classList.add('w-full')
      const baseline = trigger.cloneNode(true) as HTMLButtonElement
      baseline.removeAttribute('id')
      baseline.removeAttribute('aria-describedby')
      baseline.style.removeProperty('anchor-name')
      const before = document.createElement('button')
      before.textContent = 'Before checkout'
      document.body.append(before, fieldset)
      fieldset.append(host, baseline)
    })
    const fieldset = page.locator('#checkout-fieldset')
    const checkout = fieldset.locator('fve-tooltip')
    const button = checkout.getByRole('button', { name: 'Checkout' })
    const baseline = fieldset.locator(':scope > button')
    for (const disabled of [true, false]) {
      await fieldset.evaluate((el, state) => el.querySelectorAll('button').forEach(b => { b.disabled = state }), disabled)
      await expect(baseline).toHaveCSS('width', '300px')
      await expect(button).toHaveCSS('width', '300px')
    }
    const before = page.getByRole('button', { name: 'Before checkout' })
    await fieldset.evaluate(el => el.setAttribute('disabled', ''))
    await before.focus()
    await page.keyboard.press('Tab')
    await expect(checkout.getByRole('group', { name: 'Checkout' })).toBeFocused()
    await expect(checkout.getByRole('tooltip')).toBeVisible()
    await page.keyboard.press('Escape')
    await expect(checkout.getByRole('tooltip')).toBeHidden()
    await button.tap({ force: true })
    await expect(checkout.getByRole('tooltip')).toBeVisible()
    await fieldset.evaluate(el => el.removeAttribute('disabled'))
    await before.focus()
    await page.keyboard.press('Tab')
    await expect(button).toBeFocused()
    await page.keyboard.press('Tab')
    await expect(baseline).toBeFocused()
  })

  test('disabled reasons dismiss outside and enabled choices respond on the first tap', async ({ page }) => {
    await page.goto('/components/tooltip')
    const checkout = page.locator('#components-tooltip-disabled-panel-preview fve-tooltip')
    // Send real touch input even though the focus surface announces aria-disabled.
    await checkout.getByRole('button', { name: 'Checkout' }).tap({ force: true })
    await expect(checkout.getByRole('tooltip')).toBeVisible()
    await page.touchscreen.tap(4, 200)
    await expect(checkout.getByRole('tooltip')).toBeHidden()
    for (const [id, disabled, enabled] of [['delivery', 'Express', 'Pickup'], ['extras', 'Wrap', 'Note']]) {
      const group = page.locator(`#${id}`)
      const choice = group.getByRole('button', { name: disabled })
      await choice.tap({ force: true })
      await expect(group.getByRole('tooltip')).toBeVisible()
      await expect(choice).toHaveAttribute('aria-pressed', 'false')
      const action = group.getByRole('button', { name: enabled })
      await action.tap()
      await expect(action).toHaveAttribute('aria-pressed', 'true')
    }
  })
})

test('Tooltip supplements pointer and keyboard triggers without taking focus @cross-browser', async ({ page }) => {
  await page.goto('/components/tooltip')
  const preview = page.locator('#components-tooltip-panel-preview')
  const trigger = preview.getByRole('button', { name: 'Archive', exact: true })
  const tooltip = preview.getByRole('tooltip')
  await expect(trigger).toHaveAccessibleDescription('Moves the item out of active lists.')
  await trigger.hover()
  await expect(tooltip).toBeVisible()
  await tooltip.hover()
  await expect(tooltip).toBeVisible()
  await expect(trigger).not.toBeFocused()
  await page.keyboard.down('Escape')
  await page.keyboard.down('Escape')
  await page.keyboard.up('Escape')
  await expect(tooltip).toBeHidden()
  await page.mouse.move(0, 0)
  await trigger.hover()
  await tooltip.hover()
  await page.mouse.move(0, 0)
  await expect(tooltip).toBeHidden()
  await trigger.focus()
  await expect(tooltip).toBeVisible()
  await page.keyboard.press('Escape')
  await expect(tooltip).toBeHidden()
  await expect(trigger).toBeFocused()
  expect((await new AxeBuilder({ page }).include('#components-tooltip-panel-preview').analyze()).violations).toEqual([])

  const bottomPreview = page.locator('#components-tooltip-bottom-panel-preview')
  const bottomTrigger = bottomPreview.getByRole('button', { name: 'Archive', exact: true })
  await expect(bottomPreview.locator('kbd')).toHaveCount(0)
  await bottomTrigger.evaluate(element => element.scrollIntoView({ block: 'center' }))
  await bottomTrigger.focus()
  const bottomTooltip = bottomPreview.getByRole('tooltip')
  await expect(bottomTooltip).toBeVisible()
  const triggerBounds = await bottomTrigger.boundingBox()
  const tooltipBounds = await bottomTooltip.boundingBox()
  expect(tooltipBounds!.y).toBeGreaterThanOrEqual(triggerBounds!.y + triggerBounds!.height)
  await page.keyboard.press('Escape')
  await expect(bottomTooltip).toBeHidden()
  await expect(bottomTrigger).toBeFocused()

  const navigation = page.getByRole('complementary', { name: 'Documentation navigation', exact: true })
  await navigation.getByRole('link', { name: 'Popover', exact: true }).click()
  await expect(page).toHaveURL('/components/popover')
  await navigation.getByRole('link', { name: 'Tooltip', exact: true }).click()
  await expect(page).toHaveURL('/components/tooltip')
  await expect(trigger).toHaveAccessibleDescription('Moves the item out of active lists.')
  await trigger.focus()
  await expect(tooltip).toBeVisible()
  await page.keyboard.press('Escape')
  await expect(tooltip).toBeHidden()
})

test('Popover stays hidden when closed and preserves caller grid or flex layout when open @cross-browser', async ({ page }) => {
  await page.goto('/components/popover')
  const trigger = page.getByRole('button', { name: 'Profile details', exact: true })
  const panel = page.locator('#profile-popover-content')
  await expect(panel).toBeHidden()
  for (const layout of ['grid', 'flex']) {
    await panel.evaluate((el, layout) => {
      el.classList.remove('grid', 'flex')
      el.classList.add(layout)
    }, layout)
    await expect(panel).toBeHidden()
    for (let repeat = 0; repeat < 2; repeat++) {
      await trigger.click()
      await expect(panel).toBeVisible()
      await expect(panel).toHaveCSS('display', layout)
      await expect(panel).toHaveCSS('row-gap', '12px')
      await expect(panel).toHaveCSS('padding', '16px')
      await trigger.click()
      await expect(panel).toBeHidden()
    }
    await trigger.click()
    await page.keyboard.press('Escape')
    await expect(panel).toBeHidden()
    await expect(trigger).toBeFocused()
    await trigger.click()
    await page.getByRole('heading', { name: 'Popover', exact: true }).click()
    await expect(panel).toBeHidden()
  }
})

test('Popover morphs server content without losing its trigger, placement or focus @cross-browser', async ({ page }) => {
  await page.goto('/components/popover')
  const trigger = page.getByRole('button', { name: 'Availability', exact: true })
  const panel = page.getByRole('dialog', { name: 'Availability' })
  const toggle = panel.getByRole('button')
  await trigger.click()
  await expect(toggle).toBeFocused()
  const original = await panel.elementHandle()
  const placement = await panel.getAttribute('style')
  await page.keyboard.press('Enter')
  await expect(toggle).toHaveText('Show summary')
  await expect(toggle).toBeFocused()
  expect(await original.evaluate(el => el.isConnected && el.matches(':popover-open'))).toBe(true)
  await expect(panel).toHaveAttribute('style', placement!)
  await expect(panel).toHaveCSS('display', 'grid')
  await expect(trigger).toHaveAttribute('aria-expanded', 'true')

  // Hold the next response until the user has dismissed the panel.
  let release!: () => void
  const hold = new Promise<void>(resolve => { release = resolve })
  await page.route('**/components/popover/availability*', async route => {
    await hold
    await route.continue()
  })
  const requested = page.waitForRequest('**/components/popover/availability*')
  await page.keyboard.press('Enter')
  await requested
  await page.keyboard.press('Escape')
  await expect(trigger).toBeFocused()
  release()
  await expect(page.locator('#availability-toggle')).toHaveText('Show locations')
  await expect(panel).toBeHidden()
  await expect(trigger).toBeFocused()
})

test('Popover owns top-layer dismissal and ordinary form focus @cross-browser', async ({ page, browserName }) => {
  await page.setViewportSize({ width: 390, height: 844 })
  await page.goto('/components/popover')
  const preview = page.locator('#components-popover-focus-panel-preview')
  const trigger = preview.getByRole('button', { name: 'Preview size', exact: true })
  await trigger.click()
  const dialog = page.getByRole('dialog', { name: 'Preview size', exact: true })
  await expect(dialog).toBeVisible()
  const width = dialog.getByRole('spinbutton', { name: 'Width', exact: true })
  const height = dialog.getByRole('spinbutton', { name: 'Height', exact: true })
  const sample = preview.getByLabel('Size preview', { exact: true })
  await expect(width).toBeFocused()
  await width.fill('300')
  await width.press('Tab')
  await expect(height).toBeFocused()
  await height.fill('160')
  await expect(sample).toHaveCSS('height', '160px')
  await expect.poll(() => sample.evaluate(el => (el as HTMLElement).style.width)).toBe('300px')
  await height.press(browserName === 'webkit' ? 'Alt+Tab' : 'Tab')
  const reset = dialog.getByRole('button', { name: 'Reset size', exact: true })
  await expect(reset).toBeFocused()
  await reset.press('Space')
  await expect(width).toHaveValue('240')
  await expect(height).toHaveValue('120')
  await expect(sample).toHaveCSS('height', '120px')
  const bounds = (await dialog.boundingBox())!
  expect(bounds.x).toBeGreaterThanOrEqual(0)
  expect(bounds.x + bounds.width).toBeLessThanOrEqual(390)
  await page.keyboard.press('Escape')
  await expect(dialog).toBeHidden()
  await expect(trigger).toBeFocused()
  expect((await new AxeBuilder({ page }).include('#components-popover-panel-preview').analyze()).violations).toEqual([])
  await page.setViewportSize({ width: 320, height: 1000 })
  await page.locator('html').evaluate(el => el.style.fontSize = '200%')
  const infoTrigger = page.locator('#components-popover-panel-preview').getByRole('button', { name: 'Profile details', exact: true })
  await infoTrigger.press('Enter')
  const info = page.getByRole('dialog', { name: 'Profile details', exact: true })
  await expect(info).toBeVisible()
  await expect(info).toBeFocused()
  expect(await info.evaluate(el => el.scrollWidth - el.clientWidth)).toBeLessThanOrEqual(1)
  expect((await new AxeBuilder({ page }).include('[data-docs-layout="gallery"]').analyze()).violations).toEqual([])
  await page.keyboard.press('Escape')
  await expect(infoTrigger).toBeFocused()
})

test('Message rows remain accessible layout-only content @cross-browser', async ({ page }) => {
  await page.goto('/components/message')
  await expect(page.getByRole('article', { name: /^Message from / })).toHaveCount(4)
  expect((await new AxeBuilder({ page }).include('[data-docs-layout="gallery"]').analyze()).violations).toEqual([])
})

test('Consumer-authored checklists retain native destinations and Floating panel recovery @cross-browser', async ({ page }) => {
  await page.goto('/components/floating-panel')
  const preview = page.locator('#components-floating-panel-checklist-panel-preview')
  await expect(preview.getByRole('heading', { name: 'Setup checklist', exact: true })).toBeVisible()
  await expect(preview.getByRole('link', { name: 'Open examples', exact: true })).toHaveAttribute('href', '/examples')
  await preview.getByRole('button', { name: 'Dismiss Setup checklist', exact: true }).click()
  const restore = preview.getByRole('button', { name: 'Restore Setup checklist', exact: true })
  await expect(restore).toBeFocused()
  await restore.click()
  await expect(preview.getByRole('heading', { name: 'Setup checklist', exact: true })).toBeFocused()
})

test('Notification keeps only the latest server-confirmed instance @cross-browser', async ({ page }) => {
  await page.goto('/components/notification')
  const preview = page.locator('#components-notification-panel-preview')
  const region = preview.locator('[data-fve-notification-region]')
  const notifications = region.locator('[data-fve-notification]')
  const trigger = preview.getByRole('button', { name: 'Show notification', exact: true })

  await expect(notifications).toHaveCount(0)
  for (let sequence = 1; sequence <= 4; sequence++) {
    const response = page.waitForResponse(response => new URL(response.url()).pathname === '/components/notifications/show' && response.request().method() === 'POST')
    await trigger.click()
    expect((await response).status()).toBe(200)
    await expect(notifications).toHaveCount(1)
    await expect(region.locator(`#saved-notification-${sequence}`)).toBeVisible()
    if (sequence > 1) await expect(region.locator(`#saved-notification-${sequence - 1}`)).toHaveCount(0)
  }
  await expect(notifications.getByRole('status')).toContainText('Your changes are ready.')
  await expect(region).not.toHaveAttribute('data-fve-notification-limit')
  await expect(region).not.toHaveAttribute('data-fve-notification-expanded')

  await region.evaluate(element => {
    ;(window as any).__dismissedNotification = null
    element.addEventListener('fve-notification-dismiss', (event: Event) => {
      ;(window as any).__dismissedNotification = (event as CustomEvent).detail
    }, { once: true })
  })
  const dismissed = region.locator('#saved-notification-4')
  await dismissed.getByRole('button', { name: 'Dismiss Changes saved', exact: true }).focus()
  await dismissed.getByRole('button', { name: 'Dismiss Changes saved', exact: true }).click()
  await expect(notifications).toHaveCount(0)
  expect(await page.evaluate(() => (window as any).__dismissedNotification)).toEqual({ id: 'saved-notification-4', reason: 'dismiss' })
  expect(await page.evaluate(() => document.activeElement?.closest('#saved-notification-4') === null)).toBe(true)

  await trigger.click()
  await expect(notifications).toHaveCount(1)
  await expect(region.locator('#saved-notification-5')).toBeVisible()

  const actions = page.locator('#components-notification-actions-panel-preview')
  await expect(actions.locator('[data-fve-notification-persistent="true"]')).toHaveCount(1)
  await actions.getByRole('button', { name: 'Undo', exact: true }).click()
  await expect(actions.getByRole('status')).toContainText('The invitation remains pending.')
  expect((await new AxeBuilder({ page }).include('#components-notification-panel-preview').analyze()).violations).toEqual([])
})

test('Notification lifetimes use elapsed foreground time and the custom example can be replayed @cross-browser', async ({ page }) => {
  await page.clock.install()
  await page.goto('/components/notification')
  const preview = page.locator('#components-notification-panel-preview')
  await preview.getByRole('button', { name: 'Show notification', exact: true }).click()
  const notification = preview.locator('#saved-notification-1')
  await expect(notification).toBeVisible()
  // A blocked event loop delivers overdue intervals once, not once per missed tick.
  await page.clock.fastForward(6000)
  await expect(notification).toHaveCount(0, { timeout: 500 })

  const timing = page.locator('#components-notification-timing-panel-preview')
  const custom = timing.locator('[data-fve-notification]')
  const trigger = timing.getByRole('button', { name: 'Show 3-second notification', exact: true })
  await expect(custom).toHaveCount(0)
  const shown = page.waitForResponse(response => new URL(response.url()).pathname === '/components/notifications/show-timed' && response.request().method() === 'POST')
  await trigger.click()
  expect((await shown).status()).toBe(200)
  await expect(custom).toHaveAttribute('id', 'review-notification-1')
  await expect(custom).toHaveAttribute('data-fve-notification-ttl', '3000')
  await expect(custom).toContainText('Review needed')
  await page.clock.fastForward(2000)
  await expect(custom).toBeVisible()
  await page.clock.fastForward(1500)
  await expect(custom).toHaveCount(0, { timeout: 500 })
  await trigger.click()
  await expect(custom).toHaveCount(1)
  await expect(custom).toHaveAttribute('id', 'review-notification-2')
  await expect(custom).toBeVisible()
})

test('Notification pauses for hover and focus and works after navigation @cross-browser', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' })
  await page.clock.install()
  await page.bringToFront()
  await page.goto('/components/notification')
  const preview = page.locator('#components-notification-panel-preview')
  const show = preview.getByRole('button', { name: 'Show notification', exact: true })
  await show.click()
  const first = preview.locator('#saved-notification-1')
  await first.getByRole('status').hover()
  await page.clock.runFor(5200)
  await expect(first).toBeVisible()
  const dismiss = first.getByRole('button', { name: 'Dismiss Changes saved', exact: true })
  await dismiss.focus()
  await expect(dismiss).toBeFocused()
  await show.hover()
  await page.clock.runFor(5200)
  await expect(first).toBeVisible()
  await show.focus()
  await expect(show).toBeFocused()
  // Expiry depends on active browser time, not CI scheduling between interval callbacks.
  await page.clock.runFor(5000)
  await expect(first).toHaveCount(0, { timeout: 5500 })

  await page.locator('#nav-components-badge').click()
  await expect(page).toHaveURL(/\/components\/badge$/)
  const documentResponse = page.waitForResponse(response => response.request().headers()['datastar-request'] === 'true' && new URL(response.url()).pathname === '/components/notification')
  await page.locator('#nav-components-notification').click()
  expect((await documentResponse).headers()['content-type']).toContain('text/event-stream')
  const notification = preview.locator('[data-fve-notification]')
  await expect(notification).toHaveCount(0)
  await show.click()
  await expect(notification).toHaveCount(1)
  await expect(notification.getByRole('status')).toContainText('Your changes are ready.')
  await notification.getByRole('status').hover()
  await page.clock.runFor(1200)
  await expect(notification).toBeVisible()
})

test('Notification stays bottom-end, readable, and motion-safe at narrow 200% text', async ({ page }, testInfo) => {
  await page.setViewportSize({ width: 320, height: 900 })
  await page.emulateMedia({ reducedMotion: 'reduce' })
  await page.goto('/components/notification')
  await page.evaluate(() => { document.documentElement.style.fontSize = '200%' })
  const preview = page.locator('#components-notification-panel-preview')
  const trigger = preview.getByRole('button', { name: 'Show notification', exact: true })
  await trigger.click()
  const region = preview.locator('[data-fve-notification-region]')
  const notifications = region.locator('[data-fve-notification]')
  await expect(notifications).toHaveCount(1)
  await notifications.getByRole('button', { name: 'Dismiss Changes saved', exact: true }).focus()
  const [icon, message, dismiss] = await notifications.evaluate(card =>
    Array.from(card.children, child => child.getBoundingClientRect().toJSON()))
  expect(icon.width).toBeGreaterThan(0)
  expect(icon.right).toBeLessThanOrEqual(message.left)
  expect(message.width).toBeGreaterThan(0)
  expect(message.right).toBeLessThanOrEqual(dismiss.left)

  const layout = await region.evaluate((element, previewSelector) => {
    const region = element.getBoundingClientRect()
    const preview = document.querySelector(previewSelector)!.getBoundingClientRect()
    return {
      region: { left: region.left, right: region.right, top: region.top, bottom: region.bottom },
      preview: { left: preview.left, right: preview.right, top: preview.top, bottom: preview.bottom },
      overflow: element.scrollWidth - element.clientWidth,
    }
  }, '#components-notification-panel-preview')
  expect(layout.region.right).toBeLessThanOrEqual(layout.preview.right)
  expect(layout.region.top).toBeGreaterThanOrEqual(layout.preview.top)
  expect(layout.region.bottom).toBeLessThanOrEqual(layout.preview.bottom)
  expect(layout.region.left).toBeGreaterThanOrEqual(layout.preview.left)
  expect(layout.overflow).toBeLessThanOrEqual(1)
  expect(await notifications.evaluate(element => getComputedStyle(element).transitionProperty)).toBe('none')

  for (const theme of ['light', 'dark']) {
    await page.evaluate(theme => {
      document.documentElement.classList.toggle('dark', theme === 'dark')
      document.documentElement.dataset.theme = theme
    }, theme)
    expect((await new AxeBuilder({ page }).include('#components-notification-panel-preview').analyze()).violations).toEqual([])
    await preview.screenshot({ path: testInfo.outputPath(`notification-320-200-${theme}.png`) })
  }
})
