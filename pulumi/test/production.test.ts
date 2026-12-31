import assert from 'node:assert/strict'
import test, { before } from 'node:test'
import * as pulumi from '@pulumi/pulumi'

interface RegisteredResource {
    type: string
    name: string
    inputs: Record<string, any>
}

const resources: RegisteredResource[] = []
const releaseCommit = 'fedcba9876543210fedcba9876543210fedcba98'
const imageRef = `us-east1-docker.pkg.dev/meiermade/fsharpviewengine/fsharpviewengine:${releaseCommit}@sha256:${'b'.repeat(64)}`

const exampleImageRef = imageRef.replace('/fsharpviewengine:', '/fsharpviewengine-example:')
process.env.EXPECTED_COMMIT = releaseCommit
process.env.EXPECTED_IMAGE = imageRef
process.env.EXPECTED_EXAMPLE_IMAGE = exampleImageRef
process.env.CORE_PACKAGE_VERSION = '2026.8.2'
process.env.CLI_PACKAGE_VERSION = '2026.9.0'
process.env.PULUMI_CONFIG = JSON.stringify({
    'fsharpviewengine:releaseCommit': releaseCommit,
    'fsharpviewengine:image': imageRef,
    'fsharpviewengine:exampleImage': exampleImageRef,
    'docker:registryUri': 'us-east1-docker.pkg.dev/meiermade/fsharpviewengine',
    'docker:registryAccessToken': 'registry-token',
    'googleCloud:runnerServiceAccountEmail': 'prod-runner@meiermade-fsharpviewengine.iam.gserviceaccount.com',
    'googleMaps:quotaProject': 'meiermade-fsharpviewengine',
    'k8s:namespace': 'fsharpviewengine',
    'cloudflare:accountId': 'account-id',
    'cloudflare:apiToken': 'api-token',
    'cloudflare:zoneId': 'production-zone-id',
    'cloudflare:zoneName': 'meiermade.com',
    'openTelemetry:endpoint': 'http://otel-collector:4318',
})

pulumi.runtime.setMocks({
    newResource: (args: pulumi.runtime.MockResourceArgs) => {
        resources.push({ type: args.type, name: args.name, inputs: args.inputs })
        return {
            id: `${args.name}-id`,
            state: {
                ...args.inputs,
                ref: args.type === 'docker-build:index:Image' ? imageRef : args.inputs.ref,
            },
        }
    },
    call: (args: pulumi.runtime.MockCallArgs) => {
        if (args.token.includes('getZeroTrustTunnelCloudflaredToken')) {
            return { token: 'mock-tunnel-token' }
        }
        return args.inputs
    },
}, 'fsharp-view-engine', 'prod', false)

before(async () => {
    const stack = await import('../index')
    assert.equal(stack.ciAccessClientId, undefined, 'production does not export empty secret credentials')
    assert.equal(stack.ciAccessClientSecret, undefined, 'there is no empty value for the action to mask')
    await Promise.all([
        new Promise<void>(resolve => stack.imageDigest.apply(() => resolve())),
        new Promise<void>(resolve => stack.deploymentName.apply(() => resolve())),
    ])
})

const resource = (type: string, name: string): RegisteredResource => {
    const match = resources.find(candidate => candidate.type === type && candidate.name === name)
    assert.ok(match, `Expected ${type} resource ${name}`)
    return match
}

const resourcesOfType = (type: string): RegisteredResource[] =>
    resources.filter(candidate => candidate.type === type)

test('retains the established production identities and public hostname', () => {
    const deployment = resource('kubernetes:apps/v1:Deployment', 'fsharpviewengine')
    assert.equal(deployment.inputs.metadata.name, 'fsharpviewengine')
    const account = resource('kubernetes:core/v1:ServiceAccount', 'fve-docs')
    assert.equal(account.inputs.metadata.annotations['iam.gke.io/gcp-service-account'], 'prod-runner@meiermade-fsharpviewengine.iam.gserviceaccount.com')
    assert.equal(deployment.inputs.spec.template.spec.serviceAccountName, 'fve-docs')
    assert.equal(deployment.inputs.metadata.namespace, 'fsharpviewengine')
    assert.deepEqual(deployment.inputs.spec.selector.matchLabels, {
        'app.kubernetes.io/name': 'fsharpviewengine',
    })

    const record = resource('cloudflare:index/dnsRecord:DnsRecord', 'fsharpviewengine-canonical')
    assert.equal(record.inputs.name, 'fve')
    assert.equal(record.inputs.zoneId, 'production-zone-id')

    assert.equal(record.inputs.proxied, true)
    assert.equal(resourcesOfType('cloudflare:index/dnsRecord:DnsRecord').length, 1)

    const tunnelConfig = resource(
        'cloudflare:index/zeroTrustTunnelCloudflaredConfig:ZeroTrustTunnelCloudflaredConfig',
        'fsharpviewengine',
    )
    const ingresses = tunnelConfig.inputs.config.ingresses
    const exampleOrigin = 'http://fsharpviewengine-example.fsharpviewengine.svc.cluster.local'
    assert.equal(ingresses[0].hostname, 'fve.meiermade.com')
    assert.deepEqual(ingresses.map(({ path, service }: { path?: string; service: string }) => [path, service]), [
        ['^/examples/specification(/|$)', exampleOrigin + ':81'],
        ['^/examples/documentation(/|$)', exampleOrigin + ':82'],
        ['^/examples/presentation(/|$)', exampleOrigin + ':83'],
        ['^/examples/.+', exampleOrigin + ':80'],
        [undefined, 'http://localhost:5000'],
        [undefined, 'http_status:404'],
    ])
    for (const ingress of ingresses.slice(0, 5)) assert.equal(ingress.originRequest, undefined)
    assert.equal(resourcesOfType('cloudflare:index/workersScript:WorkersScript').length, 0)
    assert.equal(resourcesOfType('cloudflare:index/workersRoute:WorkersRoute').length, 0)
})

test('promotes exact release metadata on the canonical hostname', () => {
    const deployment = resource('kubernetes:apps/v1:Deployment', 'fsharpviewengine')
    const env = deployment.inputs.spec.template.spec.containers[0].env
    const value = (name: string) => env.find((item: any) => item.name === name)?.value
    assert.equal(deployment.inputs.spec.template.spec.containers[0].image, imageRef)
    assert.equal(value('DOCS_PUBLIC_ORIGIN'), 'https://fve.meiermade.com')
    assert.equal(value('RELEASE_COMMIT'), releaseCommit)
    assert.equal(value('CORE_PACKAGE_VERSION'), '2026.8.2')
    assert.equal(value('CLI_PACKAGE_VERSION'), '2026.9.0')
    assert.equal(value('CORE_PACKAGE_TAG'), 'v2026.8.2')
    assert.equal(value('CLI_PACKAGE_TAG'), 'cli/v2026.9.0')
})

test('does not add staging Access resources to production', () => {
    assert.equal(resourcesOfType('cloudflare:index/zeroTrustAccessServiceToken:ZeroTrustAccessServiceToken').length, 0)
    assert.equal(resourcesOfType('cloudflare:index/zeroTrustAccessPolicy:ZeroTrustAccessPolicy').length, 0)
    assert.equal(resourcesOfType('cloudflare:index/zeroTrustAccessApplication:ZeroTrustAccessApplication').length, 0)
    assert.equal(resourcesOfType('cloudflare:index/ruleset:Ruleset').length, 2)
})

test('does not create development-named production resources', () => {
    assert.equal(resources.some(candidate => candidate.name.includes('fsharpviewengine-dev')), false)
})
