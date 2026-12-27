import {chromium} from 'playwright-core'
import fs from 'node:fs'
import {execFileSync} from 'node:child_process'
import {join} from 'node:path'
import http from 'node:http'
const server=http.createServer((req,res)=>{
 if(req.url==='/favicon.ico'){res.writeHead(204);res.end();return}
 const file={'/':'','/scene.js':'scene.js','/three.js':'node_modules/three/build/three.module.js','/three.core.js':'node_modules/three/build/three.core.js'}[req.url]
 if(file===undefined){res.writeHead(404);res.end();return}
 res.setHeader('content-type',file?'text/javascript':'text/html')
 res.end(file?fs.readFileSync(file):'<body style="margin:0"><script type=module src="/scene.js"></script>')
})
await new Promise(r=>server.listen(0,'127.0.0.1',r))
const b=await chromium.launch({channel:'msedge',args:['--enable-unsafe-swiftshader']})
try{
 const p=await b.newPage()
 p.on('pageerror',err=>console.log(err.message));p.on('console',m=>{if(m.type()=='error')console.log(m.text().slice(-600))})
 await p.goto('http://127.0.0.1:'+server.address().port+'/')
 await p.waitForFunction(()=>window.frame)
 for(let id of (process.argv.includes('plush')?[13]:[10,20,13])){
 const full=process.argv.includes('all')
 const frames=id===13?[-1]:full?Array.from({length:590},(_,i)=>i-1):[-1,0,588]
 const out=[]
 for(const i of frames){
  const data=await p.evaluate(([id,i])=>window.frame(id,i<0?0:(i%31-15)/15,i<0?0:(Math.floor(i/31)-9)/9,i<0),[id,i])
  const jpg=Buffer.from(data.split(',')[1],'base64')
  if(!full||i===-1)fs.writeFileSync(id+'-'+i+'.jpg',jpg)
  if(full){let size=Buffer.alloc(4);size.writeInt32LE(jpg.length);out.push(size,jpg)}
  if(i%150===0)console.log(id,i)
 }
 if(full){
   fs.writeFileSync(id+'.bin',Buffer.concat(out))
   if(id===13){
     execFileSync(join(process.env.WINDIR,'Microsoft.NET','Framework64','v4.0.30319','csc.exe'),
       ['/nologo','/optimize+','/out:Plush.exe','Plush.cs'],{stdio:'inherit'})
     execFileSync('./Plush.exe',[],{stdio:'inherit'})
   }
 }
 }
}finally{await b.close();server.close()}
