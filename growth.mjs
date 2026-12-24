// Run with Node 20+ from the repository root. Only public aggregates go into Git.
import fs from 'node:fs'
import path from 'node:path'
import {fileURLToPath} from 'node:url'
const read = f => JSON.parse(fs.readFileSync(f,'utf8').replace(/^\uFEFF/,''))
const integer = n => Number.isSafeInteger(n) && n>=0
const date = t => new Date(t).toISOString().slice(0,10)
const monday = t => date(Date.parse(date(t)) - ((new Date(t).getUTCDay()+6)%7)*86400000)
const fmt = n => n.toLocaleString('en-US')
const sum = list => list.reduce((n,x)=>n+x,0)
const version = /^\d+\.\d+\.\d+$/
export function breakdown(h){
  const rows = {}
  for(const a of Object.values(h.assets)){
    if(!version.test(a.version)||!['zip','msi'].includes(a.type)||!integer(a.count))throw Error('Invalid ledger')
    const row=rows[a.version]??={}
    row[a.type]=(row[a.type]??0)+a.count
  }
  return Object.entries(rows).sort(([a],[b])=>b.localeCompare(a,'en',{numeric:true}))
}
export function collect(h,releases,repo,usage,now=new Date()){
  const time=now.toISOString(), week=monday(time)
  if(h.schema!==1||!h.points.length||time<h.points.at(-1).time||!integer(repo.stargazers_count))throw Error('Check history or API')
  let found=0
  h.macAssets??={}
  h.macWeeks??={}
  for(const r of releases.flat().filter(x=>!x.draft)){
    for(const a of r.assets){
      const tag=/^macos-v(\d+\.\d+\.\d+)(?:-preview\.\d+)?$/.exec(r.tag_name)
      if(tag&&['DeskAlive-macOS-Preview.zip','DeskAlive-macOS.zip'].includes(a.name)){
        if(!integer(a.id)||!integer(a.download_count))throw Error('Invalid Mac counter')
        const old=h.macAssets[a.id]
        h.macAssets[a.id]={version:old?.version??tag[1],count:Math.max(old?.count??0,a.download_count)}
        continue
      }
      const m=/^DeskAlive-(\d+\.\d+\.\d+)-win-x64\.(zip|msi)$/.exec(a.name)
      if(!m)continue
      if(!integer(a.id)||!integer(a.download_count))throw Error('Invalid counter')
      const old=h.assets[a.id]
      // Each uploaded asset has an independent counter. Never drop retired IDs.
      h.assets[a.id]={version:old?.version??m[1],type:old?.type??m[2],count:Math.max(old?.count??0,a.download_count)}
      found++
    }
  }
  if(!found)throw Error('No Windows packages')
  const rows=breakdown(h)
  const zip=sum(rows.map(([,r])=>r.zip??0)),msi=sum(rows.map(([,r])=>r.msi??0))
  const last=h.points.at(-1)
  if(zip<last.zip||msi<last.msi)throw Error('Incomplete history')
  const mac=sum(Object.values(h.macAssets).map(a=>a.count))
  if(!integer(mac)||mac<(last.mac??0))throw Error('Incomplete Mac history')
  let fresh=false,macFresh=false
  if(Array.isArray(usage?.weeks))for(const w of usage.weeks){
    if(!w||!/^\d{4}-\d\d-\d\d$/.test(w.start)||!Number.isFinite(Date.parse(w.start))||
       w.start<'2026-12-21'||w.start>week||monday(w.start)!==w.start||
       !integer(w.active)||!integer(w.first)||w.first>w.active)continue
    const m=w.mac,prev=h.macWeeks[w.start]
    if(m&&integer(m.active)&&integer(m.first)&&m.first<=m.active&&
       (!prev||m.active>=prev.active&&m.first>=prev.first)){
      h.macWeeks[w.start]={active:m.active,first:m.first}
      if(w.start===week)macFresh=true
    }
    const old=h.weeks[w.start]
    if(old&&(old.active>w.active||old.first>w.first))continue
    h.weeks[w.start]={active:w.active,first:w.first}
    if(w.start===week)fresh=true
  }
  h.points.push({time,zip,msi,mac,macActive:macFresh?h.macWeeks[week].active:null,stars:repo.stargazers_count,active:fresh?h.weeks[week].active:null,packages:Object.fromEntries(Object.entries({...h.assets,...h.macAssets}).map(([id,a])=>[id,a.count]))})
  return h
}
const ink='#201a45',purple='#6541df',sea='#08786e',gold='#a55704'
function label(x,y,s,size=16,c=ink,weight=500,anchor='start'){
  return `<text x="${x}" y="${y}" font-size="${size}" font-weight="${weight}" fill="${c}" text-anchor="${anchor}">${s}</text>`
}
const box=(x,y,w,h,fill,r=12)=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${fill}"/>`
function chart(x,y,w,title,color,series,caption,bars=false){
  const last=series.at(-1)?.[1],max=Math.max(1,...series.map(p=>p[1]))
  const step=Math.ceil(max/4), height=128, bottom=y+232, l=x+66,r=x+w-32
  const days=series.map(([t])=>Date.parse(t)), span=days.at(-1)-days[0]
  const pad=bars?Math.min(32,(r-l)/series.length/2):0
  const points=series.map(([,v],i)=>[Math.round(span?l+pad+(r-l-2*pad)*(days[i]-days[0])/span:(l+r)/2),Math.round(bottom-height*v/(4*step))])
  let s=box(x,y,w,286,'white',18)+label(x+25,y+38,title,21,ink,700)+label(x+w-25,y+48,last==null?'—':fmt(last),34,color,700,'end')+label(x+25,y+68,caption,15,'#605b77')
  for(let i=0;i<=4;i++){
    const yy=bottom-i*height/4
    s+=label(l-11,yy+5,fmt(step*i),14,'#635e76',500,'end')+`<path d="M${l} ${yy}H${r}" stroke="#e9e7f2"/>`
  }
  if(!series.length)return s+label((l+r)/2,bottom-55,'Awaiting reports',16,ink,500,'middle')
  if(!bars){
    const d='M'+points.map(p=>p.join(' ')).join('L')
    s+=`<path d="${d}V${bottom}H${points[0][0]}Z" fill="${color}" opacity=".085"/><path d="${d}" fill="none" stroke="${color}" stroke-width="3.5" stroke-linejoin="round"/>`
  }
  points.forEach(([px,py],i)=>{
    const tip=`<title>${series[i][0]} · ${series[i][1]}</title>`
    s+='<g>'+tip+(bars?box(px-pad*.68,py,pad*1.36,bottom-py,color,4):`<circle cx="${px}" cy="${py}" r="${i===points.length-1?5:3}" fill="${color}" stroke="white" stroke-width="1.5"/>`)+'</g>'
  })
  const stamp=t=>t.slice(5,10)+(t.length>10&&span<172800000?' '+t.slice(11,16):'')
  return s+label(l,bottom+30,stamp(series[0][0]),14,'#635e76')+(series.length>1?label(r,bottom+30,stamp(series.at(-1)[0]),14,'#635e76',500,'end'):'')
}
export function charts(h){
  const last=h.points.at(-1),week=monday(last.time)
  const recent=h.points.slice(-60)
  const weeks=Object.entries(h.weeks).sort().slice(-12)
  const first=weeks.length<2
  const usage=first?h.points.filter(p=>p.active!=null&&monday(p.time)===week).slice(-60).map(p=>[p.time,p.active]):weeks.map(([k,v])=>[k,v.active])
  const macWeeks=Object.entries(h.macWeeks).sort().slice(-12)
  return `<svg xmlns="http://www.w3.org/2000/svg" width="1040" height="1034" viewBox="0 0 1040 1034" role="img" aria-labelledby="heading" font-family="Segoe UI,Arial,sans-serif">
<title id="heading">DeskAlive · ${last.zip+last.msi+last.mac} downloads · ${last.stars} stars · weekly activity</title>
${box(0,0,1040,1034,'#f1effb',22)}
${box(24,22,992,80,ink,16)}
<path d="M52 56q10 -13 21 0t21 0M52 69q10 -13 21 0t21 0" fill="none" stroke="#baafff" stroke-width="5" stroke-linecap="round"/>
${label(118,71,'DeskAlive   /   Growth',26,'white',700)}
${label(986,68,last.time.slice(0,16).replace('T',' ')+' UTC',17,'#e1dcff',500,'end')}
${chart(24,120,992,'Windows downloads',purple,recent.map(p=>[p.time,p.zip+p.msi]),fmt(last.zip)+' portable ZIP     ·     '+fmt(last.msi)+' installer MSI     ·     cumulative')}
${chart(24,424,486,'GitHub stars',gold,recent.filter(p=>integer(p.stars)).map(p=>[p.time,p.stars]),'Repository total')}
${chart(526,424,490,'Windows activity',sea,usage,first?'Active reports this week · cumulative':'Active reports per week · latest available',!first)}
${chart(24,728,486,'Mac downloads',purple,recent.filter(p=>p.mac!=null).map(p=>[p.time,p.mac]),'Cumulative · includes previews')}
${chart(526,728,490,'Mac activity',sea,macWeeks.map(([k,v])=>[k,v.active]),'Weekly reports · preview 0.1.1 and later',true)}
</svg>\n`
}
export function markdown(h){
  const p=h.points.at(-1),week=monday(p.time),rows=breakdown(h)
  const val=n=>n==null?'—':fmt(n)
  const macRows=new Map()
  for(const a of Object.values(h.macAssets)){
    if(!version.test(a.version)||!integer(a.count))throw Error('Invalid Mac ledger')
    macRows.set(a.version,(macRows.get(a.version)??0)+a.count)
  }
  const lines=[
    '# DeskAlive · داشبورد رشد',
    '**'+fmt(p.zip+p.msi+p.mac)+' دانلود**　 ·　 **'+fmt(p.stars)+' ستاره**　 ·　 '+p.time.slice(0,16).replace('T',' ')+' UTC',
    ['| سیستم‌عامل | دانلود تجمعی | اولین گزارش این هفته | گزارش فعال این هفته |','|:--|--:|--:|--:|',
      '| Windows | '+fmt(p.msi+p.zip)+' | '+val(h.weeks[week]?.first)+' | '+val(h.weeks[week]?.active)+' |',
      '| macOS | '+fmt(p.mac)+' | '+val(h.macWeeks[week]?.first)+' | '+val(h.macWeeks[week]?.active)+' |'].join('\n'),
    '![دانلود و فعالیت ویندوز و مک و ستاره‌های گیت‌هاب](Growth.svg)',
    p.active===null?'⚠️ گزارش فعالیت تازه نرسیده. آخرین مقادیر موجود حفظ شده‌اند.':'هفتهٔ جاری هنوز کامل نشده است. زمان‌ها به وقت جهانی هستند.',
    '## دانلود مک',
    ['| نسخه | ZIP |','|:--|--:|',...[...macRows].sort(([a],[b])=>b.localeCompare(a,'en',{numeric:true})).map(([v,n])=>'| '+v+' | '+fmt(n)+' |')].join('\n'),
    'مک ۰٫۱٫۰ گزارش فعالیت نمی‌فرستد. گزارش هفتگی مک از ۰٫۱٫۱ پشتیبانی می‌شود. خط تیره یعنی گزارشی در دسترس نیست.',
    '## دانلود ویندوز به تفکیک نسخه',
    ['| نسخه | نصبی MSI | پرتابل ZIP | مجموع | سهم از دانلودها |','|:--|--:|--:|--:|--:|',
      ...rows.map(([v,r])=>{
        const n=(r.zip??0)+(r.msi??0)
        return '| '+[v,val(r.msi),val(r.zip),fmt(n),(100*n/Math.max(1,p.zip+p.msi)).toFixed(1)+'%'].join(' | ')+' |'
      }),'| **کل** | **'+fmt(p.msi)+'** | **'+fmt(p.zip)+'** | **'+fmt(p.zip+p.msi)+'** | |'].join('\n'),
    '## فعالیت هفتگی',
    ['| هفته UTC | اولین ویندوز | فعال ویندوز | اولین مک | فعال مک | دانلود ویندوز | دانلود مک | ستاره |','|:--|--:|--:|--:|--:|--:|--:|--:|',
    ...[...new Set([...Object.keys(h.weeks),...Object.keys(h.macWeeks),...h.points.map(a=>monday(a.time))])].sort().reverse().map(k=>{
      const w=h.weeks[k],m=h.macWeeks[k],a=h.points.findLast(x=>monday(x.time)===k)
      return '| '+[k,val(w?.first),val(w?.active),val(m?.first),val(m?.active),a?fmt(a.zip+a.msi):'—',val(a?.mac),val(a?.stars)].join(' | ')+' |'
    })].join('\n'),
    '[تاریخچهٔ کامل](growth.json) · [اجرای خودکار](https://github.com/sajadp/deskalive/actions/workflows/weekly-stats.yml) · [حریم خصوصی](README.md#sound-and-privacy)',
    '### روش شمارش',
    'اولین گزارش بعد از فعال‌سازی والپیپر دریافت می‌شود. این اعداد شمارش نصب، دفعات باز کردن برنامه یا کاربران یکتا نیستند. آمار مک و ویندوز جدا محاسبه می‌شود.',
    'دانلودهای آزمایشی و تکراری هم حساب می‌شوند. خط تیره یعنی داده‌ای موجود نیست. برای هر فایل بیشترین شمارندهٔ ثبت‌شده با شناسهٔ گیت‌هاب نگه داشته می‌شود. دانلودهایی که قبل از ثبت از دسترس خارج شده‌اند قابل بازیابی نیستند.',
    'هفته از دوشنبه شروع می‌شود. اولین گزارش زیرمجموعهٔ گزارش‌های فعال است. این اعداد تقریبی‌اند و ممکن است استفادهٔ آفلاین یا گزارش تکراری روی آن‌ها اثر بگذارد.',
    'Download and star charts show the latest 60 snapshots. Early stars are estimated from public GitHub WatchEvent times. The first six download snapshots cover ZIPs only. Activity shows up to 12 weeks, or progress within the first week. Missing periods have no observations. Counts do not identify unique users.',
    '']
  return lines.join('\n\n').trimEnd()+'\n'
}
if(path.resolve(process.argv[1])===fileURLToPath(import.meta.url)){
  const dir=process.argv[2]
  let usage
  try{usage=read(path.join(dir,'activation.json'))}catch{console.warn('Usage unavailable')}
  const h=collect(read('growth.json'),read(path.join(dir,'releases.json')),read(path.join(dir,'repo.json')),usage)
  const svg=charts(h),md=markdown(h)
  fs.writeFileSync('growth.json',JSON.stringify(h,null,2)+'\n')
  fs.writeFileSync('Growth.svg',svg)
  fs.writeFileSync('STATS.md',md)
}
