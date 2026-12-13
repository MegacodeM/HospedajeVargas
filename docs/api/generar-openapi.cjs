// Enriquece los metadatos de ASP.NET Core con el catálogo LLD aprobado.
// La descripción de cada operación conserva el detalle LLD para revisión humana.
const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '../..');
const read = p => fs.readFileSync(path.join(root, p), 'utf8');
const lld = read('docs/lld/01-api-rest.md');
const api = JSON.parse(read('docs/evidencias/t24/p24-c4-b/openapi-generado.json'));
const sections = new Map([...lld.matchAll(/^### (EP-\d+) —[^\n]*\n([\s\S]*?)(?=^### EP-\d+ —|^## |(?![\s\S]))/gm)].map(m => [m[1], m[2].trim()]));
const entries = [...lld.split('## 3. Contratos detallados')[0].matchAll(/^\| (EP-\d+) \| ([^|]+) \| `(GET|POST|PUT|PATCH|DELETE) ([^`]+)` \| ([^|]+) \|\s*(\d+) \| ([^|]+) \|/gm)];
api.info = { title: 'Hospedaje Vargas API', version: '1.0.0', description: 'BORRADOR PARCIAL: la cobertura de DTO, parámetros y respuestas no está validada. RF-006 y RF-040 están diferidos. Las reglas y ejemplos del LLD requieren cotejo con la implementación.' };
api.components ??= {}; api.components.securitySchemes = { sessionCookie: { type: 'apiKey', in: 'cookie', name: '__Host-hv-session', description: 'Cookie HttpOnly, Secure y SameSite=Lax; sesión revocable.' } };
api.components.securitySchemes.csrfCookie = { type: 'apiKey', in: 'cookie', name: '__Host-hv-csrf', description: 'Cookie antifalsificación emitida por EP-68, combinada con X-CSRF-TOKEN.' };
api.components.schemas ??= {};
api.components.schemas.ProblemDetails = { type: 'object', required: ['type','title','status','detail','instance','code','traceId','correlationId'], properties: {
  type: { type: 'string' }, title: { type: 'string' }, status: { type: 'integer' }, detail: { type: 'string' },
  instance: { type: 'string' }, code: { type: 'string' }, traceId: { type: 'string' }, correlationId: { type: 'string', format: 'uuid' },
  errors: { type: 'object', additionalProperties: { type: 'array', items: { type: 'string' } } }
} };
api.components.schemas.QuoteChangedProblem = { allOf: [
  { $ref: '#/components/schemas/ProblemDetails' },
  { type: 'object', required: ['newQuote'], properties: { newQuote: { $ref: '#/components/schemas/AvailabilityQuote' } } }
] };
// PATCH recibe JsonElement y lo deserializa explícitamente a estos contratos.
const string = { type: 'string' }, integer = { type: 'integer', format: 'int64' }, boolean = { type: 'boolean' }, uuid = { type: 'string', format: 'uuid' }, date = { type: 'string', format: 'date' };
const patchSchemas = {
  UpdateRoomType: { version: integer, name: string, description: string, capacity: { type: 'integer', format: 'int32' }, active: boolean },
  UpdateRoom: { version: integer, number: string, typeId: uuid, capacity: { type: 'integer', format: 'int32' }, active: boolean },
  FestiveEdit: { version: integer, startDate: date, endDate: date, amount: string, active: boolean },
  ServiceEdit: { version: integer, name: string, description: string, published: boolean }
};
for (const [name, properties] of Object.entries(patchSchemas)) api.components.schemas[name] = { type: 'object', properties, required: ['version'], additionalProperties: false };
for (const name of ['PublicWebsiteResponse', 'AdminWebsiteResponse']) {
  // RF-040 está diferido: la implementación siempre devuelve un arreglo vacío.
  api.components.schemas[name].properties.gallery = { type: 'array', maxItems: 0 };
}
api.components.schemas.RoomView.properties.photo = { oneOf: [{ $ref: '#/components/schemas/RoomPhoto' }, { type: 'null' }] };
// Nullable no significa obligatorio: corrige inferencias del generador para DTO
// que el validador de negocio admite parcialmente.
api.components.schemas.LoginRequest.required = ['email', 'password'];
for (const name of ['RegisterCustomer', 'CreateStaff']) {
  const fields = api.components.schemas[name].properties;
  Object.assign(fields.password, { minLength: 12, maxLength: 128, format: 'password', writeOnly: true });
  fields.name.description = 'Nombre recortado, entre 1 y 120 caracteres.';
  fields.email.description = 'Correo recortado, válido y de hasta 254 caracteres.';
}
Object.assign(api.components.schemas.LoginRequest.properties.password, { minLength: 1, maxLength: 128, format: 'password', writeOnly: true });
api.components.schemas.CreateStaff.properties.role.enum = ['ADMIN', 'RECEPTIONIST', 'HOUSEKEEPING'];
api.components.schemas.UpdateUser.properties.role.enum = [null, 'ADMIN', 'RECEPTIONIST', 'HOUSEKEEPING', 'CUSTOMER'];
api.components.schemas.UpdateUser.properties.version.description = 'Versión vigente, entera y mayor que cero.';
api.components.schemas.DirectoryUser.properties.role.enum = ['ADMIN', 'RECEPTIONIST', 'HOUSEKEEPING', 'CUSTOMER'];
api.components.schemas.CsrfTokenResponse.properties.requestToken.type = 'string';
for (const [name, fields] of Object.entries({ DirectoryUser: ['version'], UserDirectoryPage: ['page','pageSize','total'], HousekeepingCandidatePage: ['page','pageSize','total'] })) {
  for (const field of fields) { const prop = api.components.schemas[name].properties[field]; prop.type = 'integer'; delete prop.pattern; }
}
api.components.schemas.UpdateUser.required = ['version'];
api.components.schemas.UpdateUser.properties.version.type = ['integer', 'string'];
api.components.schemas.UpdateUser.properties.version.minimum = 1;
api.components.schemas.UpdateUser.anyOf = [{ required: ['active'], properties: { active: { type: 'boolean' } } }, { required: ['role'], properties: { role: { type: 'string' } } }];
api.components.schemas.CreateIncident.required = ['severity', 'description'];
api.components.schemas.CreateIncident.properties.taskId.description = 'Obligatorio para HOUSEKEEPING con tarea asignada.';
api.components.schemas.CancelRequest.required = ['confirmed'];
api.components.schemas.CancelRequest.properties.reason.description = 'Obligatorio para personal; opcional para CUSTOMER.';
for (const [name, fields] of Object.entries({ RegisterCustomer: ['name','email','password'], LoginRequest: ['email','password'],
  CreateStaff: ['name','email','password','role'], CreateIncident: ['severity','description'], SimulatePayment: ['scenario'],
  NoShowRequest: ['reason'], CriticalCancellationRequest: ['reason'], ResolveOperational: ['reason'], PlanMaintenance: ['reason'] })) {
  const schema = api.components.schemas[name];
  for (const field of fields) {
    const property = schema.properties[field];
    if (Array.isArray(property.type)) property.type = property.type.filter(type => type !== 'null');
  }
}
const deferred = new Set(['EP-08', 'EP-66', 'EP-67']);
// Parámetros leídos manualmente de HttpContext.Request.Query no aparecen en ApiExplorer.
const query = {
  'EP-05': 'page pageSize role active', 'EP-09': 'page pageSize active', 'EP-12': 'page pageSize active typeId',
  'EP-17': 'page pageSize typeId guests', 'EP-19': 'date page pageSize', 'EP-20': 'page pageSize status roomId',
  'EP-22': 'page pageSize', 'EP-26': 'page pageSize status roomId', 'EP-27': 'page pageSize',
  'EP-31': 'arrival! departure! guests! page pageSize', 'EP-32': 'arrival! departure! guests! page pageSize',
  'EP-35': 'page pageSize status from to code', 'EP-42': 'page pageSize typeId', 'EP-44': 'page pageSize typeId active',
  'EP-47': 'roomId! arrival! departure! guests!', 'EP-48': 'roomId! arrival! departure! guests!',
  'EP-50': 'page pageSize', 'EP-52': 'page pageSize unread',
  'EP-54': 'from! to!', 'EP-55': 'from! to!', 'EP-56': 'from! to! status channel',
  'EP-57': 'page pageSize from to action result', 'EP-69': 'page pageSize'
};
function querySchema(name) {
  if (['page', 'pageSize', 'guests'].includes(name)) return { type: 'integer', ...(name === 'page' ? { minimum: 1, default: 1 } : {}), ...(name === 'pageSize' ? { minimum: 1, maximum: 50, default: 20 } : {}) };
  if (['active', 'unread'].includes(name)) return { type: 'boolean' };
  if (name === 'role') return { type: 'string', enum: ['ADMIN', 'RECEPTIONIST', 'HOUSEKEEPING', 'CUSTOMER'] };
  if (['typeId', 'roomId'].includes(name)) return { type: 'string', format: 'uuid' };
  if (['date', 'from', 'to', 'arrival', 'departure'].includes(name)) return { type: 'string', format: 'date' };
  return { type: 'string' };
}
for (const [, id, rf, method, route, accessRaw, status, keyRaw] of entries) {
  if (deferred.has(id)) continue;
  const access = accessRaw.trim(), key = keyRaw.trim(), operation = api.paths['/api/v1' + route]?.[method.toLowerCase()];
  if (!operation) throw new Error(`Falta en OpenAPI: ${id} ${method} ${route}`);
  operation.operationId = id;
  operation.summary = `${id} · ${rf.trim()}`;
  operation.description = `Acceso: ${access}.\n\n${sections.get(id) ?? 'Consultar LLD-01.'}`;
  operation['x-hv-access'] = access;
  operation['x-hv-rf'] = rf.trim();
  if (!/^(Público|Anónimo)$/.test(access)) operation.security = [{ sessionCookie: [] }];
  if (method !== 'GET') operation.security = [{ ...(!/^(Público|Anónimo)$/.test(access) ? { sessionCookie: [] } : {}), csrfCookie: [] }];
  operation.parameters ??= [];
  const patchType = { 'EP-11': 'UpdateRoomType', 'EP-14': 'UpdateRoom', 'EP-46': 'FestiveEdit', 'EP-63': 'ServiceEdit' }[id];
  if (patchType) operation.requestBody = { required: true, content: { 'application/json': { schema: { $ref: `#/components/schemas/${patchType}` } } } };
  if (id === 'EP-15' || id === 'EP-61') operation.requestBody = { required: true, content: { 'multipart/form-data': { schema: {
    type: 'object', required: ['file', 'version'], additionalProperties: false,
    properties: { file: { type: 'string', format: 'binary' }, version: { type: 'integer', format: 'int64' } }
  } } } };
  for (const field of (query[id] ?? '').split(' ').filter(Boolean)) {
    const required = field.endsWith('!'), name = required ? field.slice(0, -1) : field;
    if (!operation.parameters.some(p => p.in === 'query' && p.name === name)) operation.parameters.push({ name, in: 'query', required, schema: querySchema(name) });
  }
  if (method !== 'GET') operation.parameters.push({ name: 'X-CSRF-TOKEN', in: 'header', required: true, schema: { type: 'string' }, description: 'Token de EP-68 vinculado a la cookie CSRF.' });
  if (key === 'Sí') operation.parameters.push({ name: 'Idempotency-Key', in: 'header', required: true, schema: { type: 'string', format: 'uuid' }, description: 'Clave estable de la intención para reintentos.' });
  const previous = operation.responses?.[status] ?? {};
  operation.responses = { [status]: { ...previous, description: previous.description ?? `Respuesta ${status} según LLD.` },
    default: { description: 'Error: ProblemDetails; consultar los códigos aplicables del LLD.', content: { 'application/problem+json': { schema: { $ref: '#/components/schemas/ProblemDetails' } } } } };
  const error = description => ({ description, content: { 'application/problem+json': { schema: { $ref: '#/components/schemas/ProblemDetails' } } } });
  if (method !== 'GET' || query[id]) operation.responses['400'] = error(method === 'GET' ? 'Parámetros de consulta inválidos.' : 'Solicitud inválida o CSRF ausente o inválido.');
  if (!/^(Público|Anónimo)$/.test(access)) operation.responses['401'] = error('Sesión ausente o inválida.');
  if (!/^(Público|Anónimo|Autenticado)/.test(access)) operation.responses['403'] = error('El rol no está autorizado.');
  if (id === 'EP-01' || id === 'EP-02') operation.responses['403'] = error('La operación solo admite una solicitud anónima.');
  if (id === 'EP-02') {
    operation.responses['401'] = error('Credenciales inválidas o cuenta no habilitada.');
    operation.responses['429'] = { ...error('Límite de intentos alcanzado.'), headers: { 'Retry-After': { description: 'Segundos hasta el siguiente intento.', schema: { type: 'integer', minimum: 1 } } } };
  }
  if (['EP-07','EP-11','EP-14','EP-15','EP-16','EP-18','EP-21','EP-23','EP-24','EP-25','EP-27','EP-28','EP-29','EP-30','EP-33','EP-34','EP-36','EP-37','EP-38','EP-39','EP-40','EP-41','EP-43','EP-45','EP-46','EP-47','EP-48','EP-49','EP-50','EP-51','EP-53','EP-63'].includes(id))
    operation.responses['404'] = error('Recurso inexistente o no visible para el actor.');
  if (key === 'Sí' || ['EP-01','EP-06','EP-07','EP-11','EP-13','EP-14','EP-15','EP-16','EP-21','EP-43','EP-45','EP-46','EP-60','EP-61','EP-63','EP-64','EP-65'].includes(id))
    operation.responses['409'] = error('Conflicto de estado, versión o idempotencia, según la operación.');
  if (id === 'EP-33' || id === 'EP-34') operation.responses['409'].content['application/problem+json'].schema = {
    anyOf: [{ $ref: '#/components/schemas/ProblemDetails' }, { $ref: '#/components/schemas/QuoteChangedProblem' }]
  };
  if (id === 'EP-15' || id === 'EP-61') {
    operation.responses['413'] = error('Contenido demasiado grande.');
    operation.responses['415'] = error('Tipo de contenido no admitido.');
  }
  operation.responses['500'] = error('Error interno controlado.');
  operation.responses['503'] = error('Dependencia o configuración temporalmente no disponible.');
  if (id === 'EP-02') operation.responses['200'].headers = { 'Set-Cookie': { description: 'Cookie __Host-hv-session HttpOnly, Secure y SameSite=Lax.', schema: { type: 'string' } } };
  if (id === 'EP-04') operation.responses['204'].headers = { 'Set-Cookie': { description: 'Elimina la cookie de sesión.', schema: { type: 'string' } } };
  if (id === 'EP-68') operation.responses['200'].headers = { 'Set-Cookie': { description: 'Cookie antifalsificación __Host-hv-csrf HttpOnly, Secure y SameSite=Strict.', schema: { type: 'string' } } };
  if (['EP-03','EP-05','EP-68','EP-69'].includes(id)) {
    operation.responses['200'].headers ??= {};
    operation.responses['200'].headers['Cache-Control'] = { description: 'Respuesta privada o token sin almacenamiento.', schema: { type: 'string', const: 'no-store' } };
  }
  const details = (sections.get(id) ?? '').replace(/```[\s\S]*?```/g, '');
  for (const code of ['400', '401', '403', '404', '409', '413', '415', '422', '429', '503']) {
    if (new RegExp(`(?:HTTP|error|devuelve|retorna|responde)\\s+${code}\\b|\\b${code}\\s+(?:si|por|sin|con|ante|tras|para|en)\\b`, 'i').test(details) && !operation.responses[code]) operation.responses[code] = error(`HTTP ${code}; consultar condiciones del LLD y la implementación.`);
  }
}
fs.writeFileSync(path.join(root, 'docs/api/openapi.json'), JSON.stringify(api, null, 2) + '\n');
