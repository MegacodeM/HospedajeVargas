const http = require('node:http');
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const { chromium } = require(process.cwd() + '/node_modules/@playwright/test');
(async () => {
  const root = path.resolve('.p25a-build');
  const served = []; const server = http.createServer((req, res) => {
    const pathname = decodeURIComponent(new URL(req.url, 'http://localhost').pathname);
    if (pathname.startsWith('/api/')) { res.writeHead(503, {'Content-Type':'application/json'}); return res.end('{}'); }
    const target = path.resolve(root, '.' + (pathname === '/' ? '/index.html' : pathname));
    if (!target.startsWith(root + path.sep) || !fs.existsSync(target) || !fs.statSync(target).isFile()) { res.writeHead(404); return res.end(); }
    const ext = path.extname(target); const type = {'.html':'text/html','.js':'text/javascript','.css':'text/css','.webp':'image/webp'}[ext] || 'application/octet-stream';
    const bytes = fs.readFileSync(target);
    if (['.html','.js','.css'].includes(ext)) {
      const body = zlib.gzipSync(bytes); served.push({pathname, raw:bytes.length, gzip:body.length, accept:req.headers['accept-encoding']}); res.writeHead(200, {'Content-Type':type,'Content-Encoding':'gzip','Content-Length':body.length}); return res.end(body);
    }
    res.writeHead(200, {'Content-Type':type,'Content-Length':bytes.length}); res.end(bytes);
  });
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
  let browser;
  try {
    browser = await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe', headless:true});
    const page = await browser.newPage(); await page.setExtraHTTPHeaders({'Accept-Encoding':'gzip'}); const cdp = await page.context().newCDPSession(page); await cdp.send('Network.enable');
    const urls = new Map(), sizes = [];
    cdp.on('Network.responseReceived', e => { if (e.response.url.includes('/assets/') && e.response.url.endsWith('.js')) urls.set(e.requestId, {url:e.response.url, encoding:e.response.headers['Content-Encoding'] || e.response.headers['content-encoding']}); });
    cdp.on('Network.loadingFinished', e => { if (urls.has(e.requestId)) sizes.push({...urls.get(e.requestId), encodedBytes:e.encodedDataLength}); });
    await page.goto(`http://127.0.0.1:${server.address().port}/`, {waitUntil:'networkidle', timeout:20000});
    console.log(JSON.stringify({metodo:'Chrome local headless; servidor local gzip de prueba; API simulada 503; bytes CDP incluyen cabeceras', served, js:sizes, totalConCabeceras:sizes.reduce((n,v)=>n+v.encodedBytes,0)},null,2));
  } finally { if (browser) await browser.close(); server.close(); }
})().catch(e => { console.error(e.message); process.exitCode=1; });
