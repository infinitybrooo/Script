import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {URL} from 'node:url';
import test from 'node:test';
import {calculateStatistics} from '../src/script-statistics';

const url = new URL('../../tests/fixtures/script-statistics.json', import.meta.url);
for (const {name, script, cast, expectedRows} of JSON.parse(readFileSync(url, 'utf8'))) {
  test(name, () => assert.deepEqual(calculateStatistics(script, cast), expectedRows));
}
