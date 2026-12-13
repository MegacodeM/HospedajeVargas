const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '../..');
const read = p => fs.readFileSync(path.join(root, p), 'utf8');
const catalog = read('docs/lld/01-api-rest.md').split('## 3. Contratos detallados')[0];
const entries = [...catalog.matchAll(/^\| (EP-\d+) \| ([^|]+) \| `(GET|POST|PUT|PATCH|DELETE) ([^`]+)` \| ([^|]+) \|\s*(\d+) \| ([^|]+) \|/gm)]
  .map(([, id, rf, method, route, access, status, key]) => ({ id, rf: rf.trim(), method, path: '/api/v1' + route, access: access.trim(), status, key: key.trim() }));
const p1 = new Set(['EP-08', 'EP-66', 'EP-67']);
const expected = entries.filter(e => !p1.has(e.id));
const normalize = value => value.replace(/\{([^}:]+):[^}]+\}/g, '{$1}').replace(/\/$/, '').toLowerCase();
const key = e => `${e.method.toUpperCase()} ${normalize(e.path)}`;
const registered = JSON.parse(read('docs/evidencias/t24/p24-c4-b/rutas-registradas.json'))
  .filter(e => !e.path.startsWith('/openapi/'));
const api = JSON.parse(read(process.argv[2] ?? 'docs/api/openapi.json'));
const documented = Object.entries(api.paths).flatMap(([path, ops]) => Object.keys(ops).filter(x => /^(get|post|put|patch|delete)$/i.test(x)).map(method => ({ method, path })));
function duplicates(xs) { const seen = new Set(), repeated = new Set(); for (const x of xs) { const k = key(x); if (seen.has(k)) repeated.add(k); seen.add(k); } return [...repeated]; }
function missing(a, b) { const set = new Set(b.map(key)); return a.filter(e => !set.has(key(e))).map(e => ({ ...e, key: key(e) })); }
const infrastructure = registered.filter(e => !e.path.startsWith('/api/v1/'));
const report = { catalogP0: expected.length, deferredP1: entries.filter(e => p1.has(e.id)), registered: registered.length,
  infrastructure, generated: documented.length, missingRegistered: missing(expected, registered),
  extraRegistered: missing(registered.filter(e => e.path.startsWith('/api/v1/')), expected),
  missingOpenApi: missing(registered, documented), extraOpenApi: missing(documented, registered),
  duplicateCatalog: duplicates(expected), duplicateRegistered: duplicates(registered), duplicateOpenApi: duplicates(documented), metadataDifferences: [] };
for (const entry of expected) {
  const op = api.paths[entry.path]?.[entry.method.toLowerCase()];
  if (!op) continue;
  if (op.operationId !== entry.id) report.metadataDifferences.push(`${entry.id}: identificador diferente`);
  if (op['x-hv-access'] !== entry.access) report.metadataDifferences.push(`${entry.id}: acceso distinto del catálogo`);
  if (!op.responses?.[entry.status]) report.metadataDifferences.push(`${entry.id}: código de éxito ${entry.status} ausente`);
  if (!op.responses?.default || !op.responses?.['500'] || !op.responses?.['503']) report.metadataDifferences.push(`${entry.id}: errores comunes incompletos`);
  const header = name => op.parameters?.some(p => p.in === 'header' && p.name === name && p.required);
  if (entry.method !== 'GET' && !header('X-CSRF-TOKEN')) report.metadataDifferences.push(`${entry.id}: CSRF ausente`);
  if (entry.key === 'Sí' && !header('Idempotency-Key')) report.metadataDifferences.push(`${entry.id}: idempotencia ausente`);
  if (!/^(Público|Anónimo)$/.test(entry.access) && (!op.security?.length || !op.responses?.['401'])) report.metadataDifferences.push(`${entry.id}: sesión o respuesta 401 ausente`);
}
console.log(JSON.stringify(report, null, 2));
if (['missingRegistered', 'extraRegistered', 'missingOpenApi', 'extraOpenApi', 'duplicateCatalog', 'duplicateRegistered', 'duplicateOpenApi', 'metadataDifferences'].some(k => report[k].length)) process.exitCode = 1;
