const { spawn } = require('node:child_process');
const net = require('node:net');
const path = require('node:path');
async function check(environment, expected) {
  const server = net.createServer();
  await new Promise((resolve, reject) => server.listen(0, '127.0.0.1', resolve).on('error', reject));
  const port = server.address().port;
  await new Promise(resolve => server.close(resolve));
  const root = path.resolve(__dirname, '../..');
  const child = spawn('dotnet', [path.join(root, 'backend/src/HospedajeVargas.Api/bin/Debug/net10.0/HospedajeVargas.Api.dll'), '--openapi-export'], {
    cwd: path.join(root, 'backend'), windowsHide: true, stdio: 'ignore',
    env: { ...process.env, ASPNETCORE_ENVIRONMENT: environment, ASPNETCORE_URLS: `http://127.0.0.1:${port}`,
      ConnectionStrings__Database: environment === 'Development' ? 'Host=127.0.0.1;Port=1;Database=metadata;Username=metadata;Timeout=1' : '',
      Identity__ThrottleKey: Buffer.alloc(32, 42).toString('base64') }
  });
  try {
    const url = `http://127.0.0.1:${port}`;
    let ready = false;
    for (let i = 0; i < 100; i++) {
      if (child.exitCode !== null) throw new Error(`${environment}: el host terminó`);
      try { if ((await fetch(url + '/health')).ok) { ready = true; break; } } catch { /* arranque */ }
      await new Promise(resolve => setTimeout(resolve, 200));
    }
    if (!ready) throw new Error(`${environment}: host no inició`);
    const status = (await fetch(url + '/openapi/v1.json')).status;
    if (status !== expected) throw new Error(`${environment}: HTTP ${status}, esperado ${expected}`);
    console.log(`${environment}: HTTP ${status}`);
  } finally { child.kill(); }
}
(async () => { await check('Development', 200); await check('Production', 404); })().catch(e => { console.error(e.message); process.exitCode = 1; });
