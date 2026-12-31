import assert from 'node:assert/strict'
import { spawnSync } from 'node:child_process'
import { readFileSync } from 'node:fs'
import * as path from 'node:path'
import test from 'node:test'
import { runInNewContext } from 'node:vm'
import { parse } from 'yaml'

const pulumiDir = path.resolve(__dirname, '../..')
const workflow = (name: string) => parse(readFileSync(path.join(pulumiDir, `../.github/workflows/${name}.yml`), 'utf8'))
const release = workflow('release')
const staging = workflow('deploy-staging')
const validation = workflow('preview')
const { preflight, candidate, acceptance, gate, publish, production, smoke } = release.jobs
const deploy = production.steps.find((step: any) => step.id === 'deploy')
const repository = 'meiermade/FSharp.ViewEngine'
const evaluate = (value: string, context: Record<string, unknown>) =>
    runInNewContext(value.trim().replace(/^\$\{\{([\s\S]*)\}\}$/, '$1').replace(/\.([a-zA-Z_]\w*-[\w-]+)/g, '["$1"]'), { cancelled: () => false, ...context })

test('trusted non-draft PRs preview staging only after application checks', () => {
    const preview = validation.jobs.preview
    assert.deepEqual(validation.on.pull_request.branches, ['main'])
    assert.ok(validation.on.pull_request.types.includes('ready_for_review'))
    const previews = preview.steps.filter((s: any) => s.with?.command === 'preview')
    for (const [event_name, stack] of [['pull_request', 'dev'], ['workflow_dispatch', 'dev'], ['workflow_dispatch', 'prod']]) {
        const context = { github: { event_name }, needs: { preflight: { outputs: { stack } } } }
        assert.deepEqual(previews.filter((s: any) => evaluate(s.if, context)).map((s: any) => s.with['stack-name']), [`meiermade/fsharp-view-engine/${stack}`])
    }
    const needs = Object.fromEntries(preview.needs.map((job: string) => [job, { result: 'success' }]))
    const allowed = (source: string, actor: string, author: string, draft = false) => evaluate(preview.if, {
        github: { repository, actor, event_name: 'pull_request', event: { pull_request: { draft, head: { repo: { full_name: source } }, user: { login: author } } } }, needs,
    })
    assert.equal(allowed(repository, 'writer', 'writer'), true)
    assert.equal(allowed(repository, 'writer', 'writer', true), false)
    assert.equal(allowed('fork/FSharp.ViewEngine', 'writer', 'writer'), false)
    assert.equal(allowed(repository, 'dependabot[bot]', 'writer'), false)
    assert.equal(allowed(repository, 'writer', 'dependabot[bot]'), false)
    needs.unit.result = 'failure'
    assert.equal(allowed(repository, 'writer', 'writer'), false)
})

test('only exact main can enter the privileged release path under the staging lock', () => {
    assert.deepEqual(Object.keys(staging.on).sort(), ['push', 'workflow_dispatch'])
    assert.equal(staging.jobs.deploy.needs, 'preflight')
    assert.deepEqual(staging.on.push.branches, ['main'])
    assert.deepEqual(Object.keys(release.on), ['workflow_dispatch'])
    assert.deepEqual(Object.keys(release.on.workflow_dispatch.inputs), ['packages'])
    assert.deepEqual(staging.concurrency, release.concurrency)
    assert.equal(release.concurrency.queue, 'max')
    assert.equal(release.concurrency['cancel-in-progress'], false)
    assert.deepEqual(preflight.permissions, {})
    assert.equal(candidate.needs, 'preflight')
    for (const ref of ['refs/heads/main', 'refs/heads/Main', 'refs/tags/main', 'refs/heads/feature']) {
        const check = spawnSync('bash', ['-ec', preflight.steps[0].run], { env: { GITHUB_REPOSITORY: repository, GITHUB_REF: ref } })
        assert.equal(check.status, ref === 'refs/heads/main' ? 0 : 1)
    }
})

test('a verified bundle skips repacking but cannot bypass protected acceptance or the final live gate', () => {
    assert.equal(acceptance.if, undefined)
    assert.deepEqual(gate.needs, ['candidate', 'acceptance', 'package'])
    assert.deepEqual(publish.needs, ['candidate', 'gate'])
    assert.equal(publish.environment, 'release')
    assert.equal(publish.permissions['id-token'], 'write')
    for (const bundle of ['true', 'false']) {
        for (const result of ['success', 'failure', 'skipped', 'cancelled']) {
            const needs = { candidate: { result: 'success', outputs: { bundle } }, acceptance: { result: 'success' }, package: { result } }
            assert.equal(evaluate(gate.if, { needs }), result === 'success' || (bundle === 'true' && result === 'skipped'))
            assert.equal(evaluate(gate.if, { needs, cancelled: () => true }), false)
            needs.acceptance.result = 'failure'
            assert.equal(evaluate(gate.if, { needs }), false)
        }
    }
    const check = publish.steps[0]
    assert.equal(check.env.CHECKED, '${{ needs.gate.outputs.attempt }}')
    for (const [checked, attempt] of [['1','1'], ['1','2'], ['2','2'], ['','2']]) {
        const result = spawnSync('bash', ['-ec', check.run], { env: { CHECKED: checked, GITHUB_RUN_ATTEMPT: attempt } })
        assert.equal(result.status, checked === attempt ? 0 : 1, 'resuming requires a fresh gate, not another build')
    }
})

test('Docs-only skips NuGet; a combined release requires publication; package-only skips production', () => {
    assert.equal(production.environment.name, 'production')
    assert.equal(deploy.with.command, 'up')
    assert.equal(deploy.with['stack-name'], 'meiermade/fsharp-view-engine/prod')
    for (const packages of ['core','cli','both','docs']) {
        for (const promoteDocs of ['true','false']) {
            for (const result of ['success','failure','cancelled','skipped']) {
                const needs = { candidate: { outputs: { packages, promoteDocs } }, gate: { result: 'success' }, publish: { result } }
                assert.equal(evaluate(publish.if, { needs }), packages !== 'docs')
                assert.equal(evaluate(publish.if, { needs, cancelled: () => true }), false)
                assert.equal(evaluate(production.if, { needs }), promoteDocs === 'true' && (result === 'success' || (packages === 'docs' && result === 'skipped')))
                assert.equal(evaluate(production.if, { needs, cancelled: () => true }), false)
                needs.gate.result = 'failure'
                assert.equal(evaluate(publish.if, { needs }), false)
                assert.equal(evaluate(production.if, { needs }), false)
            }
        }
    }
    assert.deepEqual(smoke.permissions, { contents: 'read' })
    assert.equal(smoke.environment, undefined)
    assert.ok(smoke.needs.includes('production'))
    assert.equal(smoke.steps.some((s: any) => s.uses?.startsWith('pulumi/')), false)
    for (const job of [staging.jobs.deploy, smoke]) {
        assert.ok(job.steps.some((s: any) => s.run?.includes('test-release-smoke.sh') && !s['continue-on-error']))
        const diagnostics = job.steps.find((s: any) => s.with?.path?.includes('playwright-report'))
        assert.equal(evaluate(diagnostics.if, { failure: () => true }), true)
    }
})

for (const [coreVersion, cliVersion] of [
    ['2026.8.2', '2026.10.2'], ['unreleased', '2026.10.2'], ['2026.8.2', 'unreleased'], ['unreleased', 'unreleased'],
]) {
    test(`production preserves pinned Core ${coreVersion} and CLI ${cliVersion}`, () => {
        const commit = 'b'.repeat(40)
        const image = `registry/fsharpviewengine:${commit}@sha256:${'a'.repeat(64)}`
        const exampleImage = `registry/fsharpviewengine-example:${commit}@sha256:${'e'.repeat(64)}`
        const outputs = { image, exampleImage, commit, docsCoreVersion: coreVersion, docsCliVersion: cliVersion }
        const env = { ...process.env }
        for (const [key, value] of Object.entries(deploy.env)) env[key] = String(evaluate(String(value), { needs: { candidate: { outputs } } }))
        env.PULUMI_CONFIG = JSON.stringify({
            'fsharpviewengine:releaseCommit': commit, 'fsharpviewengine:image': image, 'fsharpviewengine:exampleImage': exampleImage,
            'docker:registryUri': 'registry', 'docker:registryAccessToken': 'test-token',
            'cloudflare:accountId': 'test-account', 'cloudflare:apiToken': 'test-token',
            'cloudflare:zoneId': 'test-zone', 'cloudflare:zoneName': 'meiermade.com',
            'googleCloud:runnerServiceAccountEmail': 'prod-runner@meiermade-fsharpviewengine.iam.gserviceaccount.com',
            'googleMaps:quotaProject': 'meiermade-fsharpviewengine',
            'k8s:namespace': 'fsharpviewengine', 'openTelemetry:endpoint': 'http://otel-collector:4318',
        })
        const config = spawnSync(process.execPath, ['-e', `
            const pulumi = require('@pulumi/pulumi');
            pulumi.runtime.setMocks({newResource: args => ({id: args.name, state: args.inputs}), call: args => args.inputs}, 'fsharp-view-engine', 'prod', false);
            const config = require('./bin/src/config');
            console.log(JSON.stringify({metadata: config.releaseMetadata, image: config.deploymentImage, exampleImage: config.exampleDeploymentImage, commit: config.releaseCommit}));
        `], { cwd: pulumiDir, env, encoding: 'utf8', timeout: 15_000 })
        assert.equal(config.status, 0, config.stderr)
        const actual = JSON.parse(config.stdout)
        assert.deepEqual(actual.metadata, {
            coreVersion, coreTag: coreVersion === 'unreleased' ? 'unreleased' : `v${coreVersion}`,
            cliVersion, cliTag: cliVersion === 'unreleased' ? 'unreleased' : `cli/v${cliVersion}`,
        })
        assert.equal(actual.image, image)
        assert.equal(actual.exampleImage, exampleImage)
        assert.equal(actual.commit, commit)
    })
}
