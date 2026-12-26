import * as T from './three.js'
// Studio portraits. Only the head rotates, and the two desktop clients project
// eyelids, pupils and the smile separately so blinks don't wait for a new pose.
const renderer = new T.WebGLRenderer({antialias:true,preserveDrawingBuffer:true})
renderer.setSize(960,540)
document.body.append(renderer.domElement)
const camera = new T.OrthographicCamera(-5,5,2.8125,-2.8125,.1,80)
camera.position.z = 16
const world = new T.Scene()
let seed, current, head
function rng(){ return (seed=seed*16807%2147483647)/2147483647 }
function group(parent,x=0,y=0,z=0){
  const root = new T.Group()
  root.position.set(x,y,z);parent.add(root)
  return root
}
const round = new T.SphereGeometry(1,38,26)
const detail = new T.SphereGeometry(1,16,12)
const ivory=0xffefcf, honey=0xffbc39
function field(w,h,paint) {
  const tile=document.createElement('canvas')
  tile.width=w;tile.height=h;paint(tile.getContext('2d'))
  const map=new T.CanvasTexture(tile)
  map.wrapS=map.wrapT=T.RepeatWrapping
  return map
}
seed=111
// A repeatable stockinette stitch with a dark loop and a lit ridge.
const knit=field(192,192,c=>{
  c.fillStyle='#414141';c.fillRect(0,0,192,192);c.lineCap='round'
  for(let y=-24;y<216;y+=24)for(let x=-16;x<215;x+=16)for(let side of [-1,1]){
    for(let [w,t] of [[8,'#767676'],[5,'#bdbdbd'],[1.6,'#ebebeb']]){
      c.strokeStyle=t;c.lineWidth=w
      c.beginPath();c.moveTo(x,y+3);c.quadraticCurveTo(x+side*7,y+6,x+side*5,y+20);c.stroke()
    }
  }
})
const felt=field(256,256,c=>{
 const p=c.createImageData(256,256)
 for(let i=0;i<p.data.length;i+=4){const v=80+rng()*168;p.data.set([v,v,v,255],i)}
 c.putImageData(p,0,0)
})
function mesh(p,geo,color,finish=''){
  const opt={color,roughness:.86}
  if(finish==='felt'||finish==='knit'){
    opt.bumpMap=finish==='felt'?felt:knit
    opt.bumpScale=finish==='felt'?.013:.076
  }
  if(finish==='shiny')opt.roughness=.36
  const obj=new T.Mesh(geo,new T.MeshStandardMaterial(opt));p.add(obj)
  return obj
}
function bead(p,color,x,y,z,a,b=a,d=a,tilt=0,finish=''){
  let o=mesh(p,a<.14?detail:round,color,finish)
  o.position.set(x,y,z);o.scale.set(a,b,d);o.rotation.z=tilt
  return o
}
function curve(p,color,width,coords,finish=''){
  const pts=coords.map(v=>new T.Vector3(...v))
  const o=mesh(p,new T.TubeGeometry(new T.CatmullRomCurve3(pts),24,width,10,false),color,finish)
  for(const end of [pts[0],pts.at(-1)])bead(p,color,end.x,end.y,end.z,width)
  return o
}
function surface(p,color,rows,depth=1,finish='',tone=null){
  const profile=new T.CatmullRomCurve3(rows.map(([x,y])=>new T.Vector3(x,y,0)))
  const geo=new T.LatheGeometry(profile.getPoints(56).map(v=>new T.Vector2(v.x,v.y)),72)
  const o=mesh(p,geo,color,finish)
  o.scale.z=depth
  let colors=[],pos=geo.attributes.position
  for(let i=0;i<pos.count;i++){
    let x=pos.getX(i), y=pos.getY(i), z=pos.getZ(i)
    if(tone)colors.push(...tone(x,y,z))
    if(finish==='knit')geo.attributes.uv.setXY(i,geo.attributes.uv.getX(i)*8,y*1.35)
  }
  if(tone){
    geo.setAttribute('color',new T.Float32BufferAttribute(colors,3))
    o.material.vertexColors=true
  }
  return o
}
function daisy(p,x,y,z,size,color=ivory){
  const a=group(p,x,y,z);a.scale.setScalar(size)
  for(let j=0;j<6;j++){
    const t=j*Math.PI/3
    bead(a,color,.57*Math.cos(t),.57*Math.sin(t),0,.46,.31,.235,t)
  }
  bead(a,honey,0,0,.19,.4,.4,.24,0,'shiny')
}
function coat(girl){
  const body=group(world,0,girl?.185:.15)
  const cloth=girl?0xdf4b62:0x187272, hem=girl?0xa82d58:0x0c4851
  const trim=girl?0xff8790:0x42ae99
  // Collar, shoulders and sleeves sit in the same fixed coordinate space.
  bead(body,girl?0xffba8e:0xe79160,0,-.927,0,.365,.54,.39)
  for(const side of [-1,1]){
    const sleeve=group(body,side*.91,-2.27,-.13)
    sleeve.rotation.z=side*.33
    bead(sleeve,cloth,0,-.15,0,.495,1.08,.61,0,'knit')
    for(let i=0;i<2;i++)bead(sleeve,i?trim:ivory,0,-.22-i*.14,0,.516,.064,.644,0,'felt')
  }
  surface(body,cloth,[[0,-3.65],[1,-3.54],[1.075,-2.4],[1.036,-1.92],[.88,-1.44],[.5,-1.21],[0,-1.145]],.72,'knit',
    (x,y)=>{const a=1-.56*Math.exp(-((y+1.25)**2)/.082)-.15*Math.abs(x);return [a,a,a]})
  if(girl){
    // Scalloped double collar, pearl buttons and an embroidered daisy.
    for(const i of [-1,1]){
      bead(body,0xe39c7c,.33*i,-1.429,.46,.44,.255,.22,i*.54)
      bead(body,ivory,.329*i,-1.387,.49,.43,.251,.22,i*.54,'felt')

    }
    curve(body,hem,.058,[[0,-1.58,.65],[0,-1.97,.75],[0,-2.46,.764],[0,-3,.775]])
    for(let i=0;i<3;i++)bead(body,honey,0,-1.91-i*.38,.825,.073,.073,.049,0,'shiny')
    daisy(body,.54,-2.15,.69,.204)
    curve(body,0x569679,.024,[[.54,-2.3,.7],[.52,-2.455,.708],[.45,-2.58,.73]])
    bead(body,0x86c787,.6,-2.42,.71,.12,.061,.041,.5)
    daisy(body,0,-1.56,.77,.15,0xffcb43)
  }else{
    // Rib knit roll neck over raglan seams and a little fox applique.
    surface(body,0x208678,[[0,-1.55],[.55,-1.54],[.645,-1.42],[.626,-1.15],[.55,-1.026],[0,-1.02]],.98,'knit',
      (_,y)=>{let a=.98-.48*Math.max(0,1-Math.abs(y+1.03)*3);return[a,a,a]})
    for(let i=-9;i<=9;i++){
      const a=i*.155
      curve(body,0x309381,.017,[[.61*Math.sin(a),-1.465,.61*Math.cos(a)],[.643*Math.sin(a),-1.359,.638*Math.cos(a)],[.628*Math.sin(a),-1.16,.616*Math.cos(a)]])
    }
    for(let side of [-1,1]){
      curve(body,0x228575,.021,[[side*.545,-1.361,.421],[side*.755,-1.66,.47],[side*.834,-2.26,.5],[side*.841,-2.85,.5]])
    }
    const patch=group(body,0,-2.164,.79)
    for(let i of [-1,1]){
      bead(patch,0xf57c29,i*.225,.164,0,.106,.18,.061,-i*.38)
      bead(patch,0x833434,i*.224,.176,.055,.048,.095,.037,-i*.38)
    }
    bead(patch,0xef7229,0,0,.05,.334,.222,.063,0,'felt')
    for(let i of [-1,1]){
      bead(patch,ivory,i*.142,-.088,.118,.18,.098,.039,i*.38)
      bead(patch,0x331933,i*.128,.023,.139,.028,.04,.031)
    }
    bead(patch,0x321f2a,0,-.091,.164,.046,.035,.02)
  }
}
function person(girl){
  coat(girl)
  const p=head=group(world,0,girl?.315:.37,0)
  const skin=girl?0xffc198:0xf1a371, hair=girl?0x362039:0x55201b
  const lock=girl?0x50283e:0x79301d, warm=girl?0x68334a:0xa94e27
  if(girl)bead(p,hair,0,.06,-.48,1.255,1.39,.94,0,'felt')
  // Plump cheeks, a short chin and a broad forehead. The blush follows
  // the mesh under head turns, using a local (not screen-space) mask.
  surface(p,skin,[[0,-1.167],[.49,-1.105],[.868,-.936],[1.121,-.62],[1.184,-.292],[1.148,.09],[1.135,.51],[1.03,.878],[.83,1.075],[.58,1.232],[0,1.33]],.865,'',
    (x,y,z)=>{
      const def=Math.abs(x)
      const rose=Math.exp(-((def-.689)**2/.073+(y+.379)**2/.032))*Math.max(0,z)
      const occ=.22*Math.exp(-((def-.432)**2/.119+(y+.105)**2/.071))
      const nose=.36*Math.exp(-(x*x/.025+(y+.409)**2/.01))
      const shade=1-occ-nose-.28*Math.max(0,Math.min(1,(y-.35)*4))-.14*Math.max(0,-y-.6)
      return [shade,shade*(1-.62*rose),shade*(1-.37*rose)]
    })
  for(let s of [-1,1]){
    bead(p,skin,1.133*s,-.229,-.02,.244,.268,.24,s*.27)
    bead(p,0xe57960,1.232*s,-.22,.16,.098,.139,.064,s*-.17)
    if(girl)bead(p,honey,s*1.196,-.442,.159,.074,.079,.062,0,'shiny')
    for(let i=0;i<4;i++){
      let x=.586+.074*i
      bead(p,girl?0xcb705b:0xaf5141,s*x,-.39+(i%2)*.059-i*.006,.865*Math.sqrt(1.184**2-x*x)-.002,.016+i*.0015,.017,.024)
    }
    curve(p,hair,girl?.036:.046,[[s*.255,.301,.988],[s*.404,.368,.941],[s*.558,.356,.877],[s*.685,.306,.786]])
    bead(p,hair,s*1.036,.49,.038,.169,.622,.52,-s*.2,'felt')
  }
  bead(p,girl?0xf78c76:0xef7957,0,-.331,1.034,.137,.103,.123,0,'felt')
  bead(p,girl?0xffb899:0xffae76,-.044,-.303,1.145,.037,.016,.014,.28)
  bead(p,hair,0,.867,-.02,1.23,.76,1.031,0,'felt')
  if(girl){
    for(let s of [-1,1]){
      const bun=group(p,s*.997,1.271,-.172)
      bun.rotation.z=-s*.39
      bead(bun,0xc7315a,0,-.19,0,.465,.17,.466)
      bead(bun,hair,0,.122,0,.498,.48,.505,0,'felt')
      for(let j=0;j<4;j++)bead(bun,j===1?lock:hair,.084-.055*j,.309-.123*j,.239,.39,.148,.253,.38,'felt')
      bead(p,lock,s*.991,.294,.512,.125,.538,.127,-s*.31,'felt')
    }
    bead(p,lock,.597,.969,.692,.68,.336,.368,-.574,'felt')
    bead(p,hair,-.442,.975,.704,.789,.411,.403,.36,'felt')
    bead(p,lock,-.192,.888,.953,.585,.249,.235,.493,'felt')
    curve(p,warm,.024,[[-.697,.677,1.014],[-.387,.831,1.159],[-.171,1.051,1.163],[-.101,1.242,1.089]])
    daisy(p,.759,.845,1.02,.245,0xffebce)
    bead(p,honey,.979,.665,.948,.044,.044,.038)
  }else{
    for(const [x,y,z,a,b,d,r,c] of [
       [-.87,.887,.565,.412,.33,.41,.747,hair],[.836,.985,.517,.397,.488,.402,.62,hair],
       [.686,1.303,.414,.516,.321,.514,-.514,lock],[-.451,1.376,.397,.625,.36,.549,.332,lock],
       [-.641,.966,.81,.493,.344,.304,.821,lock],[.304,1.259,.792,.69,.381,.349,-.125,lock],
       [-.104,1.023,.953,.619,.293,.277,.506,0x88341e],[.661,.942,.785,.446,.238,.243,-.699,hair],
       [-.452,.792,.977,.355,.195,.221,.58,lock]
    ])bead(p,c,x,y,z,a,b,d,r,'felt')
    curve(p,hair,.058,[[.104,1.35,.122],[.178,1.601,.22],[.354,1.802,.32],[.55,1.843,.35]])
    curve(p,lock,.046,[[.165,1.44,.201],[.339,1.678,.287],[.603,1.719,.346]])
  }
}
function setup(id){
  seed=27341
  world.clear()
  const palette=id===10?['#ffd790','#f49875','#944353']:id===20?['#ffdfb6','#ee9ea3','#9759a4']:['#fff4ee','#c8c0f1','#8c8ed7']
  const bg=field(960,540,c=>{
    const radial=c.createRadialGradient(397,223,10,492,301,578)
    palette.forEach((v,i)=>radial.addColorStop([0,.52,1][i],v))
    c.fillStyle=radial;c.fillRect(0,0,960,540)
    for(let i=0;i<32;i++){
      const x=rng()*960,y=rng()*540,r=14+142*rng()
      const light=c.createRadialGradient(x,y,0,x,y,r)
      light.addColorStop(0,'rgba(255,235,216,.105)');light.addColorStop(1,'rgba(255,219,196,0)')
      c.fillStyle=light;c.fillRect(x-r,y-r,2*r,2*r)
    }
    for(let [x,y,a] of [[255,177,10],[275,153,4],[684,337,10],[717,326,4],[743,117,6],[207,361,6],[635,76,3]]){
      c.save();c.translate(x,y);c.rotate(.19);c.beginPath()
      c.moveTo(a*.74,0);for(let i=0;i<4;i++){c.quadraticCurveTo(0,0,0,a*(i%2?.74:1));c.rotate(Math.PI/2)}
      c.fillStyle='rgba(255,249,217,.76)';c.fill();c.restore()
    }
  })
  bg.colorSpace=T.SRGBColorSpace;world.background=bg
  world.add(new T.HemisphereLight(0xfff8fa,0xffd7db,1.56))
  function lamp(x,y,z,c,p){const l=new T.DirectionalLight(c,p);l.position.set(x,y,z);world.add(l)}
  lamp(-4,6,6,0xffecd4,1.89);lamp(5,2,-3,0xffd8bc,2.52);lamp(-4,1,-2,0xd3eaff,1.88)
  if(id!==13)person(id===20)
  current=id
}
const crop=document.createElement('canvas');crop.width=352;crop.height=416
window.frame=(id,x,y,base)=>{
  if(current!==id)setup(id)
  if(id!==13)head.rotation.set(y*.211,x*.435,-.07*x+(id===10?-.051:.054),'YXZ')
  renderer.render(world,camera)
  if(base)return renderer.domElement.toDataURL('image/jpeg',.962)
  crop.getContext('2d').drawImage(renderer.domElement,-304,-16)
  return crop.toDataURL('image/jpeg',.908)
}
