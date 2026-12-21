import * as T from './three.js'
const ren=new T.WebGLRenderer({antialias:true,preserveDrawingBuffer:true})
ren.setSize(960,540);document.body.append(ren.domElement)
const cam=new T.OrthographicCamera(-5,5,2.8125,-2.8125,.1,80);cam.position.z=16
let seed=741;function rnd(){return (seed=seed*16807%2147483647)/2147483647}
const world=new T.Scene(),heads=[],eyes=[],geo=new T.SphereGeometry(1,36,26)
const texture=document.createElement('canvas');texture.width=texture.height=512
const ctx=texture.getContext('2d')
let dat=ctx.createImageData(512,512)
for(let i=0;i<dat.data.length;i+=4){let n=110+rnd()*140;dat.data.set([n,n,n,255],i)}
ctx.putImageData(dat,0,0)
const wool=new T.CanvasTexture(texture);wool.wrapS=wool.wrapT=T.RepeatWrapping
function group(p,x,y,z){let a=new T.Group();a.position.set(x,y,z);p.add(a);return a}
function ball(p,c,x,y,z,a,b=a,d=a,fur=0,rotation=0){
 const mat=new T.MeshStandardMaterial({color:c,roughness:fur?.99:.65})
 if(fur){mat.bumpMap=wool;mat.bumpScale=.013}
 const o=new T.Mesh(geo,mat);p.add(o);o.position.set(x,y,z);o.scale.set(a,b,d);o.rotation.z=rotation
 if(fur){
 const count=Math.floor(8500*a*b+200),pts=[],colors=[],col=new T.Color(c)
 for(let i=0;i<count;i++){
 let t=2*Math.PI*rnd(),v=rnd()*2-1,k=Math.sqrt(1-v*v),u=Math.cos(t)*k,w=Math.sin(t)*k
 let l=(.16+.84*rnd())*fur
 pts.push(u,v,w,u*(1+l/a)+.014*(rnd()-.5),v*(1+l/b)+.019*(rnd()-.5),w*(1+l/d))
 const light=.46+(.9*v-.47*u+.6*w)*.43+rnd()*.65
 const r=col.r*light+.038,g=col.g*light+.018,bl=col.b*light+.01
 colors.push(r,g,bl,r,g,bl)
 }
 let geometry=new T.BufferGeometry()
 geometry.setAttribute('position',new T.Float32BufferAttribute(pts,3));geometry.setAttribute('color',new T.Float32BufferAttribute(colors,3))
 o.add(new T.LineSegments(geometry,new T.LineBasicMaterial({vertexColors:true,transparent:true,opacity:.36,depthWrite:false})))
 }
 return o
}
function line(p,c,rad,...coords){
 const pts=coords.map(v=>new T.Vector3(...v))
 const a=new T.Mesh(new T.TubeGeometry(new T.CatmullRomCurve3(pts),22,rad,9,false),new T.MeshStandardMaterial({color:c}))
 p.add(a);for(const v of [pts[0],pts.at(-1)])ball(p,c,v.x,v.y,v.z,rad)
}
function eye(p,x,y,z,r,iris){
 ball(p,0xfffefa,x,y,z,r,r*1.14,r*.91)
 const node=group(p,x,y,z);eyes.push(node)
 ball(node,iris,0,0,r*.812,r*.7,r*.76,r*.24)
 ball(node,0x15101c,0,.005,r*.95,r*.56,r*.62,r*.15)
 ball(node,0xffffff,-r*.17,r*.31,r*1.08,r*.143).material.emissive.set(0xffffff)
 ball(node,0xffffff,r*.18,-r*.14,r*1.11,r*.051)
}
function person(girl){
 const x=0,y=girl?.07:.32
 const root=group(world,x,y,0),skin=girl?0xffbe92:0xe79562,hair=girl?0x381e33:0x632820
 let jacket=girl?0xf27d21:0x176d62
 ball(root,jacket,0,-2.87,0,1.31,1.33,.79,.028)
 ball(root,skin,0,-1.47,0,.37,.8,.42)
 ball(root,jacket,0,-1.61,.14,.82,.33,.74,.032)
 ball(root,girl?0xfead39:0x1e907d,0,-1.79,.16,.78,.26,.7,.024)
 for(let i of [-1,1]){
  line(root,0xffe6c6,.026,[i*.28,-1.88,.8],[i*.305,-2.22,.805],[i*.27,-2.44,.85])
  ball(root,0xfad184,i*.27,-2.43,.85,.047,.09,.04)
 }
 const face=group(root,0,0,0);heads.push(face)
 if(girl)ball(face,hair,0,.01,-.38,1.27,1.5,.9,.026)
 const head=ball(face,skin,0,0,0,1.09,1.36,.98)
 const mesh=head.geometry=geo.clone(),colors=[]
 for(let i=0;i<mesh.attributes.position.count;i++){
  const p=new T.Vector3().fromBufferAttribute(mesh.attributes.position,i)
  const d=Math.hypot((Math.abs(p.x)-.57)*1.3,(p.y+.22)*2.1)
  const blush=Math.max(0,1-d*2.7)*Math.max(0,p.z)
  colors.push(1,1-blush*.64,1-blush*.32)
 }
 mesh.setAttribute('color',new T.Float32BufferAttribute(colors,3));head.material.vertexColors=true
 
 for(const i of [-1,1]){
  ball(face,skin,i*1.05,-.2,0,.285,.325,.216)
  ball(face,0xdf795f,i*1.116,-.206,.166,.134,.18,.066)
  if(girl)ball(face,0xffcd51,i*1.13,-.49,.14,.097)

  line(face,hair,.041,[i*.208,.513,.94],[i*.31,.559,.913],[i*.492,.521,.843],[i*.60,.46,.775])
  for(let n=0;n<3;n++)ball(face,0xc36854,i*(.52+n*.071),-.33+.05*(n%2),.85-n*.045,.024,.021,.022)
 }
 ball(face,girl?0xff916d:0xee7650,0,-.219,1.003,.172,.143,.181,.008)

 for(let i of [-1,1])ball(face,hair,i*.965,.577,0,.215,.65,.468,.025,-i*.17)
 ball(face,hair,0,1.01,-.042,1.141,.665,1.008,.036)
 if(girl){
  for(let i of [-1,1]){
   ball(face,0xff9f35,i*.94,1.15,-.15,.42,.33,.5,.02)
   ball(face,hair,i*1.106,1.415,-.225,.508,.531,.57,.047)
   ball(face,hair,i*.55,1.04,.67,.689,.36,.404,.027,-i*.36)
  }
  for(let i=0;i<5;i++)ball(face,0xffcb37,.79+.128*Math.cos(i*1.2566),.998+.128*Math.sin(i*1.2566),1,.098,.098,.06)
  ball(face,0xfff2d4,.79,.998,1.06,.08)
 }else{
  for(const [a,b,k,z] of [[-.83,1,.36,.41],[-.5,1.29,.49,.58],[.59,1.24,.57,.38],[.14,1.53,.39,.39],[.21,1.12,.51,.71],[-.31,.963,.36,.76]])ball(face,hair,a,b,z,k,k*.771,k*.82,.045,.36)
 }
}
function monster(){
 const root=group(world,0,0,0),milk=0xdbcdf2
 const spline=new T.CatmullRomCurve3([[0,1.98],[.68,1.87],[1.13,1.5],[1.65,.73],[2.28,.08],[2.72,-.84],[2.84,-1.92],[2.65,-2.98],[0,-3.3]].map(([x,y])=>new T.Vector3(x,y,0)))
 const pts=spline.getPoints(86).map(p=>new T.Vector2(p.x,p.y))
 const geom=new T.LatheGeometry(pts.reverse(),92)
 const plush=new T.Mesh(geom,new T.MeshStandardMaterial({color:milk,bumpMap:wool,bumpScale:.035}))
 plush.scale.z=.64;root.add(plush)
 const hairs=[],colors=[]
 for(let n=0;n<92000;n++){
  let t=rnd(),p=spline.getPoint(t),a=rnd()*Math.PI*2,l=.02+.075*rnd(),v=spline.getTangent(t)
  let x=p.x*Math.cos(a),y=p.y,z=p.x*Math.sin(a)*.64
  hairs.push(x,y,z,x-l*v.y*Math.cos(a),y+l*v.x-.03,z-l*v.y*Math.sin(a))
  let light=.27+rnd()*.41+.14*v.x-.11*Math.cos(a)
  for(let i=0;i<2;i++)colors.push(light*.92,light*.77,light*1.25)
 }
 const fluff=new T.BufferGeometry()
 fluff.setAttribute('position',new T.Float32BufferAttribute(hairs,3));fluff.setAttribute('color',new T.Float32BufferAttribute(colors,3))
 root.add(new T.LineSegments(fluff,new T.LineBasicMaterial({vertexColors:true,transparent:true,opacity:.24,depthWrite:false})))
 const face=group(root,0,.84,.30);heads.push(face)
 for(let i of [-1,1]){


 }

 const heart=group(root,-.16,-.95,1.79);heart.rotation.z=.19
 const shape=new T.Shape()
 shape.moveTo(0,.52);shape.bezierCurveTo(-.72,1.28,-1.53,.39,-.8,-.25)
 shape.bezierCurveTo(-.48,-.55,-.15,-.77,0,-.8);shape.bezierCurveTo(.18,-.77,.5,-.51,.8,-.25)
 shape.bezierCurveTo(1.53,.39,.72,1.28,0,.52)
 const pillow=new T.Mesh(new T.ExtrudeGeometry(shape,{depth:.24,bevelSegments:12,bevelSize:.18,bevelThickness:.29,curveSegments:26}),new T.MeshStandardMaterial({color:0xff92bd,bumpMap:wool,bumpScale:.022,emissive:0x471228}))
 heart.add(pillow)
 for(let i of [-1,1]){
  ball(root,milk,i*2.11,-1.6,1.2,.815,1.42,.84,.089,i*.48)
  ball(root,milk,i*1.44,-2.05,1.96,1.28,.715,.64,.088,i*.18)
  for(let k=0;k<3;k++)ball(root,milk,i*(.66+k*.38)-.12,-1.74+k*.19+(i>0?.23:0),2.44,.264,.482,.34,.058,i*.52)
 }
}
let current
function setup(id){
 world.clear();eyes.length=heads.length=0;current=id;seed=741
 world.add(new T.HemisphereLight(0xfff7f1,0xffcdc8,id!==13?1.54:1.13))
 function lamp(x,y,z,c,p){const l=new T.DirectionalLight(c,p);l.position.set(x,y,z);world.add(l)}
 lamp(-4,7,5,0xfff4e3,id!==13?2.02:1.56);lamp(5,2,-3,0xffe4ce,2.57);lamp(-4,1,-2,0xd3eaff,1.86)
 const bg=document.createElement("canvas");bg.width=960;bg.height=540
 const g=bg.getContext("2d"),grad=g.createRadialGradient(560,300,30,460,310,615)
 grad.addColorStop(0,id===10?'#ff7754':id===20?'#fbb2ba':'#fffbfc');grad.addColorStop(1,id===10?'#92102f':id===20?'#833498':'#c3c6f9')
 g.fillStyle=grad;g.fillRect(0,0,960,540)
 world.background=new T.CanvasTexture(bg);world.background.colorSpace=T.SRGBColorSpace
 if(id===13)monster();else person(id===20)
}
const crop=document.createElement('canvas');crop.width=352;crop.height=416
window.frame=(id,x,y,base)=>{
 if(current!==id)setup(id)
 heads.forEach((head,i)=>head.rotation.set(y*(id===13?.073:.235),x*(id===13?.19:.48),-.081*x+(id===13?.075:id===10?-.067:.073),'YXZ'))
 eyes.forEach((p,i)=>p.rotation.set(y*(id===13?.35:.28),x*(id===13?.39:.32)+(i%2?-.032:.032),0,'YXZ'))
 ren.render(world,cam)
 if(base)return ren.domElement.toDataURL('image/jpeg',.94)
 crop.getContext('2d').drawImage(ren.domElement,-304,-16)
 return crop.toDataURL('image/jpeg',.91)
}









