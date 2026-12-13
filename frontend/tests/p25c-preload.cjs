const http=require('node:http'),fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const { chromium }=require(path.resolve('frontend/node_modules/@playwright/test'));
(async()=>{
 const build=path.resolve('frontend/.p25c-build');let url='/media/website/12345678-1234-1234-1234-123456789abc.png',calls=0;
 const server=http.createServer((req,res)=>{const pathname=new URL(req.url,'http://localhost').pathname;if(pathname==='/api/v1/public/website'){calls++;res.writeHead(200,{'Content-Type':'application/json'});return res.end(JSON.stringify({site:{name:'Sintético',title:'Prueba',description:'Prueba',cover:{url}},services:[],contact:{locationText:''}}))}
  if(pathname.startsWith('/api/')||pathname.startsWith('/media/')){res.writeHead(404);return res.end()}
  let file=path.resolve(build,'.'+pathname);if(!file.startsWith(build+path.sep)||!fs.existsSync(file)||!fs.statSync(file).isFile())file=path.join(build,'index.html');const ext=path.extname(file);res.writeHead(200,{'Content-Type':{'.html':'text/html','.js':'text/javascript','.css':'text/css'}[ext]||'application/octet-stream'});fs.createReadStream(file).pipe(res)});
 await new Promise(ok=>server.listen(0,'127.0.0.1',ok));const base=`http://127.0.0.1:${server.address().port}`;let browser;
 try{browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});const page=await browser.newPage();await page.goto(base+'/');await page.waitForFunction(()=>!!document.querySelector('link[rel="preload"][as="image"]'));assert.equal(await page.locator('link[rel=preload][as=image]').getAttribute('href'),url);
  url='https://evil.invalid/media/website/12345678-1234-1234-1234-123456789abc.png';await page.goto(base+'/');await page.waitForTimeout(500);assert.equal(await page.locator('link[rel=preload][as=image]').count(),0);
  calls=0;await page.goto(base+'/login');await page.waitForTimeout(500);assert.equal(calls,0);console.log('Preload: URL pública válida, rechazo de URL externa y ausencia en ruta no inicial: OK');
 }finally{if(browser)await browser.close();server.closeAllConnections();server.close()}
})().then(()=>process.exit(0)).catch(e=>{console.error(e.stack);process.exit(1)});
