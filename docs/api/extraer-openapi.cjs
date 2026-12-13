// Exporta únicamente metadatos locales; no conecta a una base ni inicia workers.
const { spawn } = require('node:child_process');
const { writeFileSync, mkdirSync } = require('node:fs');
const path = require('node:path');
const net = require('node:net');

async function main() {
  const root = path.resolve(__dirname, '../..');
  const server = net.createServer();
  await new Promise((resolve, reject) => server.listen(0, '127.0.0.1', resolve).on('error', reject));
  const port = server.address().port;
  await new Promise(resolve => server.close(resolve));
  const child = spawn('dotnet', [path.join(root, 'backend/src/HospedajeVargas.Api/bin/Debug/net10.0/HospedajeVargas.Api.dll'), '--openapi-export'], {
    cwd: path.join(root, 'backend'), windowsHide: true,
    env: { ...process.env, ASPNETCORE_ENVIRONMENT: 'Development', ASPNETCORE_URLS: `http://127.0.0.1:${port}`,
      ConnectionStrings__Database: 'Host=127.0.0.1;Port=1;Database=metadata;Username=metadata;Timeout=1',
      Identity__ThrottleKey: Buffer.alloc(32, 42).toString('base64') },
    stdio: ['ignore', 'pipe', 'pipe']
  });
  let logs = '';
  child.stdout.on('data', x => logs += x); child.stderr.on('data', x => logs += x);
  try {
    const base = `http://127.0.0.1:${port}`;
    let ready = false;
    for (let i = 0; i < 100; i++) {
      if (child.exitCode !== null) throw new Error(`Host terminó (${child.exitCode}): ${logs}`);
      try { if ((await fetch(`${base}/health`)).ok) { ready = true; break; } } catch { /* arranque */ }
      await new Promise(resolve => setTimeout(resolve, 200));
    }
    if (!ready) throw new Error(`Host no inició: ${logs}`);
    mkdirSync(path.join(root, 'docs/evidencias/t24/p24-c4-b'), { recursive: true });
    for (const [url, name] of [['/openapi/v1.json', 'openapi-generado.json'], ['/openapi/routes', 'rutas-registradas.json']]) {
      const response = await fetch(base + url);
      if (!response.ok) throw new Error(`${url}: HTTP ${response.status}: ${await response.text()}\n${logs}`);
      const value = await response.json();
      writeFileSync(path.join(root, 'docs/evidencias/t24/p24-c4-b', name), JSON.stringify(value, null, 2) + '\n');
    }
  } finally { child.kill(); }
}
main().catch(error => { console.error(error.message); process.exitCode = 1; });
