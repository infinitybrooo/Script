import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import test from 'node:test';
import {URL as NodeURL} from 'node:url';
import {fingerprintElements, matchesSharedDocument, publicationFingerprint} from '../src/drive-checkpoint';
import {singletonKeys, type Elements} from '../src/script-model';

type Vector = {
  name: string;
  document: {Id: string; Identity: {ProjectId: string}; Title: string};
  room: Elements;
  fingerprint: string;
  legacyFingerprint: string | null;
  matches: boolean;
};
const fixture: {singletonKeys: string[]; vectors: Vector[]} = JSON.parse(
  readFileSync(new NodeURL('./fixtures/shared-contract.json', import.meta.url), 'utf8')
);

test('shared singleton keys are unique and match the contract', () => {
  assert.deepEqual(singletonKeys, fixture.singletonKeys);
  assert.equal(new Set(singletonKeys).size, singletonKeys.length);
});

for (const {name, document, room, fingerprint, legacyFingerprint, matches} of fixture.vectors) {
  test(name, async () => {
    const raw = JSON.stringify(document);
    const project = document.Identity.ProjectId;
    const id = document.Id;
    assert.equal(await fingerprintElements(room), fingerprint);
    assert.equal(matchesSharedDocument(raw, room, project, id), matches);
    assert.equal(legacyFingerprint !== null, 'characters' in room);
    const changed = JSON.stringify({...document, Title: document.Title + ' edit'});
    for (const offered of [fingerprint, legacyFingerprint]) {
      if (offered === null) continue;
      assert.equal(await publicationFingerprint(raw, room, project, id, offered), matches ? fingerprint : null);
      assert.equal(await publicationFingerprint(changed, room, project, id, offered), null);
    }
    assert.equal(await publicationFingerprint(raw, room, project, id, 'f'.repeat(64)), null);
  });
}
