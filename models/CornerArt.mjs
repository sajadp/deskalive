// Offline importer for the owner's capybara, chick and coffee-cat artwork.
// Only image data and the drawing primitives are used. No supplied script runs.
import fs from 'node:fs'
import {chromium} from 'playwright-core'
const b=await chromium.launch({channel:'msedge',headless:true})
try {
 const page=await b.newPage()
 await page.route('**/*',r=>r.abort())
 for(const [i,path] of process.argv.slice(2).entries()){
  const id=[14,15,17][i]
  const html=fs.readFileSync(path,'utf8')
  const src=id===17?html.match(/<svg[\s\S]+?<\/svg>/)[0]:JSON.parse(html.match(/const D=(\{[^\n]+\});/)[1])
  const frames=await page.evaluate(async({src:D,id})=>{
   const raster=(w,h)=>{const a=document.createElement('canvas');a.width=w;a.height=h;return a.getContext('2d')}
   const pic=async s=>{if(!/^data:image\/(?:png|webp|svg\+xml);base64,/.test(s))throw Error('image');const a=new Image();a.src=s;await a.decode();return a}
   const frames=[],push=c=>frames.push(c.canvas.toDataURL().split(',')[1])
   const paper=raster(960,540),g=paper.createLinearGradient(0,0,0,540)
   const colors=id===14?['#f5efce','#e6e2bf']:id===15?['#cee6d9','#9bbbb5']:['#cde4dd','#9ebbb5']
   g.addColorStop(0,colors[0]);g.addColorStop(1,colors[1]);paper.fillStyle=g;paper.fillRect(0,0,960,540);push(paper)
   if(id!==17){
    const body=raster(D.W,D.H);body.drawImage(await pic(D.tex),0,0);push(body)
    for(const l of D.legs){
     const im=await pic(l.src),layer=raster(im.width,im.height);layer.drawImage(im,0,0);push(layer)
    }
    const mask=await pic(D.mask),m=raster(D.W,D.H);m.drawImage(mask,0,0)
    const v=m.getImageData(0,0,D.W,D.H).data
    const [x,y,w,h]=D.capy?[278,244,175,84]:[128,397,382,162]
    const lid=raster(w,h),eye=lid.createImageData(w,h),pixels=body.getImageData(0,0,D.W,D.H).data
    for(let j=0;j<h;j++)for(let i=0;i<w;i++){
     const a=((j+y)*D.W+i+x)*4,u=(j*w+i)*4
     const offset=D.lidoff[Number(x+i>D.pivot[0]-(D.capy?7:78))]
     for(let k=0;k<3;k++)eye.data[u+k]=pixels[a-4*D.W*offset+k]
     eye.data[u+3]=v[a]
    }
    lid.putImageData(eye,0,0);push(lid)
   }else{
    const xml=new DOMParser().parseFromString(D,'image/svg+xml')
    const style='.k{fill:#0b0b0d;stroke:#0b0b0d;stroke-width:8;stroke-linejoin:round;stroke-linecap:round}.l{fill:none;stroke:#fff;stroke-width:2.6;stroke-linecap:round;stroke-linejoin:round}.o{fill:none;stroke-linecap:round}'
    async function shape(sel,x,y,w,h){
     const items=[...xml.querySelectorAll(sel)]
     const svg=document.createElementNS('http://www.w3.org/2000/svg','svg')
     svg.setAttribute('viewBox',[x,y,w,h].join(' '));svg.setAttribute('width',w*3);svg.setAttribute('height',h*3)
     for(const el of items){
      if(!['path','ellipse'].includes(el.tagName))throw Error('shape')
      const a=document.createElementNS(svg.namespaceURI,el.tagName)
      for(const key of ['class','fill','stroke','stroke-width','d','cx','cy','rx','ry','opacity']){
       const value=el.getAttribute(key)
       if(value&&!/url|[<>]/i.test(value))a.setAttribute(key,value)
      }
      svg.appendChild(a)
     }
     if(!items.length)throw Error('missing '+sel)
     const raw=new XMLSerializer().serializeToString(svg).replace('</svg>','<style>'+style+'</style></svg>')
     const c=raster(w*3,h*3)
     c.drawImage(await pic('data:image/svg+xml;base64,'+btoa(raw)),0,0);push(c)
    }
    await shape('#cat > path,#earL path',250,465,220,366)
    await shape('#feet > g:first-child path',290,797,55,50)
    await shape('#feet > g:last-child path',376,797,55,50)
    await shape('#cup path,#cup ellipse',248,632,178,119)
   }
   return frames
  },{src,id})
  let data=[]
  for(const s of frames){const p=Buffer.from(s,'base64'),h=Buffer.alloc(4);h.writeInt32LE(p.length);data.push(h,p);console.log(id,p.readInt32BE(16),p.readInt32BE(20))}
  fs.writeFileSync(id+'.bin',Buffer.concat(data))
 }
}finally{await b.close()}
