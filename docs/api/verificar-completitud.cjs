const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '../..');
const document = JSON.parse(fs.readFileSync(path.join(root, 'docs/api/openapi.json'), 'utf8'));
const problems = [];
const operations = Object.entries(document.paths).flatMap(([path, methods]) => Object.entries(methods).map(([method, op]) => ({ path, method, op }))).filter(x => x.op.operationId?.startsWith('EP-'));
const refs = [];
function visit(value) {
  if (!value || typeof value !== 'object') return;
  if (typeof value.$ref === 'string' && value.$ref.startsWith('#/components/schemas/')) refs.push(value.$ref.split('/').at(-1));
  for (const child of Object.values(value)) visit(child);
}
visit(document);
for (const name of new Set(refs)) if (!document.components?.schemas?.[name]) problems.push(`Referencia de esquema ausente: ${name}`);
for (const { path, method, op } of operations) {
  const success = Object.entries(op.responses ?? {}).find(([code]) => /^2\d\d$/.test(code));
  if (!op['x-hv-access']) problems.push(`${op.operationId}: acceso ausente`);
  if (!op.responses?.default) problems.push(`${op.operationId}: errores ausentes`);
  if (!success) problems.push(`${op.operationId}: respuesta exitosa ausente`);
  else if (success[0] !== '204' && !success[1].content?.['application/json']?.schema) problems.push(`${op.operationId}: esquema de respuesta exitosa ausente`);
  else if (success[0] === '204' && success[1].content) problems.push(`${op.operationId}: respuesta 204 no debe tener contenido`);
  if (op.parameters?.some(p => p.name === 'X-CSRF-TOKEN') && !op.responses?.['400']) problems.push(`${op.operationId}: error CSRF 400 ausente`);
  if (method !== 'get' && !op.parameters?.some(p => p.in === 'header' && p.name === 'X-CSRF-TOKEN' && p.required)) problems.push(`${op.operationId}: cabecera CSRF ausente`);
  if (op.security?.some(requirement => 'sessionCookie' in requirement) && !op.responses?.['401']) problems.push(`${op.operationId}: error 401 ausente`);
  if (method !== 'get' && !op.security?.some(requirement => 'csrfCookie' in requirement)) problems.push(`${op.operationId}: cookie CSRF ausente`);
  if (op.requestBody && JSON.stringify(op.requestBody).includes('#/components/schemas/JsonElement')) problems.push(`${op.operationId}: solicitud JsonElement sin contrato específico`);
  for (const match of path.matchAll(/\{([^}]+)\}/g)) if (!op.parameters?.some(p => p.in === 'path' && p.name === match[1] && p.required)) problems.push(`${op.operationId}: parámetro de ruta ${match[1]} ausente`);
  if (!op.responses?.['500'] || !op.responses?.['503']) problems.push(`${op.operationId}: errores técnicos no documentados`);
}
console.log(JSON.stringify({ operations: operations.length, problems }, null, 2));
if (problems.length) process.exitCode = 1;
