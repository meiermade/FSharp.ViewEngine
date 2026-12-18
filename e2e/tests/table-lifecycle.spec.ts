import { test, expect } from '@playwright/test'

test('Table loading rows replace themselves with native rows without rebuilding earlier content @cross-browser', async ({ page }) => {
  const requests: number[] = []
  const errors: string[] = []
  page.on('pageerror', error => errors.push(error.message))
  page.on('request', request => {
    const url = new URL(request.url())
    if (url.pathname === '/components/table/more') requests.push(Number(url.searchParams.get('offset')))
  })
  await page.goto('/components/table')
  const host = page.locator('#infinite-team-table')
  const table = host.getByRole('table', { name: 'More team members', exact: true })
  await expect(host.locator('tbody tr')).toHaveCount(9)
  const original = await host.locator('#infinite-person-1').elementHandle()
  const header = await table.locator('thead').elementHandle()
  const unrelated = await page.locator('#components-table-panel-preview table').elementHandle()
  await host.scrollIntoViewIfNeeded()
  const scroll = host.getByRole('region', { name: 'More team members', exact: true })
  await scroll.evaluate(element => { element.scrollTop = element.scrollHeight })
  await expect(host.locator('#infinite-person-16')).toBeAttached()
  await expect(host.locator('#people-more-8')).toHaveCount(0)
  await expect(host.locator('#people-more-16')).toHaveCount(1)
  await expect(host.locator('tbody tr')).toHaveCount(17)
  await expect(host.locator('#people-more-16 td')).toHaveAttribute('colspan', '3')
  await expect(host.locator('#people-more-16')).toContainText('Loading more members…')
  await scroll.evaluate(element => { element.scrollTop = element.scrollHeight })
  await expect(host.locator('#infinite-person-24')).toBeAttached()
  await expect(host.locator('tbody tr')).toHaveCount(24)
  await expect(host.locator('[data-on-intersect__once]')).toHaveCount(0)
  expect(requests).toEqual([8, 16])
  expect(await host.locator('#infinite-person-1').evaluate((element, prior) => element === prior, original)).toBe(true)
  expect(await table.locator('thead').evaluate((element, prior) => element === prior, header)).toBe(true)
  expect(await page.locator('#components-table-panel-preview table').evaluate((element, prior) => element === prior, unrelated)).toBe(true)
  expect(await host.locator('tbody').evaluate(body => new Set([...body.children].map(row => row.id)).size)).toBe(24)
  expect(await host.locator('tbody tr').evaluateAll(rows => rows.every(row => row.tagName === 'TR' && [...row.children].every(cell => ['TD', 'TH'].includes(cell.tagName))))).toBe(true)
  expect(errors).toEqual([])
})

for (const width of [390, 1280]) {
  test(`Full report morph preserves native tables, focus and scroll at ${width}px @cross-browser`, async ({ page }) => {
    await page.setViewportSize({ width, height: 640 })
    const response = await page.goto('/components/table')
    // Start each revision from server HTML, not a snapshot of the enhanced DOM.
    const report = await page.evaluate(html => {
      const source = new DOMParser().parseFromString(html, 'text/html')
      const table = source.querySelector('#components-table-panel-preview fve-table')!
      const report = document.createElement('main')
      report.id = 'report'
      report.style.cssText = 'height: 90vh; overflow: auto'
      for (let i = 0; i < 12; i++) report.append(table.cloneNode(true))
      const action = document.createElement('button')
      action.id = 'apply-report'
      action.setAttribute('data-on:click', "@get('/components/table/more?morph=1')")
      action.textContent = 'Apply'
      report.append(action)
      document.body.replaceChildren(report)
      return report.outerHTML
    }, await response!.text())
    let revision = 0
    await page.route('**/components/table/more?morph=1*', route => route.fulfill({
      contentType: 'text/html', body: report.replaceAll('Alex Morgan', `Member ${++revision}`),
    }))
    const tables = page.locator('#report table')
    await expect(tables).toHaveCount(12)
    const nodes = await page.evaluateHandle(() => [...document.querySelectorAll('#report :is(.fve-table-scroll,table,tbody,tr)')])
    const action = page.locator('#apply-report')
    await action.focus()
    const scroll = () => page.locator('#report').evaluate(el => el.scrollTop)
    const before = await scroll()
    expect(before).toBeGreaterThan(0)
    for (const version of [1, 2]) {
      await action.press('Enter')
      await expect(page.getByRole('rowheader', { name: `Member ${version}`, exact: true })).toHaveCount(12)
      await expect(action).toBeFocused()
      expect(await scroll()).toBe(before)
      expect(await page.evaluate(nodes => nodes.every(node => node.isConnected), nodes)).toBe(true)
    }
  })
}
