import assert from 'node:assert/strict';
import {test} from 'node:test';
import {compareCatalog, compareDiscovery, publishRelease} from './deploy-mcp.mjs';

const tool = (name, properties = {}) => ({name, inputSchema: {type: 'object', properties}});
const before = {version: '1.8.0', tools: [tool('read'), tool('edit'), tool('old')]};
const expected = {version: '1.9.0', tools: [tool('read'), tool('edit', {id: {type: 'string'}}), tool('preview')]};

function fixture({wrongBindings = false, smokeFails = false, concurrent = false} = {}) {
  let id = 'old', revision = 1;
  const promotions = [];
  const config = {bindings: [{name: 'DB', type: 'd1', id: 'existing'}], script_runtime: {compatibility_date: '2026-11-03'}};
  const state = () => ({id: String(revision), versions: [{version_id: id, percentage: 100}]});
  const cloud = {
    active: async () => state(),
    version: async versionId => ({id: versionId, resources: versionId === 'new' && wrongBindings ? {...config, bindings: []} : config}),
    upload: async () => {
      if (concurrent) revision++;
      return {id: 'new'};
    },
    promote: async versionId => {
      promotions.push(versionId);
      id = versionId;
      revision++;
      return state();
    }
  };
  return {promotions, options: {expected, cloud, attempts: 2, pause: async () => {}, report: () => {},
    discover: async () => id === 'new' && !smokeFails ? expected : before}};
}

test('compares tools by name and schema independently of object key order', () => {
  assert.deepEqual(compareCatalog(before, expected), {added: ['preview'], removed: ['old'], updated: ['edit']});
  const reversed = {...expected, tools: expected.tools.toReversed().map(({name, inputSchema}) => ({inputSchema, name}))};
  assert.deepEqual(compareCatalog(expected, reversed), {added: [], removed: [], updated: []});
});

test('distinguishes version-only and contract-only changes from a public match', () => {
  assert.equal(compareDiscovery(expected, expected).status, 'match');
  assert.deepEqual(compareDiscovery({...expected, version: '1.8.0'}, expected), {
    status: 'different', activeVersion: '1.8.0', expectedVersion: '1.9.0',
    changes: {added: [], removed: [], updated: []}
  });
  const changedDescription = {...expected, tools: expected.tools.map(item =>
    item.name === 'edit' ? {...item, description: 'Old behavior'} : item)};
  assert.deepEqual(compareDiscovery(changedDescription, expected).changes.updated, ['edit']);
  assert.equal(compareDiscovery(changedDescription, expected).status, 'different');
});

test('promotes only after confirming inherited resources and verifies the public catalog', async () => {
  const {options, promotions} = fixture();
  const result = await publishRelease(options);
  assert.equal(result.versionId, 'new');
  assert.deepEqual(result.changes.added, ['preview']);
  assert.deepEqual(promotions, ['new']);
});

test('leaves production on the existing version when bindings or active deployment change', async () => {
  for (const issue of [{wrongBindings: true}, {concurrent: true}]) {
    const {options, promotions} = fixture(issue);
    await assert.rejects(publishRelease(options), /difiere en bindings|despliegue activo cambió/);
    assert.deepEqual(promotions, []);
  }
});

test('restores and verifies the previous version when the new catalog fails the smoke test', async () => {
  const {options, promotions} = fixture({smokeFails: true});
  await assert.rejects(publishRelease(options), /se verificó la restauración/);
  assert.deepEqual(promotions, ['new', 'old']);
});

test('leaves a newer concurrent deployment in place when smoke verification fails', async () => {
  const {options, promotions} = fixture({smokeFails: true});
  const active = options.cloud.active;
  options.pause = async () => {
    options.cloud.active = async () => ({
      ...await active(), id: 'another-deployment', versions: [{version_id: 'other', percentage: 100}]
    });
  };
  await assert.rejects(publishRelease(options), /no devolvió la versión y el catálogo/);
  assert.deepEqual(promotions, ['new']);
});

test('rejects a candidate that drops the static panel configuration before promotion', async () => {
  const {options, promotions} = fixture();
  const getVersion = options.cloud.version;
  options.cloud.version = async id => {
    const version = await getVersion(id);
    if (id === 'new') return version;
    return {...version, resources: {...version.resources, script_runtime: {
      ...version.resources.script_runtime, assets: {serve_directly: true, raw_headers: '/admin'}
    }}};
  };
  await assert.rejects(publishRelease(options), /difiere en bindings/);
  assert.deepEqual(promotions, []);
});

test('restores the active version when the public panel fails verification', async () => {
  const {options, promotions} = fixture();
  options.verifyAdmin = async () => { throw new Error('panel missing'); };
  await assert.rejects(publishRelease(options), /se verificó la restauración/);
  assert.deepEqual(promotions, ['new', 'old']);
});
