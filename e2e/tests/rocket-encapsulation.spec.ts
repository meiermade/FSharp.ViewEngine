import { test, expect } from '@playwright/test'

test('Rocket enhancement keeps caller bindings outside private per-instance state @cross-browser', async ({ page }) => {
  await page.route(/\/js\/app(?:-[A-Z0-9]{8})?\.js$/, route => route.fulfill({ status: 200, contentType: 'text/javascript', body: "import { rocket } from '/examples/js/datastar-rocket.1.0.5.js'; window.defineScopeProbe = rocket;" }))
  await page.goto('/components/card')
  await page.waitForFunction(() => typeof (window as any).defineScopeProbe === 'function')
  await page.evaluate(() => {
    ;(window as any).defineScopeProbe('fve-caller-scope-probe', {
      mode: 'light',
      setup: ({ host, $$, effect, cleanup }: any) => {
        $$('open', false)
        effect(() => host.setAttribute('data-open', String($$.open)))
        const click = () => { $$.open = !$$.open }
        host.addEventListener('click', click)
        cleanup(() => host.removeEventListener('click', click))
      },
    })
    const fragment = document.createElement('section')
    fragment.innerHTML = `<fve-caller-scope-probe id="scope-first"><div data-signals__root__ifmissing="{callerDraft: 'Caller draft'}"><input aria-label="Caller draft" data-bind="callerDraft"><button type="button">First instance</button></div></fve-caller-scope-probe><fve-caller-scope-probe id="scope_first"><button type="button">Second instance</button></fve-caller-scope-probe><output aria-label="Outer draft" data-text="$callerDraft"></output>`
    document.querySelector('main')!.prepend(fragment)
  })
  await expect(page.getByRole('textbox', { name: 'Caller draft', exact: true })).toHaveValue('Caller draft')
  await expect(page.getByLabel('Outer draft', { exact: true })).toHaveText('Caller draft')
  await page.getByRole('button', { name: 'First instance', exact: true }).click()
  await expect(page.locator('#scope-first')).toHaveAttribute('data-open', 'true')
  await expect(page.locator('#scope_first')).toHaveAttribute('data-open', 'false')
  await page.getByRole('textbox', { name: 'Caller draft', exact: true }).fill('Edited outside private state')
  await expect(page.getByLabel('Outer draft', { exact: true })).toHaveText('Edited outside private state')
  await page.locator('#scope-first').evaluate(host => host.dispatchEvent(new Event('datastar-scope-children')))
  await expect(page.getByLabel('Outer draft', { exact: true })).toHaveText('Edited outside private state')
  await expect(page.locator('#scope-first')).toHaveAttribute('data-open', 'true')
})

test('Native buttons and Chart retain application bindings in their content @cross-browser', async ({ page }) => {
  await page.goto('/components/button')
  await page.evaluate(() => {
    const region = document.createElement('section')
    region.innerHTML = ['button', 'chart'].map(kind => `<${kind === 'chart' ? 'fve-chart' : 'button'} id="${kind}-caller-binding" ${kind === 'chart' ? 'aria-label="Bound chart fallback" options="{}" empty="true"' : ''}><span data-signals__root="{${kind}Draft: 'Caller draft'}"><span data-text="$${kind}Draft"></span></span></${kind === 'chart' ? 'fve-chart' : 'button'}><input aria-label="Projected ${kind} draft" data-bind="${kind}Draft"><output aria-label="Shared ${kind} draft" data-text="$${kind}Draft"></output>`).join('')
    document.querySelector('main')!.prepend(region)
  })
  for (const kind of ['button', 'chart']) {
    const content = page.locator(`#${kind}-caller-binding [data-text]`)
    await expect(content).toHaveText('Caller draft')
    await expect(page.getByLabel(`Shared ${kind} draft`, { exact: true })).toHaveText('Caller draft')
    await page.getByRole('textbox', { name: `Projected ${kind} draft`, exact: true }).fill('Edited by the application')
    await expect(content).toHaveText('Edited by the application')
    await expect(page.getByLabel(`Shared ${kind} draft`, { exact: true })).toHaveText('Edited by the application')
  }
})

test('Checkbox follows authoritative mixed state on the same native node @cross-browser', async ({ page }) => {
  await page.goto('/components/checkbox')
  const checkbox = page.getByRole('checkbox', { name: 'Select all items', exact: true })
  await expect(checkbox).toHaveJSProperty('indeterminate', true)
  await checkbox.evaluate(el => { (window as any).mixedNativeNode = el })
  let markup = ''
  await page.route('**/components/checkbox?mixed-patch=*', route => route.fulfill({
    status: 200, contentType: 'text/event-stream', body: `event: datastar-patch-elements\ndata: elements ${markup}\n\n`,
  }))
  for (const mixed of [false, true, false]) {
    markup = await checkbox.evaluate((el, mixed) => {
      const owner = el.closest('fve-checkbox') || el
      const clone = owner.cloneNode(true) as HTMLElement
      const field = (clone.matches('input') ? clone : clone.querySelector('input')) as HTMLInputElement
      clone.setAttribute('indeterminate', String(mixed))
      field.setAttribute('checked', '')
      field.removeAttribute('data-init')
      if (mixed && clone === field) field.setAttribute('data-init', 'el.indeterminate = true')
      const trigger = document.createElement('button')
      trigger.textContent = 'Patch mixed state'
      trigger.setAttribute('data-on:click', `@get('/components/checkbox?mixed-patch=${mixed}')`)
      document.querySelector('#mixed-state-patch')?.remove()
      trigger.id = 'mixed-state-patch'
      document.body.append(trigger)
      return clone.outerHTML
    }, mixed)
    await page.getByRole('button', { name: 'Patch mixed state', exact: true }).click()
    await expect(checkbox).toHaveJSProperty('indeterminate', mixed)
    await expect(checkbox).toBeChecked()
    expect(await checkbox.evaluate(el => el === (window as any).mixedNativeNode)).toBe(true)
  }
})

for (const multiple of [false, true]) {
  test(`${multiple ? 'MultiToggleGroup' : 'ToggleGroup'} retains values on reconnect and honors native reset cancellation @cross-browser`, async ({ page }) => {
    await page.goto('/components/toggle-group')
    const group = page.locator(multiple ? '#components-formatting-group' : '#components-alignment-group')
    await group.evaluate(el => {
      const form = document.createElement('form')
      form.id = 'toggle-reset-regression'
      el.before(form)
      form.append(el)
    })
    const form = page.locator('#toggle-reset-regression')
    const values = () => form.evaluate(el => [...new FormData(el as HTMLFormElement).values()])
    await group.getByRole('button', { name: multiple ? 'Italic' : 'Center', exact: true }).click()
    const changed = multiple ? ['bold', 'italic'] : ['center']
    await expect.poll(values).toEqual(changed)
    const chosen = group.getByRole('button', { name: multiple ? 'Italic' : 'Center', exact: true })
    for (let reconnect = 0; reconnect < 2; reconnect++) {
      await group.evaluate(owner => {
        const parent = owner.parentNode!, next = owner.nextSibling
        owner.remove()
        parent.insertBefore(owner, next)
      })
      await expect.poll(values).toEqual(changed)
      await expect(chosen).toHaveAttribute('aria-pressed', 'true')
    }
    await form.evaluate(el => {
      el.addEventListener('reset', event => event.preventDefault(), { once: true })
      ;(el as HTMLFormElement).reset()
    })
    await expect.poll(values).toEqual(changed)
    await form.evaluate(el => (el as HTMLFormElement).reset())
    await expect.poll(values).toEqual(multiple ? ['bold'] : ['left'])
    if (!multiple) await group.evaluate(owner => owner.setAttribute('allow-empty', ''))
    await group.getByRole('button', { name: multiple ? 'Bold' : 'Left', exact: true }).click()
    await expect.poll(values).toEqual([])
    await group.evaluate(owner => {
      const parent = owner.parentNode!, next = owner.nextSibling
      owner.remove()
      parent.insertBefore(owner, next)
    })
    await expect.poll(values).toEqual([])
    await expect(group.getByRole('button', { pressed: true })).toHaveCount(0)
    await form.evaluate(el => (el as HTMLFormElement).reset())
    await expect.poll(values).toEqual(multiple ? ['bold'] : ['left'])
    await expect(group.getByRole('button', { name: multiple ? 'Bold' : 'Left', exact: true })).toHaveAttribute('aria-pressed', 'true')
  })
}

for (const multiple of [false, true]) {
  test(`${multiple ? 'MultiSelect' : 'Select'} retains native values through reconnect and canceled reset @cross-browser`, async ({ page }) => {
    await page.goto('/components/select?fixtures=1')
    const region = page.locator(multiple ? '#components-multiple-select-form-region' : '#components-select-form-region')
    const form = region.locator('form')
    const values = () => form.evaluate(el => [...new FormData(el as HTMLFormElement).values()])
    const trigger = region.getByRole(multiple ? 'button' : 'combobox', { name: multiple ? 'Reviewers' : 'Status', exact: true })
    await trigger.click()
    await region.getByRole('option', { name: multiple ? 'Jamie Lee' : 'Pending', exact: true }).click()
    if (multiple) await trigger.press('Escape')
    await expect.poll(values).toEqual([multiple ? 'jamie' : 'pending'])
    await region.locator('fve-select').evaluate(owner => {
      const parent = owner.parentNode!, next = owner.nextSibling
      owner.remove()
      parent.insertBefore(owner, next)
    })
    await expect.poll(values).toEqual([multiple ? 'jamie' : 'pending'])
    await expect(trigger).toContainText(multiple ? 'Jamie Lee' : 'Pending')
    await form.evaluate(el => {
      el.addEventListener('reset', event => event.preventDefault(), { once: true })
      ;(el as HTMLFormElement).reset()
    })
    await expect.poll(values).toEqual([multiple ? 'jamie' : 'pending'])
    await form.evaluate(el => (el as HTMLFormElement).reset())
    await expect.poll(values).toEqual(multiple ? [] : [''])
  })
}

for (const component of ['select', 'time-picker', 'number-input', 'carousel']) {
  test(`${component} retains interactive state when the server repeats the preview @cross-browser`, async ({ page }) => {
    await page.emulateMedia({ reducedMotion: 'reduce' })
    const response = await page.goto(`/components/${component}`)
    const id = `components-${component}-default-panel-preview`
    const preview = page.locator(`#${id}`)
    const html = await page.evaluate(({ id, source }) => {
      const original = new DOMParser().parseFromString(source, 'text/html').getElementById(id)!
      original.dataset.repeated = 'true'
      const refresh = document.createElement('button')
      refresh.id = 'repeat-preview'
      refresh.setAttribute('data-on:click', `@get('${location.pathname}?repeat=1')`)
      document.body.append(refresh)
      return original.outerHTML
    }, { id, source: await response!.text() })
    await page.route(`**/components/${component}?repeat=1*`, route => route.fulfill({ contentType: 'text/html', body: html }))
    const refresh = async () => {
      await page.locator('#repeat-preview').evaluate(button => button.click())
      await expect(preview).toHaveAttribute('data-repeated', 'true')
    }
    if (component === 'carousel') {
      await preview.getByRole('button', { name: 'Next slide' }).click()
      const current = preview.getByRole('button', { name: 'Show slide 2' })
      await expect(current).toHaveAttribute('aria-current', 'true')
      await refresh()
      await expect(current).toHaveAttribute('aria-current', 'true')
      await expect(preview.locator('[aria-current=true]')).toHaveCount(1)
    } else if (component === 'number-input') {
      const field = preview.getByRole('spinbutton')
      const increase = preview.getByRole('button', { name: 'Increase' })
      await field.fill('8')
      await expect(increase).toBeDisabled()
      await refresh()
      await expect(field).toHaveValue('8')
      await expect(increase).toBeDisabled()
    } else {
      const control = preview.getByRole('combobox')
      const initial = await control.elementHandle()
      await control.focus()
      await refresh()
      await expect(control).toBeFocused()
      expect(await control.evaluate((el, before) => el === before, initial)).toBe(true)
    }
  })
}

test('nested Examples keep their own tabs and panels @cross-browser', async ({ page }) => {
  await page.goto('/components/button')
  const outer = page.locator('fve-example').nth(0)
  const inner = page.locator('fve-example').nth(1)
  const innerId = await inner.locator('[role=tab][aria-controls$="-panel-preview"]').first().getAttribute('id')
  await outer.evaluate(owner => {
    const inner = document.querySelectorAll('fve-example')[1]
    owner.querySelector('[data-docs-preview-frame]')!.append(inner)
  })
  const tabs = outer.locator(':scope > [data-docs-example-toolbar]').getByRole('tablist')
  await tabs.getByRole('tab', { name: 'Code', exact: true }).click()
  await expect(outer.locator(':scope > [data-docs-example-code]')).toBeVisible()
  await expect(page.locator(`[id="${innerId}"]`)).toHaveAttribute('aria-selected', 'true')
  await tabs.getByRole('tab', { name: 'Preview', exact: true }).click()
  await expect(outer.locator(':scope > [data-docs-example-preview]')).toBeVisible()
})

test('nested Resizable owners adjust only their own separator and panels @cross-browser', async ({ page }) => {
  await page.goto('/components/resizable')
  const outer = page.locator('fve-resizable').first()
  const inner = page.locator('fve-resizable').nth(1)
  await inner.evaluate(owner => { owner.setAttribute('data-nested-resize-probe', '') })
  await outer.evaluate(owner => {
    const inner = document.querySelector('[data-nested-resize-probe]')!
    owner.querySelector('[data-fve-resize-leading]')!.append(inner)
  })
  const handle = outer.locator(':scope > [data-fve-resize-handle]')
  const nestedHandle = page.locator('[data-nested-resize-probe] > [data-fve-resize-handle]')
  const before = Number(await handle.getAttribute('aria-valuenow'))
  const nestedBefore = await nestedHandle.getAttribute('aria-valuenow')
  await handle.press(await handle.getAttribute('aria-orientation') === 'vertical' ? 'ArrowRight' : 'ArrowDown')
  await expect(handle).toHaveAttribute('aria-valuenow', String(before + 2))
  await expect(nestedHandle).toHaveAttribute('aria-valuenow', nestedBefore!)
})
