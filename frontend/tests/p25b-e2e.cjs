const http = require('node:http'), https = require('node:https'), fs = require('node:fs'), path = require('node:path'), zlib = require('node:zlib');
const { chromium } = require(path.resolve('frontend/node_modules/@playwright/test'));
const root=path.resolve('frontend/.p25b-build'), evidence=path.resolve('docs/evidencias/t25/p25-b');
const runId=require('node:crypto').randomUUID(); const apiPort=Number(process.env.P25B_API_PORT), password=process.env.P25B_ADMIN_PASSWORD;
(async()=>{
 const server=http.createServer((req,res)=>{
  const uri=new URL(req.url,'http://localhost');
  if(uri.pathname.startsWith('/api/') || uri.pathname.startsWith('/media/')) {
   const proxy=https.request({hostname:'127.0.0.1',port:apiPort,path:req.url,method:req.method,headers:{...req.headers,host:`127.0.0.1:${apiPort}`},rejectUnauthorized:false},r=>{res.writeHead(r.statusCode,r.headers);r.pipe(res)});
   proxy.on('error',()=>{res.writeHead(502);res.end()});req.pipe(proxy);return;
  }
  let f=path.resolve(root,'.'+uri.pathname);if(!f.startsWith(root+path.sep)||!fs.existsSync(f)||!fs.statSync(f).isFile())f=path.join(root,'index.html');
  const ext=path.extname(f),type={'.html':'text/html','.js':'text/javascript','.css':'text/css','.webp':'image/webp','.png':'image/png','.woff2':'font/woff2'}[ext]||'application/octet-stream';
  let data=fs.readFileSync(f), headers={'Content-Type':type}; if(['.html','.js','.css'].includes(ext)&&req.headers['accept-encoding']?.includes('gzip')){data=zlib.gzipSync(data);headers['Content-Encoding']='gzip';} headers['Content-Length']=data.length;res.writeHead(200,headers);res.end(data);
 });
 await new Promise(ok=>server.listen(0,'127.0.0.1',ok));const origin=`http://127.0.0.1:${server.address().port}`;let browser,chrome;
 try {
  browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});
  const page=await browser.newPage({viewport:{width:1280,height:720}});
  const warm=await page.request.get(origin+'/api/v1/public/website');if(!warm.ok())throw Error('No se pudo calentar Website');
  await page.goto(origin+'/login'); await page.getByLabel('Correo electrónico').fill('admin@example.test'); await page.getByLabel('Contraseña',{exact:true}).fill(password);
  const login=page.waitForResponse(r=>r.url().endsWith('/auth/login')&&r.request().method()==='POST');await page.getByRole('button',{name:'Iniciar sesión'}).click();if((await login).status()!==200)throw Error('Login no fue 200');
  await page.goto(origin+'/admin/web');await page.getByLabel('Título').fill('Portada sintética P25B');
  const title=page.waitForResponse(r=>r.url().endsWith('/admin/website/general')&&r.request().method()==='PUT');await page.getByRole('button',{name:'Guardar información'}).click();if((await title).status()!==200)throw Error('Edición no fue 200');
  await page.getByText('Contenido guardado.',{exact:false}).first().waitFor();
  await page.screenshot({path:path.join(evidence,`portada-fixture-${runId}.png`)});
  await page.getByLabel('Imagen JPG, PNG o WebP').setInputFiles(path.join(evidence,`portada-fixture-${runId}.png`));
  const cover=page.waitForResponse(r=>r.url().endsWith('/admin/website/cover')&&r.request().method()==='PUT');await page.getByRole('button',{name:'Subir portada'}).click();if((await cover).status()!==200)throw Error('Portada no fue 200');
  const services=page.locator('section').filter({has:page.getByRole('heading',{name:'Servicios',exact:true})});
  await services.getByLabel('Nombre',{exact:true}).first().fill('Servicio sintético P25B');await services.getByLabel('Descripción',{exact:true}).first().fill('Servicio de prueba');await services.getByLabel('Publicar',{exact:false}).first().check();
  const service=page.waitForResponse(r=>r.url().endsWith('/admin/website/services')&&r.request().method()==='POST');await services.getByRole('button',{name:'Añadir servicio'}).click();if((await service).status()!==201)throw Error('Servicio no fue 201');
  const visitor=await browser.newPage();await visitor.goto(origin+'/');await visitor.getByText('Portada sintética P25B',{exact:true}).waitFor();await visitor.getByRole('heading',{name:'Servicio sintético P25B',exact:true}).waitFor();
  const coverStatus=await visitor.locator('.hero-backdrop').evaluate(e=>({complete:e.complete,width:e.naturalWidth,src:e.currentSrc}));if(!coverStatus.complete||!coverStatus.width)throw Error('Portada no cargó');
  await visitor.screenshot({path:path.join(evidence,`visitante-${runId}.png`)}); console.log('E2E-05 navegador: título, portada y servicio visibles.');await browser.close();browser=null;
  const fileUrl=require('node:url').pathToFileURL;
  const {default:lighthouse}=await import(fileUrl(path.resolve('docs/evidencias/t25/p25-b/lighthouse-tool/node_modules/lighthouse/core/index.js')).href);
  const launcher=await import(fileUrl(path.resolve('docs/evidencias/t25/p25-b/lighthouse-tool/node_modules/chrome-launcher/dist/index.js')).href);
  chrome=await launcher.launch({chromePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',chromeFlags:['--headless=new','--disable-gpu']});
  const samples=[];for(let i=1;i<=3;i++){const result=await lighthouse(origin+'/',{port:chrome.port,output:'json',onlyCategories:['performance'],logLevel:'error'});const lhr=result.lhr;fs.writeFileSync(path.join(evidence,`lighthouse-${runId}-${i}.json`),JSON.stringify(lhr,null,2));samples.push(lhr.audits['largest-contentful-paint'].numericValue);console.log(`Lighthouse ${i}: LCP ${samples.at(-1)} ms`)}
  console.log('LCP mediana ms:',[...samples].sort((a,b)=>a-b)[1]);
 } finally {if(chrome)await chrome.kill();if(browser)await browser.close();server.closeAllConnections();server.close()}
})().then(()=>process.exit(0)).catch(e=>{console.error(e.stack||e.message);process.exit(1)});
