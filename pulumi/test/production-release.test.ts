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
const docs = workflow('deploy-production-docs')
const production = docs.jobs.deploy
const deploy = production.steps.find((step: any) => step.id === 'deploy')
const repository = 'meiermade/FSharp.ViewEngine'
const github = (file: string, ref = 'refs/heads/main') => ({ repository, ref, workflow_ref: `${repository}/.github/workflows/${file}.yml@${ref}`, run_id: '4242' })
const format = (template: string, ...values: unknown[]) => template.replace(/\{(\d+)\}/g, (_, index) => String(values[Number(index)]))

// Execute the actual workflow's boolean/property-access expressions, including dashed input names.
const evaluate = (value: unknown, context: Record<string, unknown>): any => typeof value !== 'string' ? value : runInNewContext(
    value.replace(/^\$\{\{([\s\S]*)\}\}$/, '$1').replace(/\.([a-zA-Z_]\w*-[\w-]+)/g, '["$1"]'), { format, ...context },
)
const resolve = (values: Record<string, unknown>, context: Record<string, unknown>) => Object.fromEntries(
    Object.entries(values).map(([key, value]) => [key, typeof value === 'string' && !value.startsWith('${{') ? value : evaluate(value, context)]),
)
const emptyInputs = { commit: '', image: '', 'example-image': '', 'core-version': '', 'cli-version': '', 'promote-docs': false }
const skipped = { candidate: { result: 'skipped', outputs: {} }, acceptance: { result: 'skipped' } }

test('manual entry points retain PR previews without a release-time preview phase', () => {
    const validation = workflow('validate-pr')
    const staging = workflow('deploy-staging-docs')
    assert.ok(validation.on.pull_request)
    assert.deepEqual(staging.on.push.branches, ['main'])
    assert.ok(Object.hasOwn(release.on, 'workflow_dispatch'))
    assert.ok(Object.hasOwn(docs.on, 'workflow_dispatch'))
    assert.ok(Object.hasOwn(docs.on, 'workflow_call'))
    assert.equal(release.jobs.production.uses, './.github/workflows/deploy-production-docs.yml')
    assert.equal(release.jobs['production-preview'], undefined)
    assert.equal(docs.jobs.preview, undefined)
    assert.equal(docs.on.workflow_call.inputs['preview-only'], undefined)
    assert.equal(release.on.release, undefined, 'separate Core/CLI GitHub Releases must not trigger duplicate deployments')
    const prSteps = validation.jobs.preview.steps
    assert.ok(prSteps.some((step: any) => step.with?.['stack-name'] === 'meiermade/fsharp-view-engine/dev'))
    const transaction = docs.jobs.candidate.steps.find((step: any) => step.id === 'transaction')
    assert.equal(transaction.env.PACKAGE_SELECTION, 'docs', 'manual production cannot allocate or publish package versions')
    assert.ok(!Object.values(docs.jobs).some((job: any) => job.steps.some((step: any) => step.uses?.startsWith('NuGet/login@'))))
})

test('only validated internal PRs without Dependabot preview staging', () => {
    const preview = workflow('validate-pr').jobs.preview
    const needs = Object.fromEntries(preview.needs.map((job: string) => [job, { result: 'success' }]))
    const allowed = (source: string, actor: string, author: string) => evaluate(preview.if, {
        github: { repository, actor, event: { pull_request: { head: { repo: { full_name: source } }, user: { login: author } } } },
        needs,
    })
    assert.equal(allowed(repository, 'writer', 'writer'), true)
    assert.equal(allowed('fork/FSharp.ViewEngine', 'writer', 'writer'), false)
    assert.equal(allowed(repository, 'dependabot[bot]', 'writer'), false)
    assert.equal(allowed(repository, 'writer', 'dependabot[bot]'), false)
    needs.unit.result = 'failure'
    assert.equal(allowed(repository, 'writer', 'writer'), false)
})

test('release rejects non-main refs before the credentialed candidate job starts', () => {
    assert.equal(evaluate(release.jobs.candidate.if, { github: github('release') }), true)
    assert.equal(evaluate(release.jobs.candidate.if, { github: github('release', 'refs/heads/topic') }), false)
})

test('production updates preserve delivery serialization without locking out their caller', () => {
    assert.equal(deploy.with.command, 'up')
    assert.equal(deploy.with.plan, undefined)
    assert.equal(workflow('deploy-staging-docs').concurrency.group, release.concurrency.group)
    assert.equal(evaluate(docs.concurrency.group, { github: github('deploy-production-docs'), inputs: emptyInputs }), release.concurrency.group)
    assert.notEqual(evaluate(docs.concurrency.group, { github: github('release'), inputs: emptyInputs }), release.concurrency.group, 'a called deployment must not deadlock on its caller\'s delivery lock')
    assert.equal(release.concurrency['cancel-in-progress'], false)
    assert.equal(docs.concurrency['cancel-in-progress'], false)
})

test('publication requires a verified bundle and successful selection; only successful publication can promote Docs', () => {
    const publish = release.jobs.publish
    assert.equal(publish.environment, 'release', 'retain the NuGet OIDC environment identity')
    assert.equal(publish.permissions['id-token'], 'write')
    for (const bundle of ['true', 'false']) {
        for (const dependency of ['candidate', 'selection', 'package']) {
            for (const result of ['success', 'failure', 'skipped', 'cancelled']) {
                const needs: Record<string, any> = {
                    candidate: { result: 'success', outputs: { bundle } },
                    selection: { result: 'success' },
                    package: { result: bundle === 'true' ? 'skipped' : 'success' },
                }
                needs[dependency].result = result
                const expected = dependency === 'package' && bundle === 'true' || result === 'success'
                assert.equal(evaluate(publish.if, { needs, cancelled: () => false }), expected, `${bundle}/${dependency}/${result}`)
                assert.equal(evaluate(publish.if, { needs, cancelled: () => true }), false, 'cancellation never publishes')
            }
        }
    }
    for (const promoteDocs of ['true', 'false']) {
        for (const result of ['success', 'failure', 'cancelled', 'skipped']) {
            const needs = { candidate: { result: 'success', outputs: { promoteDocs } }, publish: { result } }
            assert.equal(evaluate(release.jobs.production.if, { needs, cancelled: () => false }), promoteDocs === 'true' && result === 'success')
            assert.equal(evaluate(release.jobs.production.if, { needs, cancelled: () => true }), false)
        }
    }
})

test('manual Docs require accepted staging smoke; only Release can reuse caller acceptance', () => {
    const manual = { github: github('deploy-production-docs'), inputs: emptyInputs, cancelled: () => false }
    assert.equal(evaluate(docs.jobs.candidate.if, manual), true)
    assert.equal(evaluate(production.environment.name, manual), 'release')
    for (const dependency of ['candidate', 'acceptance']) {
        for (const result of ['success', 'failure', 'skipped', 'cancelled']) {
            const needs: Record<string, unknown> = { candidate: { result: 'success' }, acceptance: { result: 'success' } }
            needs[dependency] = { result }
            assert.equal(evaluate(production.if, { ...manual, needs }), result === 'success', `${dependency}/${result}`)
        }
    }
    const accepted = { candidate: { result: 'success' }, acceptance: { result: 'success' } }
    assert.equal(evaluate(production.if, { ...manual, needs: accepted, cancelled: () => true }), false)
    const called = { github: github('release'), inputs: { 'promote-docs': true }, needs: skipped, cancelled: () => false }
    assert.equal(evaluate(docs.jobs.candidate.if, called), false, 'release calls never repick staging')
    assert.equal(evaluate(production.if, called), true, 'caller already accepted staging and verified package publication')
    assert.equal(evaluate(production.environment.name, called), 'production')
    assert.equal(evaluate(production.if, { ...called, inputs: { 'promote-docs': false } }), false)
    const otherCaller = { ...called, github: github('validate-pr') }
    assert.equal(evaluate(production.if, otherCaller), false, 'another workflow cannot claim the release deployment path')
    const foreign = { ...called, github: { ...github('release'), repository: 'other/FSharp.ViewEngine', workflow_ref: 'other/FSharp.ViewEngine/.github/workflows/release.yml@refs/heads/main' } }
    assert.equal(evaluate(docs.jobs.candidate.if, foreign), false)
    assert.equal(evaluate(production.if, foreign), false)
    assert.equal(evaluate(production.if, { ...manual, github: github('deploy-production-docs', 'refs/heads/feature'), needs: accepted }), false)
})

test('staging and production deploy once, fail normally and retain failure diagnostics', () => {
    for (const job of [workflow('deploy-staging-docs').jobs.deploy, production]) {
        const updates = job.steps.filter((step: any) => step.with?.command === 'up')
        assert.equal(updates.length, 1, 'failure cannot trigger a second deployment to an older image')
        assert.notEqual(updates[0]['continue-on-error'], true)
        const smoke = job.steps.find((step: any) => step.run?.includes('test-release-smoke.sh'))
        assert.ok(smoke)
        assert.notEqual(smoke['continue-on-error'], true, 'an unhealthy deployment cannot become a successful run')
        const diagnostics = job.steps.find((step: any) => step.uses?.startsWith('actions/upload-artifact@'))
        assert.ok(diagnostics)
        assert.equal(evaluate(diagnostics.if, { failure: () => true, cancelled: () => false }), true)
        assert.equal(evaluate(diagnostics.if, { failure: () => false, cancelled: () => true }), true)
    }
    const staging = workflow('deploy-staging-docs').jobs.deploy
    assert.equal(evaluate(staging.if, { github: github('deploy-staging-docs'), cancelled: () => true }), false)
})

for (const [coreVersion, cliVersion] of [
    ['2026.8.2', '2026.10.2'],
    ['unreleased', '2026.10.2'],
    ['2026.8.2', 'unreleased'],
    ['unreleased', 'unreleased'],
]) {
    test(`manual and release deployment preserve pinned Core ${coreVersion} and CLI ${cliVersion}`, () => {
        const image = `registry/image@sha256:${'a'.repeat(64)}`
        const commit = 'b'.repeat(40)
        const exampleImage = `registry/example@sha256:${'e'.repeat(64)}`
        const outputs = { image, exampleImage, commit, docsCoreVersion: coreVersion, docsCliVersion: cliVersion, promoteDocs: 'true' }
        const deployInputs = resolve(release.jobs.production.with, { needs: { candidate: { outputs } } })
        const deployEnv = resolve(deploy.env, { inputs: deployInputs, needs: skipped })
        const manualContext = { inputs: emptyInputs, needs: { candidate: { outputs } } }
        assert.deepEqual(resolve(deploy.env, manualContext), deployEnv)
        const env = { ...process.env }
        for (const [key, value] of Object.entries(deployEnv)) env[key] = String(value)
        env.PULUMI_CONFIG = JSON.stringify({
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
