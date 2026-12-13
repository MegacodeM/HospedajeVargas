const http=require('node:http'),https=require('node:https'),fs=require('node:fs'),path=require('node:path'),zlib=require('node:zlib');
const root=path.resolve('frontend/.p25c-build'), evidence=path.resolve('docs/evidencias/t25/p25-c'), apiPort=Number(process.env.P25C_API_PORT);
(async()=>{
 const server=http.createServer((req,res)=>{
  const uri=new URL(req.url,'http://localhost');
  if(uri.pathname.startsWith('/api/')||uri.pathname.startsWith('/media/')){
   const proxy=https.request({hostname:'127.0.0.1',port:apiPort,path:req.url,method:req.method,headers:{...req.headers,host:`127.0.0.1:${apiPort}`},rejectUnauthorized:false},r=>{res.writeHead(r.statusCode,r.headers);r.pipe(res)});proxy.on('error',()=>{res.writeHead(502);res.end()});req.pipe(proxy);return;
  }
  let f=path.resolve(root,'.'+uri.pathname);if(!f.startsWith(root+path.sep)||!fs.existsSync(f)||!fs.statSync(f).isFile())f=path.join(root,'index.html');
  const ext=path.extname(f),type={'.html':'text/html','.js':'text/javascript','.css':'text/css','.webp':'image/webp','.png':'image/png','.woff2':'font/woff2'}[ext]||'application/octet-stream';
  let data=fs.readFileSync(f),headers={'Content-Type':type};if(['.html','.js','.css'].includes(ext)&&req.headers['accept-encoding']?.includes('gzip')){data=zlib.gzipSync(data);headers['Content-Encoding']='gzip'}headers['Content-Length']=data.length;res.writeHead(200,headers);res.end(data);
 });
 await new Promise(ok=>server.listen(0,'127.0.0.1',ok));const origin=`http://127.0.0.1:${server.address().port}`;let chrome;
 try {
  const warm=await fetch(origin+'/api/v1/public/website'); if(!warm.ok)throw Error('No se pudo calentar la proyección pública.'); await warm.arrayBuffer();
  const fileUrl=require('node:url').pathToFileURL;
  const {default:lighthouse}=await import(fileUrl(path.resolve('docs/evidencias/t25/p25-b/lighthouse-tool/node_modules/lighthouse/core/index.js')).href);
  const launcher=await import(fileUrl(path.resolve('docs/evidencias/t25/p25-b/lighthouse-tool/node_modules/chrome-launcher/dist/index.js')).href);
  chrome=await launcher.launch({chromePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',chromeFlags:['--headless=new','--disable-gpu']});
  const runId=require('node:crypto').randomUUID(),samples=[];
  for(let i=1;i<=3;i++){const result=await lighthouse(origin+'/',{port:chrome.port,output:'json',onlyCategories:['performance'],logLevel:'error'});const lhr=result.lhr;fs.writeFileSync(path.join(evidence,`lighthouse-${runId}-${i}.json`),JSON.stringify(lhr,null,2));samples.push(lhr.audits['largest-contentful-paint'].numericValue);console.log(`Lighthouse ${i}: LCP ${samples.at(-1)} ms`)}
  console.log('LCP mediana ms:',[...samples].sort((a,b)=>a-b)[1]);
 }finally{if(chrome)await chrome.kill();server.closeAllConnections();server.close()}
})().then(()=>process.exit(0)).catch(e=>{console.error(e.stack||e.message);process.exit(1)});
