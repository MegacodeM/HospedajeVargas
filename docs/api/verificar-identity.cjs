// Contraste de operaciones de lectura de Identity con rutas, código y DTO reales.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '../..');
const read = p => fs.readFileSync(path.join(root, p), 'utf8');
const api = JSON.parse(read('docs/api/openapi.json'));
const routes = JSON.parse(read('docs/evidencias/t24/p24-c4-b/rutas-registradas.json'));
const identity = read('backend/src/Modules/Identity/Implementation/Presentation/IdentityAuthentication.cs');
const candidates = read('backend/src/Modules/Identity/Implementation/Presentation/HousekeepingCandidates.cs');
const host = read('backend/src/HospedajeVargas.Api/Program.cs');
const dto = read('backend/src/Modules/Identity/Contracts/IUserDirectory.cs');
const contracts = read('backend/src/Modules/Identity/Contracts/IIdentityFacade.cs');
const middleware = read('backend/src/HospedajeVargas.Api/Middleware/ProblemDetailsMiddleware.cs');
for (const fragment of ['MapGet("/api/v1/auth/me", Me)', 'Results.StatusCode(401)', 'Results.Ok(user)']) assert.ok(identity.includes(fragment), fragment);
for (const fragment of ['MapGet("/api/v1/admin/users"', 'IsInRole("ADMIN")', 'size is < 1 or > 50', 'role is not ("ADMIN" or "RECEPTIONIST" or "HOUSEKEEPING" or "CUSTOMER")', 'MapGet("/api/v1/auth/csrf"', 'GetAndStoreTokens(context)']) assert.ok(host.includes(fragment), fragment);
for (const fragment of ['MapGet("/api/v1/operations/housekeeping-candidates"', 'size is <1 or >50', 'RequireRole("ADMIN","RECEPTIONIST")']) assert.ok(candidates.includes(fragment), fragment);
assert.ok(dto.includes('record DirectoryUser(Guid Id, string Name, string Email, string Role, bool Active, long Version)'));
assert.ok(dto.includes('record UserDirectoryPage(IReadOnlyList<DirectoryUser> Items, int Page, int PageSize, int Total)'));
assert.ok(contracts.includes('record HousekeepingCandidate(Guid Id,string Name)'));
assert.ok(contracts.includes('record HousekeepingCandidatePage(IReadOnlyList<HousekeepingCandidate> Items,int Page,int PageSize,int Total)'));
assert.ok(middleware.includes('application/problem+json'));
const expected = [
  { id: 'EP-03', url: '/api/v1/auth/me', access: 'Autenticado', schema: 'DirectoryUser', params: [], errors: ['401','500','503'] },
  { id: 'EP-05', url: '/api/v1/admin/users', access: 'ADMIN', schema: 'UserDirectoryPage', params: ['page','pageSize','role','active'], errors: ['400','401','403','500','503'] },
  { id: 'EP-68', url: '/api/v1/auth/csrf', access: 'Público', schema: 'CsrfTokenResponse', params: [], errors: ['500','503'] },
  { id: 'EP-69', url: '/api/v1/operations/housekeeping-candidates', access: 'ADMIN/RECEPTIONIST', schema: 'HousekeepingCandidatePage', params: ['page','pageSize'], errors: ['400','401','403','500','503'] }
];
for (const e of expected) {
  assert.equal(routes.filter(r => r.method === 'GET' && r.path === e.url).length, 1, e.id);
  const op = api.paths[e.url].get;
  assert.equal(op.operationId, e.id); assert.equal(op['x-hv-access'], e.access);
  assert.equal(op.responses['200'].content['application/json'].schema.$ref, `#/components/schemas/${e.schema}`);
  assert.deepEqual((op.parameters ?? []).map(p => p.name).sort(), [...e.params].sort(), e.id);
  for (const status of e.errors) assert.equal(op.responses[status].content['application/problem+json'].schema.$ref, '#/components/schemas/ProblemDetails', `${e.id} ${status}`);
  assert.equal(Boolean(op.security?.some(s => 'sessionCookie' in s)), e.access !== 'Público', e.id);
  assert.ok(!op.requestBody, e.id);
  if (e.params.includes('pageSize')) { const p = op.parameters.find(p => p.name === 'pageSize'); assert.equal(p.schema.minimum, 1); assert.equal(p.schema.maximum, 50); assert.equal(p.schema.default, 20); }
}
assert.deepEqual(api.components.schemas.DirectoryUser.required, ['id','name','email','role','active','version']);
assert.deepEqual(api.components.schemas.HousekeepingCandidate.required, ['id','name']);
assert.deepEqual(Object.keys(api.components.schemas.HousekeepingCandidate.properties).sort(), ['id','name']);
assert.deepEqual(api.paths['/api/v1/admin/users'].get.parameters.find(p => p.name === 'role').schema.enum, ['ADMIN','RECEPTIONIST','HOUSEKEEPING','CUSTOMER']);
assert.equal(api.components.schemas.CsrfTokenResponse.properties.requestToken.type, 'string');
assert.ok(api.paths['/api/v1/auth/csrf'].get.responses['200'].headers['Set-Cookie']);
const mutations = [
  { id:'EP-01', method:'post', url:'/api/v1/auth/register', req:'RegisterCustomer', success:'201', schema:'DirectoryUser', errors:['400','403','409','500','503'], session:false },
  { id:'EP-02', method:'post', url:'/api/v1/auth/login', req:'LoginRequest', success:'200', schema:'LoginResponse', errors:['400','401','403','429','500','503'], session:false },
  { id:'EP-04', method:'post', url:'/api/v1/auth/logout', success:'204', errors:['400','401','500','503'], session:true },
  { id:'EP-06', method:'post', url:'/api/v1/admin/users', req:'CreateStaff', success:'201', schema:'DirectoryUser', errors:['400','401','403','409','500','503'], session:true },
  { id:'EP-07', method:'patch', url:'/api/v1/admin/users/{id}', req:'UpdateUser', success:'200', schema:'DirectoryUser', errors:['400','401','403','404','409','500','503'], session:true }
];
for (const e of mutations) {
  const op = api.paths[e.url][e.method];
  assert.equal(op.operationId, e.id);
  const requirement = op.security?.[0] ?? {};
  assert.ok('csrfCookie' in requirement, e.id);
  assert.equal('sessionCookie' in requirement, e.session, e.id);
  assert.ok(op.parameters.some(p => p.in === 'header' && p.name === 'X-CSRF-TOKEN' && p.required), e.id);
  assert.ok(!op.parameters.some(p => p.name === 'Idempotency-Key'), e.id);
  if (e.req) assert.equal(op.requestBody.content['application/json'].schema.$ref, `#/components/schemas/${e.req}`);
  if (e.schema) assert.equal(op.responses[e.success].content['application/json'].schema.$ref, `#/components/schemas/${e.schema}`);
  else assert.ok(!op.responses[e.success].content, e.id);
  for (const status of e.errors) assert.ok(op.responses[status], `${e.id} ${status}`);
}
assert.deepEqual(api.components.schemas.LoginRequest.required, ['email','password']);
assert.deepEqual(api.components.schemas.UpdateUser.required, ['version']);
assert.equal(api.components.schemas.UpdateUser.properties.version.minimum, 1);
assert.deepEqual(api.components.schemas.CreateStaff.properties.role.enum, ['ADMIN','RECEPTIONIST','HOUSEKEEPING']);
assert.equal(api.components.schemas.RegisterCustomer.properties.password.minLength, 12);
assert.equal(api.components.schemas.RegisterCustomer.properties.password.maxLength, 128);
assert.ok(api.paths['/api/v1/auth/login'].post.responses['429'].headers['Retry-After']);
console.log('Identity: EP-03, EP-05, EP-68 y EP-69 contrastados (4/9).');
