// Signs an installer in the minisign format and prints latest.txt, which running copies of Glide look for.
//   node installer/sign.mjs release/Glide_1.0.0_setup.exe 1.0.0 > release/latest.txt
//   node installer/sign.mjs --new-key > installer/glide.pub
// Make a key only once: with a new one, installed copies can no longer update. The private key stays
// outside the project. Losing it also ends updates, so keep a copy somewhere safe.
import { readFileSync, writeFileSync } from 'node:fs';
import { createHash, createPrivateKey, createPublicKey, generateKeyPairSync, sign } from 'node:crypto';
import { homedir } from 'node:os';
import { join } from 'node:path';

const file = process.env.GLIDE_KEY ?? join(homedir(), '.tauri', 'glide.key');
const [what, version] = process.argv.slice(2);
if (what === '--new-key') // wx: never writes over a key that exists
  writeFileSync(file, generateKeyPairSync('ed25519').privateKey.export({ type: 'pkcs8', format: 'pem' }), { flag: 'wx', mode: 0o600 });

const key = createPrivateKey(readFileSync(file));
const open = createPublicKey(key).export({ type: 'spki', format: 'der' }).subarray(-32);
const id = createHash('sha256').update(open).digest().subarray(0, 8);
const text = (...parts) => Buffer.concat(parts.map(p => Buffer.from(p))).toString('base64');

if (what === '--new-key') console.log(text('Ed', id, open));
else {
  const comment = `Glide_${version}_setup.exe`;
  const mark = sign(null, createHash('blake2b512').update(readFileSync(what)).digest(), key);
  const seal = sign(null, Buffer.concat([mark, Buffer.from(comment)]), key);
  console.log([version, 'untrusted comment: signature for Glide', text('ED', id, mark), `trusted comment: ${comment}`, text(seal)].join('\n'));
}
