import {writeFile} from 'node:fs/promises';

const fixture = process.argv.includes('--fixture');
const required = name => {
  const value = process.env[name]?.trim();
  if (!value) throw new Error('Missing ' + name);
  return value;
};
const name = 'infinity-script-maintenance-qa';
const origin = fixture ? 'https://' + name + '.example.invalid' : required('INFINITY_QA_ORIGIN');
if (!fixture && !/^https:\/\/infinity-script-maintenance-qa\.[a-z0-9-]+\.workers\.dev$/.test(origin))
  throw new Error('Specify the dedicated QA workers.dev origin without a trailing slash');
const databaseId = fixture ? '00000000-0000-0000-0000-000000000000' : required('INFINITY_QA_D1_ID');
if (!/^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/.test(databaseId) ||
    ['b2c4a5d0-15d0-4aed-8252-dadfa9c7f7a1', '00000000-0000-0000-0000-000000000000'].includes(databaseId) && !fixture)
  throw new Error('Specify the independent QA database ID');
const classes = ['CollaborationLab', 'ScriptRoom', 'McpGateway'];
const config = {
  name,
  main: 'worker.ts',
  compatibility_date: '2026-11-03',
  compatibility_flags: ['nodejs_compat'],
  workers_dev: true,
  preview_urls: false,
  observability: {enabled: true, redact_query_string: true},
  rules: [{type: 'Data', globs: ['**/*.ttf'], fallthrough: true}],
  vars: {
    QA_ORIGIN: origin,
    QA_REPOSITORY_ID: fixture ? '100' : required('INFINITY_QA_REPOSITORY_ID'),
    QA_OWNER_ID: fixture ? '200' : required('INFINITY_QA_OWNER_ID'),
    QA_WORKFLOW_REF: 'infinitybrooo/Script/.github/workflows/infinity-script-qa.yml@refs/heads/main',
    QA_SUBJECT: fixture ? 'repo:infinitybrooo/Script:environment:infinity-qa' : required('INFINITY_QA_SUBJECT'),
    GOOGLE_CLIENT_ID: fixture ? '' : process.env.INFINITY_QA_DESKTOP_GOOGLE_CLIENT_ID ?? '',
    DRIVE_WEB_CLIENT_ID: fixture ? '' : process.env.INFINITY_QA_WEB_GOOGLE_CLIENT_ID ?? '',
    DRIVE_ACCOUNT_EMAIL: fixture ? '' : process.env.INFINITY_QA_DRIVE_EMAIL ?? '',
    ENFORCE_ACCESS: 'true'
  },
  durable_objects: {bindings: [
    {name: 'COLLAB_LAB', class_name: classes[0]},
    {name: 'SCRIPT_ROOMS', class_name: classes[1]},
    {name: 'MCP_GATEWAYS', class_name: classes[2]}
  ]},
  migrations: [{tag: 'qa-sqlite-v1', new_sqlite_classes: classes}],
  d1_databases: [{binding: 'DB', database_name: name, database_id: databaseId, migrations_dir: '../migrations'}],
  r2_buckets: [{binding: 'SCRIPT_UPDATES', bucket_name: name}]
};
if (!fixture && Object.values(config.vars).some(value =>
  /942199313029-|infinitybrooothers@gmail\.com/i.test(value)))
  throw new Error('QA requires its own Google project and account');

await writeFile(new URL(fixture ? './wrangler.fixture.generated.json' : './wrangler.qa.generated.json', import.meta.url),
  JSON.stringify(config, null, 2) + '\n', {mode: 0o600});
