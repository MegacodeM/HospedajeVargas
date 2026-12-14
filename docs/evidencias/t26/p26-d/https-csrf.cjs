const https = require('node:https');
const fs = require('node:fs');
const crypto = require('node:crypto');
const env = Object.fromEntries(fs.readFileSync(process.argv[2], 'utf8').trim().split(/\r?\n/).map(line => {
  const at = line.indexOf('='); return [line.slice(0, at), line.slice(at + 1)];
}));
const cookies = new Map();
function request(method, path, body, token) {
  return new Promise((resolve, reject) => {
    const headers = { origin: 'https://127.0.0.1:19445', 'x-correlation-id': crypto.randomUUID() };
    if (cookies.size) headers.cookie = [...cookies].map(([k, v]) => `${k}=${v}`).join('; ');
    if (body !== undefined) headers['content-type'] = 'application/json';
    if (token) headers['x-csrf-token'] = token;
    const req = https.request({ hostname: '127.0.0.1', port: 19445, path, method, headers, rejectUnauthorized: false, agent: false }, res => {
      const setCookies = res.headers['set-cookie'] || [];
      for (const item of setCookies) { const pair = item.split(';')[0], at = pair.indexOf('='); cookies.set(pair.slice(0, at), pair.slice(at + 1)); }
      let data = ''; res.on('data', chunk => data += chunk); res.on('end', () => resolve({ status: res.statusCode, data, setCookies }));
    });
    req.on('error', reject); if (body !== undefined) req.write(JSON.stringify(body)); req.end();
  });
}
function ensure(value, message) { if (!value) throw new Error(message); }
function cookieFlags(header, sameSite) {
  return /;\s*secure/i.test(header) && /;\s*httponly/i.test(header) && /;\s*path=\//i.test(header) &&
    new RegExp(`;\\s*samesite=${sameSite}`, 'i').test(header) && !/;\s*domain=/i.test(header);
}
(async () => {
  let r = await request('GET', '/api/v1/auth/csrf');
  ensure(r.status === 200, 'CSRF GET failed');
  const csrfCookie = r.setCookies.find(c => c.startsWith('__Host-hv-csrf='));
  ensure(csrfCookie && cookieFlags(csrfCookie, 'strict'), 'CSRF cookie attributes');
  const token = JSON.parse(r.data).requestToken;
  const login = { email: env.Identity__Bootstrap__Email, password: env.Identity__Bootstrap__Password, returnPath: null };
  r = await request('POST', '/api/v1/auth/login', login);
  ensure(r.status === 400, `missing CSRF: ${r.status}`);
  r = await request('POST', '/api/v1/auth/login', login, 'invalid');
  ensure(r.status === 400, `invalid CSRF: ${r.status}`);
  r = await request('POST', '/api/v1/auth/login', login, token);
  ensure(r.status === 200, `login: ${r.status}`);
  const session = r.setCookies.find(c => c.startsWith('__Host-hv-session='));
  ensure(session && cookieFlags(session, 'lax'), 'session cookie attributes');
  for (let i = 0; i < 4; i++) { r = await request('GET', '/api/v1/auth/me'); ensure(r.status === 200, `session ${i}: ${r.status}`); }
  r = await request('GET', '/api/v1/auth/csrf'); ensure(r.status === 200, 'authenticated CSRF');
  r = await request('POST', '/api/v1/auth/logout', {}, JSON.parse(r.data).requestToken);
  ensure(r.status === 204, `logout: ${r.status}`);
  console.log('csrf_cookie=secure,httponly,strict,host-only session_cookie=secure,httponly,lax,host-only');
  console.log('missing_csrf=400 invalid_csrf=400 login=200 session=200x4 logout=204');
})().catch(error => { console.error(error.message); process.exitCode = 1; });
