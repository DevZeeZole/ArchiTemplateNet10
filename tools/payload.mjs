#!/usr/bin/env node
// ZeeZole AI payload encryption test tool (Documentation/NetworkSecurity.md). Node 18+; no packages.
// Same AES-256-GCM wire format as ApiServer/NetworkSecurity/HttpNetworkSecurity.cs and the Angular PayloadCipherService:
//   base64( [0x01][12-byte nonce][ciphertext][16-byte tag] )
//
// Usage (from the ArchiTemplateNet10 folder):
//   node tools/payload.mjs selftest                       round trip + tamper check with the configured key
//   node tools/payload.mjs encrypt '{"a":1}'              encrypt text, print the {"request":"..."} body
//   node tools/payload.mjs decrypt '<base64>'             decrypt a captured "request" or "response" value
//   node tools/payload.mjs call POST http://localhost:1313/api/v1/system/version '{"clientVersion":"tool"}'
//        [--plain]          send the body unencrypted (to test the "Encrypted payload required" refusal)
//        [--tamper]         flip one ciphertext bit (to test the "Invalid payload" refusal)
//        [--token <jwt>]    add Authorization: Bearer <jwt>
//
// Key: --key <base64>, else env ZZ_PAYLOAD_KEY, else NetworkSecurity:PayloadKey from ApiServer/appsettings.json.

import crypto from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const VERSION = 1;
const NONCE = 12;
const TAG = 16;

function encrypt(keyB64, text) {
  const nonce = crypto.randomBytes(NONCE);
  const cipher = crypto.createCipheriv('aes-256-gcm', Buffer.from(keyB64, 'base64'), nonce);
  const ct = Buffer.concat([cipher.update(Buffer.from(text, 'utf8')), cipher.final()]);
  return Buffer.concat([Buffer.from([VERSION]), nonce, ct, cipher.getAuthTag()]).toString('base64');
}

function decrypt(keyB64, payload) {
  const blob = Buffer.from(payload, 'base64');
  if (blob.length < 1 + NONCE + TAG || blob[0] !== VERSION) throw new Error('Not an encrypted payload.');
  const decipher = crypto.createDecipheriv('aes-256-gcm', Buffer.from(keyB64, 'base64'), blob.subarray(1, 1 + NONCE));
  decipher.setAuthTag(blob.subarray(blob.length - TAG));
  return Buffer.concat([decipher.update(blob.subarray(1 + NONCE, blob.length - TAG)), decipher.final()]).toString('utf8');
}

function resolveKey(args) {
  const i = args.indexOf('--key');
  if (i >= 0) return args[i + 1];
  if (process.env.ZZ_PAYLOAD_KEY) return process.env.ZZ_PAYLOAD_KEY;
  const here = path.dirname(fileURLToPath(import.meta.url));
  const settings = fs.readFileSync(path.join(here, '..', 'ApiServer', 'appsettings.json'), 'utf8');
  const match = settings.match(/"PayloadKey"\s*:\s*"([^"]+)"/);
  if (!match) throw new Error('NetworkSecurity:PayloadKey not found in ApiServer/appsettings.json; use --key.');
  return match[1];
}

function checkKey(keyB64) {
  if (Buffer.from(keyB64, 'base64').length !== 32) throw new Error('The payload key must be Base64 of exactly 32 bytes.');
}

function pretty(text) {
  try { return JSON.stringify(JSON.parse(text), null, 2); } catch { return text; }
}

async function call(args, keyB64) {
  const [method, url, body] = args.filter((a, i) => !a.startsWith('--') && !(args[i - 1] ?? '').match(/^--(key|token)$/));
  const headers = { 'Content-Type': 'application/json' };
  const t = args.indexOf('--token');
  if (t >= 0) headers.Authorization = `Bearer ${args[t + 1]}`;

  let wireBody;
  if (body !== undefined) {
    if (args.includes('--plain')) {
      wireBody = body;
    } else {
      let payload = encrypt(keyB64, body);
      if (args.includes('--tamper')) {
        const blob = Buffer.from(payload, 'base64');
        blob[blob.length - TAG - 1] ^= 0x01;
        payload = blob.toString('base64');
      }
      wireBody = JSON.stringify({ request: payload });
      headers['X-Payload-Enc'] = '1';
    }
  }

  console.log(`>>> ${method} ${url}`);
  console.log(`>>> headers: ${JSON.stringify(headers)}`);
  if (wireBody !== undefined) console.log(`>>> body:    ${wireBody}`);

  const res = await fetch(url, { method, headers, body: wireBody });
  const text = await res.text();
  console.log(`<<< HTTP ${res.status}   X-Payload-Enc: ${res.headers.get('x-payload-enc') ?? '(none)'}`);
  console.log(`<<< body:    ${text}`);

  if (res.headers.get('x-payload-enc') === '1') {
    const payload = JSON.parse(text).response;
    console.log('<<< decrypted:');
    console.log(pretty(decrypt(keyB64, payload)));
  }
}

const [command, ...args] = process.argv.slice(2);
try {
  const keyB64 = resolveKey(args);
  checkKey(keyB64);

  if (command === 'selftest') {
    const plain = '{"check":"ZeeZole AI network security","text":"Héllo ✓ 你好"}';
    const first = encrypt(keyB64, plain);
    const second = encrypt(keyB64, plain);
    const tampered = Buffer.from(first, 'base64');
    tampered[tampered.length - 1] ^= 0x01;
    let tamperRejected = false;
    try { decrypt(keyB64, tampered.toString('base64')); } catch { tamperRejected = true; }
    const ok = first !== second && decrypt(keyB64, first) === plain && tamperRejected;
    console.log(`Self-test with the configured key: ${ok ? 'PASS' : 'FAIL'}`);
    process.exit(ok ? 0 : 1);
  } else if (command === 'encrypt') {
    console.log(JSON.stringify({ request: encrypt(keyB64, args.find((a) => !a.startsWith('--'))) }));
  } else if (command === 'decrypt') {
    console.log(pretty(decrypt(keyB64, args.find((a) => !a.startsWith('--')))));
  } else if (command === 'call') {
    await call(args, keyB64);
  } else {
    console.log('Commands: selftest | encrypt <text> | decrypt <base64> | call <METHOD> <url> [json] [--plain] [--tamper] [--token <jwt>] [--key <base64>]');
    process.exit(command ? 1 : 0);
  }
} catch (error) {
  console.error(`Error: ${error.message}`);
  process.exit(1);
}
