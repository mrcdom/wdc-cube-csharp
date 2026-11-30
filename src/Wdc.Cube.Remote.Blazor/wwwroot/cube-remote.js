// The browser's side of a remote client: the session id the host planted, and the session's cipher (Web Crypto:
// ECDH P-256, HKDF-SHA256 with the session id as salt, AES-256-GCM with a random 12-byte IV in front).

const SESSION = 'app_id';
const INFO = 'wdc-cube-remote/aes-256-gcm/v1';
const ECDH = { name: 'ECDH', namedCurve: 'P-256' };

let pair = null;
let key = null;

const toBase64 = (bytes) => btoa(String.fromCharCode(...new Uint8Array(bytes)));
const fromBase64 = (text) => Uint8Array.from(atob(text), (c) => c.charCodeAt(0));

// The id of this tab's session: the one it already has (a reload keeps its session), or the one the host just planted.
export function sessionId() {
  const cookie = document.cookie.split('; ').find((c) => c.startsWith(SESSION + '='));
  const planted = cookie ? decodeURIComponent(cookie.substring(SESSION.length + 1)) : null;
  if (planted) {
    document.cookie = `${SESSION}=; Max-Age=0; Path=/`;
  }

  let id = sessionStorage.getItem(SESSION);
  if (!id && planted) {
    id = planted;
    sessionStorage.setItem(SESSION, id);
  }

  return id;
}

// The host does not know the session: the next page takes the id the host plants then.
export function forgetSession() {
  sessionStorage.removeItem(SESSION);
}

export function reload() {
  location.reload();
}

// The host's address, as a new entry of the tab's history: Back and Forward walk them. It raises no event of its own.
export function showAddress(address) {
  if (location.hash.substring(1) !== address) {
    history.pushState(null, '', '#' + address);
  }
}

// A new key pair for a socket; its public key, or null when this page has no Web Crypto (not HTTPS nor localhost).
export async function offer() {
  if (!globalThis.crypto?.subtle) {
    return null;
  }

  key = null;
  pair = await crypto.subtle.generateKey(ECDH, false, ['deriveBits']);
  return toBase64(await crypto.subtle.exportKey('spki', pair.publicKey));
}

export async function accept(hostKey, sessionId) {
  const host = await crypto.subtle.importKey('spki', fromBase64(hostKey), ECDH, false, []);
  const shared = await crypto.subtle.deriveBits({ name: 'ECDH', public: host }, pair.privateKey, 256);
  const material = await crypto.subtle.importKey('raw', shared, 'HKDF', false, ['deriveKey']);
  const encoder = new TextEncoder();
  key = await crypto.subtle.deriveKey(
    { name: 'HKDF', hash: 'SHA-256', salt: encoder.encode(sessionId), info: encoder.encode(INFO) },
    material,
    { name: 'AES-GCM', length: 256 },
    false,
    ['encrypt'],
  );
  pair = null;
}

export async function cipher(text) {
  const iv = crypto.getRandomValues(new Uint8Array(12));
  const ciphered = new Uint8Array(await crypto.subtle.encrypt({ name: 'AES-GCM', iv }, key, new TextEncoder().encode(text)));
  const result = new Uint8Array(iv.length + ciphered.length);
  result.set(iv);
  result.set(ciphered, iv.length);
  return toBase64(result);
}
