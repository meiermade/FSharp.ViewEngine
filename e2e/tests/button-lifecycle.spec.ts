import { test, expect } from '@playwright/test'

test('Number Input keeps its joined borders and dimensions during initialization @cross-browser', async ({ page }) => {
  let release!: () => void
  const held = new Promise<void>(resolve => { release = resolve })
  await page.route('**/js/app*.js', async route => {
    await held
    await route.continue()
  })
  const group = page.locator('fve-number-input').first()
  const geometry = () => group.locator('button, input').evaluateAll(controls => controls.map(el => {
    const style = getComputedStyle(el)
    const { width, height, left } = el.getBoundingClientRect()
    return { width, height, offset: left - el.closest('fve-number-input')!.getBoundingClientRect().left,
      border: style.borderWidth, color: style.borderColor, radius: style.borderRadius }
  }))
  try {
    await page.goto('/components/number-input', { waitUntil: 'commit' })
    const increase = group.getByRole('button', { name: 'Increase' })
    await expect(increase).toHaveCSS('border-top-width', '1px')
    await expect(group.locator('button[data-fve-button-control]')).toHaveCount(2)
    const locked = page.locator('fve-number-input').filter({ has: page.getByRole('spinbutton', { name: 'Reserved' }) })
    await expect(locked.getByRole('button', { name: 'Decrease' })).toBeDisabled()
    const initial = await geometry()
    expect(initial).toHaveLength(3)
    release()
    await page.waitForFunction(() => customElements.get('fve-number-input') !== undefined)
    await expect.poll(geometry).toEqual(initial)
    await increase.click()
    await expect(group.getByRole('spinbutton')).toHaveValue('3')
  } finally {
    release()
  }
})

test('Form actions reset the field and submit the edited value @cross-browser', async ({ page }) => {
  await page.goto('/components/button')
  const preview = page.locator('#components-button-form-panel-preview')
  const field = preview.getByRole('textbox', { name: 'Icon name', exact: true })
  const reset = preview.getByRole('button', { name: 'Reset', exact: true })
  await expect(reset).toHaveCSS('height', '32px')
  await expect(reset).toHaveCSS('padding-left', '10px')
  await expect(reset).toHaveCSS('box-shadow', 'none')
  await field.fill('Changed')
  await reset.click()
  await expect(field).toHaveValue('Arrow')
  await page.keyboard.press('Tab')
  await reset.focus()
  await expect(reset).toBeFocused()
  await expect.poll(() => reset.evaluate(el => getComputedStyle(el).boxShadow)).not.toBe('none')
  await field.fill('Calendar')
  await preview.getByRole('button', { name: 'Search', exact: true }).click()
  await expect(page).toHaveURL('/components/icon?search=Calendar')
})

test('Button keeps native validation, submitter overrides, reset and disabled fieldsets @cross-browser', async ({ page }) => {
  await page.goto('/components/button')
  await page.evaluate(() => {
    const fixture = document.createElement('section')
    fixture.id = 'button-native-contract'
    fixture.innerHTML = `<form id="button-contract-form" action="/components/button" method="get"><input name="account" aria-label="Contract account" required></form>
      <fieldset disabled></fieldset>`
    const native = document.querySelector('#components-button-sizes-panel-preview button')!
    for (const label of ['save', 'reset', 'disabled']) {
      const control = native.cloneNode(true) as HTMLButtonElement
      control.querySelector('[data-fve-button-content]')!.textContent = 'Contract ' + label
      control.type = label === 'reset' ? 'reset' : 'submit'
      control.setAttribute('form', 'button-contract-form')
      if (label === 'save') {
        control.name = 'action'; control.value = 'save'
        control.formAction = '/components/button'; control.formMethod = 'get'
      }
      const parent = label === 'disabled' ? fixture.querySelector('fieldset')! : fixture
      parent.append(control)
    }
    fixture.querySelector('form')!.addEventListener('submit', event => {
      event.preventDefault()
      const submitter = (event as SubmitEvent).submitter as HTMLButtonElement
      fixture.dataset.submission = JSON.stringify({
        tag: submitter.tagName,
        action: new URL(submitter.formAction).pathname,
        method: submitter.formMethod,
        values: [...new FormData(submitter.form!, submitter)],
      })
    })
    document.body.append(fixture)
  })
  const fixture = page.locator('#button-native-contract')
  const save = fixture.getByRole('button', { name: 'Contract save', exact: true })
  const account = fixture.getByRole('textbox', { name: 'Contract account' })
  await save.click()
  await expect(account).toBeFocused()
  await expect(fixture).not.toHaveAttribute('data-submission')
  await account.fill('Cash')
  await save.focus()
  await page.keyboard.press('Enter')
  await expect(fixture).toHaveAttribute('data-submission', JSON.stringify({ tag: 'BUTTON', action: '/components/button', method: 'get', values: [['account', 'Cash'], ['action', 'save']] }))
  await fixture.getByRole('button', { name: 'Contract reset', exact: true }).click()
  await expect(account).toHaveValue('')
  await expect(fixture.getByRole('button', { name: 'Contract disabled', exact: true })).toBeDisabled()
  await save.evaluate(el => el.setAttribute('disabled', ''))
  await expect(save).toBeDisabled()
  await save.evaluate(el => el.removeAttribute('disabled'))
  await expect(save).toBeEnabled()
  await save.evaluate(el => el.setAttribute('hidden', ''))
  await expect(save).toBeHidden()
})

test('Button preserves its native control through server morphs and reconnects @cross-browser', async ({ page }) => {
  const raw = await (await page.request.get('/components/button')).text()
  await page.goto('/components/button')
  const region = page.locator('#components-button-basic-panel-preview')
  const button = region.getByRole('button')
  const initial = await button.elementHandle()
  const replacement = await page.evaluate(raw => {
    const doc = new DOMParser().parseFromString(raw, 'text/html')
    const host = doc.querySelector('#components-button-basic-panel-preview button')!
    const large = doc.querySelector('#components-button-sizes-panel-preview button.fve-control-large')!
    host.className = large.className
    host.setAttribute('style', large.getAttribute('style')!)
    host.querySelector('[data-fve-button-content]')!.innerHTML = '<strong>Synced</strong><span aria-hidden="true"> ✓</span>'
    return host.outerHTML
  }, raw)
  let requests = 0
  await page.route('**/components/button/settled*', async route => {
    requests++
    await route.fulfill({ status: 200, contentType: 'text/event-stream', body: `event: datastar-patch-elements\ndata: selector #components-button-basic-panel-preview button\ndata: elements ${replacement}\n\n` })
  })
  await button.focus()
  await page.keyboard.press('Space')
  await expect(button).toHaveAccessibleName('Synced')
  expect(await button.evaluate((current, original) => current === original, initial)).toBe(true)
  await expect(button).toBeEnabled()
  await expect(button).toBeFocused()
  await expect(button).toHaveCSS('height', '36px')
  await expect(button.locator('strong')).toHaveText('Synced')
  await expect(region.locator('fve-button')).toHaveCount(0)
  await expect(button.locator('button')).toHaveCount(0)
  await button.click()
  await expect.poll(() => requests).toBe(2)
  await expect(button).toBeEnabled()
  await expect(region.getByRole('button')).toHaveCount(1)
  // A disconnected/reconnected instance must retain the latest server-owned content, not its initial children.
  await button.evaluate(el => { const parent = el.parentElement!; el.remove(); parent.append(el) })
  await expect(button).toHaveAccessibleName('Synced')
  await button.click()
  await expect.poll(() => requests).toBe(3)
  await expect(button).toBeEnabled()
})

test('new buttons keep their settled border during Dialog/Drawer navigation @cross-browser', async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'dark', reducedMotion: 'no-preference' })
  await page.goto('/components/drawer')
  const drawer = page.getByRole('button', { name: 'Open drawer', exact: true })
  await expect(drawer).toBeVisible()
  await expect.poll(() => drawer.evaluate(button => button.getAnimations().length)).toBe(0)
  const border = await drawer.evaluate(button => getComputedStyle(button).borderTopColor)
  await page.evaluate(() => {
    const state = window as Window & { buttonEntryFrames: { id: string; border: string }[]; buttonEntrySampling: boolean }
    state.buttonEntryFrames = []
    state.buttonEntrySampling = true
    const sample = () => {
      for (const id of ['default-dialog-trigger', 'default-drawer-trigger']) {
        const button = document.getElementById(id)
        if (button) state.buttonEntryFrames.push({ id, border: getComputedStyle(button).borderTopColor })
      }
      if (state.buttonEntrySampling) requestAnimationFrame(sample)
    }
    requestAnimationFrame(sample)
  })
  for (const component of ['dialog', 'drawer', 'dialog', 'drawer']) {
    await page.locator(`#nav-components-${component}`).click()
    await expect(page).toHaveURL(`/components/${component}`)
    await expect(page.getByRole('button', { name: `Open ${component}`, exact: true })).toBeVisible()
    await page.evaluate(() => new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))))
  }
  const frames = await page.evaluate(() => {
    const state = window as Window & { buttonEntryFrames: { id: string; border: string }[]; buttonEntrySampling: boolean }
    state.buttonEntrySampling = false
    return state.buttonEntryFrames
  })
  expect(new Set(frames.map(frame => frame.id))).toEqual(new Set(['default-dialog-trigger', 'default-drawer-trigger']))
  expect(frames.filter(frame => frame.border !== border)).toEqual([])
  await page.mouse.move(0, 0)
  const restingFill = await drawer.evaluate(button => getComputedStyle(button).backgroundImage)
  await drawer.hover()
  await expect(drawer).not.toHaveCSS('background-image', restingFill)
  await expect(drawer).toHaveCSS('border-top-color', border)
})
