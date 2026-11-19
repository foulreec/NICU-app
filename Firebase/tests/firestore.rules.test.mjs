import { readFile } from 'node:fs/promises';
import { after, before, beforeEach, test } from 'node:test';
import assert from 'node:assert/strict';
import { initializeTestEnvironment, assertFails, assertSucceeds } from '@firebase/rules-unit-testing';
import { collection, doc, getDoc, getDocs, query, where, setDoc, updateDoc, deleteDoc, Timestamp, serverTimestamp } from 'firebase/firestore';

let environment;
const profile = { nickname: 'Demo baby', developmentalWeek: 30, ownerId: 'parent-a', caregiverIds: ['parent-a'] };
const observation = () => ({ track: 'breathing', state: 'cpap', effectiveAt: Timestamp.now(),
  recordedAt: serverTimestamp(), recordedBy: 'parent-a', source: 'parent_reported' });
const database = user => environment.authenticatedContext(user).firestore();

before(async () => {
  environment = await initializeTestEnvironment({ projectId: 'demo-journey-home',
    firestore: { rules: await readFile(new URL('../firestore.rules', import.meta.url), 'utf8') } });
});
beforeEach(async () => {
  await environment.clearFirestore();
  await environment.withSecurityRulesDisabled(async context => {
    await setDoc(doc(context.firestore(), 'babies/demo-baby'), profile);
    await setDoc(doc(context.firestore(), 'nicuContent/draft'), { published: false });
    await setDoc(doc(context.firestore(), 'nicuContent/published'), { published: true });
  });
});
after(async () => environment?.cleanup());

test('only authorized caregivers can read a baby and its history', async () => {
  await assertSucceeds(getDoc(doc(database('parent-a'), 'babies/demo-baby')));
  await assertFails(getDoc(doc(database('parent-b'), 'babies/demo-baby')));
  await assertFails(getDoc(doc(environment.unauthenticatedContext().firestore(), 'babies/demo-baby')));
  await assertSucceeds(setDoc(doc(database('parent-a'), 'babies/demo-baby/progress/first'), observation()));
  await assertFails(getDocs(collection(database('parent-b'), 'babies/demo-baby/progress')));
});

test('baby list queries must be restricted to the signed-in caregiver', async () => {
  const babies = collection(database('parent-a'), 'babies');
  const result = await assertSucceeds(getDocs(query(babies, where('caregiverIds', 'array-contains', 'parent-a'))));
  assert.equal(result.size, 1);
  await assertFails(getDocs(babies));
  await assertFails(getDocs(query(collection(database('parent-b'), 'babies'), where('caregiverIds', 'array-contains', 'parent-a'))));
});

test('parents can create their own baby and update profile fields', async () => {
  await assertSucceeds(setDoc(doc(database('parent-a'), 'babies/second-baby'), profile));
  await assertSucceeds(updateDoc(doc(database('parent-a'), 'babies/demo-baby'), { developmentalWeek: 31 }));
  await assertFails(setDoc(doc(database('parent-b'), 'babies/stolen'), profile));
  await assertFails(setDoc(doc(database('parent-a'), 'babies/shared'), { ...profile, caregiverIds: ['parent-a', 'parent-b'] }));
  await assertFails(updateDoc(doc(database('parent-a'), 'babies/demo-baby'), { caregiverIds: ['parent-a', 'parent-b'] }));
  await assertFails(updateDoc(doc(database('parent-a'), 'babies/demo-baby'), { ownerId: 'parent-b' }));
  await assertFails(deleteDoc(doc(database('parent-a'), 'babies/demo-baby')));
});

test('profiles reject invalid weeks, extra fields, and empty nicknames', async () => {
  for (const change of [{ developmentalWeek: 22 }, { developmentalWeek: 53 }, { developmentalWeek: '30' },
    { nickname: '' }, { nickname: ' '.repeat(4) }, { nickname: 'a'.repeat(41) }, { clinicianVerified: true }])
    await assertFails(updateDoc(doc(database('parent-a'), 'babies/demo-baby'), change));
});

test('updates are immutable and attribution cannot be forged', async () => {
  const reference = doc(database('parent-a'), 'babies/demo-baby/progress/first');
  await assertSucceeds(setDoc(reference, observation()));
  await assertFails(updateDoc(reference, { state: 'room_air' }));
  await assertFails(deleteDoc(reference));
  for (const [index, change] of [{ source: 'clinician_confirmed' }, { recordedBy: 'parent-b' },
    { track: 'feeding', state: 'cpap' }, { recordedAt: Timestamp.fromMillis(1) },
    { effectiveAt: Timestamp.fromMillis(Date.now() + 3600000) }, { verified: true }].entries())
    await assertFails(setDoc(doc(database('parent-a'), `babies/demo-baby/progress/invalid-${index}`), { ...observation(), ...change }));
  await assertFails(setDoc(doc(database('parent-b'), 'babies/demo-baby/progress/intruder'),
    { ...observation(), recordedBy: 'parent-b' }));
  await assertFails(setDoc(doc(database('parent-a'), 'babies/missing/progress/orphan'), observation()));
});

test('only published content can be read and clients cannot publish', async () => {
  const publicDb = environment.unauthenticatedContext().firestore();
  await assertSucceeds(getDoc(doc(publicDb, 'nicuContent/published')));
  await assertFails(getDoc(doc(database('parent-a'), 'nicuContent/draft')));
  await assertSucceeds(getDocs(query(collection(publicDb, 'nicuContent'), where('published', '==', true))));
  await assertFails(getDocs(collection(publicDb, 'nicuContent')));
  await assertFails(setDoc(doc(database('parent-a'), 'nicuContent/new'), { published: true }));
});

test('an admin-authorized additional caregiver can access the same baby', async () => {
  await environment.withSecurityRulesDisabled(async context => {
    await updateDoc(doc(context.firestore(), 'babies/demo-baby'), { caregiverIds: ['parent-a', 'parent-b'] });
  });
  await assertSucceeds(getDoc(doc(database('parent-b'), 'babies/demo-baby')));
  await assertSucceeds(setDoc(doc(database('parent-b'), 'babies/demo-baby/progress/shared'),
    { ...observation(), recordedBy: 'parent-b' }));
});

test('Unity REST request shapes create, query, patch, append, and reload records', async () => {
  const projectId = 'demo-journey-home';
  const documentName = `projects/${projectId}/databases/(default)/documents`;
  const endpoint = `http://${process.env.FIRESTORE_EMULATOR_HOST}/v1/${documentName}`;
  const encode = value => Buffer.from(JSON.stringify(value)).toString('base64url');
  const now = Math.floor(Date.now() / 1000);
  // Unsigned emulator-only credentials, never accepted by a live Firebase service.
  const token = `${encode({ alg: 'none', typ: 'JWT' })}.${encode({ sub: 'parent-a', user_id: 'parent-a',
    aud: projectId, iss: `https://securetoken.google.com/${projectId}`, iat: now, exp: now + 3600,
    auth_time: now, firebase: { sign_in_provider: 'password', identities: {} } })}.`;
  const send = async (path, method, body) => {
    const response = await fetch(endpoint + path, { method, headers: { Authorization: `Bearer ${token}`,
      'Content-Type': 'application/json' }, body: body ? JSON.stringify(body) : undefined });
    const result = await response.json();
    assert.equal(response.ok, true, JSON.stringify(result));
    return result;
  };
  const string = stringValue => ({ stringValue });
  await send('/babies?documentId=rest-baby', 'POST', { fields: {
    nickname: string('REST demo'), developmentalWeek: { integerValue: '30' }, ownerId: string('parent-a'),
    caregiverIds: { arrayValue: { values: [string('parent-a')] } }
  } });
  const babies = await send(':runQuery', 'POST', { structuredQuery: { from: [{ collectionId: 'babies' }],
    where: { fieldFilter: { field: { fieldPath: 'caregiverIds' }, op: 'ARRAY_CONTAINS', value: string('parent-a') } } } });
  assert.equal(babies.filter(row => row.document).length, 2);
  await send('/babies/rest-baby?updateMask.fieldPaths=nickname&updateMask.fieldPaths=developmentalWeek&currentDocument.exists=true',
    'PATCH', { fields: { nickname: string('Updated REST demo'), developmentalWeek: { integerValue: '31' } } });
  const commit = { writes: [{ update: { name: `${documentName}/babies/rest-baby/progress/rest-update`, fields: {
    track: string('breathing'), state: string('cpap'), source: string('parent_reported'), recordedBy: string('parent-a'),
    effectiveAt: { timestampValue: new Date().toISOString() }
  } }, currentDocument: { exists: false }, updateTransforms: [{ fieldPath: 'recordedAt', setToServerValue: 'REQUEST_TIME' }] }] };
  await send(':commit', 'POST', commit);
  const observation = await send('/babies/rest-baby/progress/rest-update', 'GET');
  assert.equal(typeof observation.fields.recordedAt.timestampValue, 'string');
  const history = await send('/babies/rest-baby/progress?pageSize=100&pageToken=', 'GET');
  assert.equal(history.documents.length, 1);
  const duplicate = await fetch(endpoint + ':commit', { method: 'POST', headers: { Authorization: `Bearer ${token}`,
    'Content-Type': 'application/json' }, body: JSON.stringify(commit) });
  assert.equal(duplicate.status, 409);
});
