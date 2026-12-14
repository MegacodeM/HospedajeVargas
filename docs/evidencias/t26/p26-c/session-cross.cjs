const https=require('https'),crypto=require('crypto');
const cookies=new Map();
function request(method,path,body,token,override) {return new Promise((resolve,reject)=>{
 const headers={origin:'https://127.0.0.1:19444'};
 const jar=override??[...cookies].map(([k,v])=>k+'='+v).join('; ');
 if(jar)headers.cookie=jar;
 if(body!==undefined){headers['content-type']='application/json';}
 if(token)headers['x-csrf-token']=token;
 const req=https.request({hostname:'127.0.0.1',port:19444,path,method,headers,rejectUnauthorized:false,agent:false},res=>{
  if(!override) for(const c of res.headers['set-cookie']||[]){const kv=c.split(';')[0],at=kv.indexOf('=');cookies.set(kv.slice(0,at),kv.slice(at+1))}
  let s='';res.on('data',b=>s+=b);res.on('end',()=>resolve({status:res.statusCode,body:s}));
 });req.on('error',reject);if(body!==undefined)req.write(JSON.stringify(body));req.end();
})}
(async()=>{
 const email=crypto.randomUUID()+'@example.invalid', password='Aa1!'+crypto.randomBytes(16).toString('hex');
 let r=await request('GET','/api/v1/auth/csrf');let token=JSON.parse(r.body).requestToken;
 r=await request('POST','/api/v1/auth/register',{name:'Cliente de Prueba',email,password},token);console.log('register='+r.status);if(r.status!==201)return;
 r=await request('GET','/api/v1/auth/csrf');token=JSON.parse(r.body).requestToken;
 r=await request('POST','/api/v1/auth/login',{email,password,returnPath:null},token);console.log('login='+r.status);if(r.status!==200)return;
 const old=[...cookies].map(([k,v])=>k+'='+v).join('; ');
 for(let i=0;i<5;i++){r=await request('GET','/api/v1/auth/me');console.log('me'+i+'='+r.status)}
 r=await request('GET','/api/v1/auth/csrf');token=JSON.parse(r.body).requestToken;
 r=await request('POST','/api/v1/auth/logout',{},token);console.log('logout='+r.status);
 for(let i=0;i<4;i++){r=await request('GET','/api/v1/auth/me',undefined,undefined,old);console.log('revoked'+i+'='+r.status)}
})().catch(e=>{console.error(e.message);process.exitCode=1});