import test from 'node:test'
import assert from 'node:assert/strict'
import {collect,breakdown} from './growth.mjs'
const initial=()=>({schema:1,assets:{},points:[{time:'2026-12-20T00:00:00Z',zip:0,msi:0}],weeks:{}})
const pkg=(id,download_count,type='zip')=>({id,download_count,name:'DeskAlive-0.8.0-win-x64.'+type})
const update=(h,assets,usage,day=22,stars=3)=>collect(h,[[{assets},{draft:true,assets:[pkg(99,100)]}]],{stargazers_count:stars},usage,new Date('2026-12-'+day+'T05:00:00Z'))
test('replacement, delayed counts, absent assets and unrelated files',()=>{
 const h=initial()
 update(h,[pkg(1,12),pkg(2,8,'msi'),pkg(3,60,'mp4')])
 update(h,[pkg(1,10),pkg(2,8,'msi')])
 update(h,[pkg(4,3),pkg(5,1,'msi')])
 update(h,[pkg(4,3),pkg(5,1,'msi')],null,23,1)
 assert.deepEqual(breakdown(h),[['0.8.0',{zip:15,msi:9}]])
 assert.equal(h.points.at(-1).stars,1)
 assert.equal(h.points[1].zip,12)
})
test('outage, delayed weekly totals, Monday boundary',()=>{
 const h=initial(),start='2026-12-21'
 const report=active=>({weeks:[{start,first:1,active}]})
 update(h,[pkg(1,2)],report(8))
 update(h,[pkg(1,2)],null)
 update(h,[pkg(1,2)],report(2))
 assert.equal(h.weeks[start].active,8)
 assert.equal(h.points.at(-1).active,null)
 update(h,[pkg(1,2)],{weeks:[...report(10).weeks,{start:'2026-12-28',first:0,active:1}]},28)
 assert.equal(h.weeks[start].active,10)
 assert.equal(h.points.at(-1).active,1)
})
test('invalid input stops publication',()=>{
 for(const a of [[],[pkg(2,-1)],[pkg(3,'1')]])assert.throws(()=>update(initial(),a))
})
