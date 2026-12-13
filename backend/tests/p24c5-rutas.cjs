// Contrasta el inventario P0 con EndpointDataSource capturado en 4cd3b71.
const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '../..');
const lld = fs.readFileSync(path.join(root, 'docs/lld/01-api-rest.md'), 'utf8').split('## 3. Contratos detallados')[0];
const entries = [...lld.matchAll(/^\| (EP-\d+) \| [^|]+ \| `(POST|PUT|PATCH|DELETE) ([^`]+)`/gm)]
  .filter(x => !['EP-01', 'EP-02', 'EP-08', 'EP-66', 'EP-67'].includes(x[1]))
  .map(([, id, method, route]) => ({ id, method, route: '/api/v1' + route }));
const routes = JSON.parse(fs.readFileSync(path.join(root, 'docs/evidencias/t24/p24-c4-b/rutas-registradas.json'), 'utf8'))
  .filter(x => /^(POST|PUT|PATCH|DELETE)$/.test(x.method) && x.path.startsWith('/api/v1/') && !['/api/v1/auth/login','/api/v1/auth/register'].includes(x.path));
const key = (method, route) => `${method} ${route.replace(/\{([^}:]+):[^}]+\}/g, '{$1}').replace(/\/$/, '').toLowerCase()}`;
const expected = new Set(entries.map(x => key(x.method, x.route)));
const actual = new Set(routes.map(x => key(x.method, x.path)));
const previousPath = path.join(root, 'docs/evidencias/t24/p24-c3/matriz-permisos.md');
let previousMatches = null;
if (fs.existsSync(previousPath)) {
  const previous = [...fs.readFileSync(previousPath, 'utf8').matchAll(/^\| (EP-\d+) \| `(POST|PUT|PATCH|DELETE) ([^`]+)`/gm)]
    .filter(x => !['EP-01', 'EP-02'].includes(x[1])).map(([, , method, route]) => key(method, '/api/v1' + route));
  previousMatches = previous.length === entries.length && previous.every(item => expected.has(item));
}
const missing = entries.filter(x => !actual.has(key(x.method, x.route)));
const extra = routes.filter(x => !expected.has(key(x.method, x.path)));
console.log(JSON.stringify({ fuente: 'LLD y EndpointDataSource en 4cd3b71', inventario: entries.length, rutas: routes.length, coincideP24C3: previousMatches, missing, extra }, null, 2));
if (entries.length !== 34 || expected.size !== entries.length || actual.size !== routes.length || previousMatches === false || missing.length || extra.length) process.exitCode = 1;
