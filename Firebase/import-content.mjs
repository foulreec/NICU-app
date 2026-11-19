import { readFile } from 'node:fs/promises';
import { applicationDefault, initializeApp } from 'firebase-admin/app';
import { getFirestore } from 'firebase-admin/firestore';

// Run only in a trusted environment with Application Default Credentials.
// Deliberately imports drafts; publication requires a separate reviewed admin change.
const file = process.argv[2];
const projectId = process.env.GOOGLE_CLOUD_PROJECT;
if (!file) throw new Error('Usage: node import-content.mjs content-drafts.json [--write]');
const items = JSON.parse(await readFile(file, 'utf8'));
if (!Array.isArray(items) || items.length === 0) throw new Error('Expected a nonempty array of content drafts.');
const ids = new Set();
for (const item of items) {
  if (!/^[a-zA-Z0-9_-]{1,128}$/.test(item.id) || ids.has(item.id)) throw new Error('Invalid or duplicate content ID.');
  ids.add(item.id);
  if (!item.title || !item.body || !item.sourceNote || item.published !== false || !Number.isInteger(item.version) ||
    !Array.isArray(item.breathingStates) || !Array.isArray(item.feedingStates))
    throw new Error('Every item must be a sourced, unpublished content draft.');
  if (item.journeySteps !== undefined && (!Number.isInteger(item.journeySteps) || Math.abs(item.journeySteps) > 5 ||
    (item.journeySteps !== 0 && (typeof item.journeyNote !== 'string' || !item.journeyNote.trim()))))
    throw new Error('Journey cards need an integer movement from -5 to 5 and a written explanation for nonzero movement.');
}
if (!process.argv.includes('--write')) {
  console.log(`Validated ${items.length} drafts. No writes performed. Set GOOGLE_CLOUD_PROJECT and pass --write to import.`);
} else {
  if (!projectId) throw new Error('Set GOOGLE_CLOUD_PROJECT to the intended Firebase project ID.');
  initializeApp({ credential: applicationDefault(), projectId });
  const db = getFirestore();
  // Create only: rerunning cannot replace a reviewed or previously imported document.
  // Transactions enforce this without partial writes across a small export.
  if (items.length > 400) throw new Error('Split exports into batches of at most 400 drafts.');
  await db.runTransaction(async transaction => {
    for (const item of items) {
      const { id, ...fields } = item;
      transaction.create(db.collection('nicuContent').doc(id), fields);
    }
  });
  console.log(`Imported ${items.length} unpublished drafts into ${projectId}.`);
}
