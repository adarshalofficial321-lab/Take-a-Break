import {sync} from './server/sync.mjs'
import assert from 'node:assert/strict'
const rows=new Map()
const store={
 async get(k){return rows.get(k)??null},
 async getWithMetadata(k){return rows.has(k)?{data:rows.get(k),etag:rows.get(k)}:null},
 async set(k,v,opts){
  if(opts.onlyIfNew?rows.has(k):opts.onlyIfMatch!==rows.get(k))return {modified:false}
  rows.set(k,v);return {modified:true}
 }
}
const run=(device,count,date='20261224',limit=100)=>sync(store,{device,date,count,limit})
assert.equal((await run('phone',1)).status,400)
await run('pc',0)
await run('phone',12)
await run('pc',20)
await run('phone',72)
const result=await (await run('pc',28)).json()
assert.equal(result.pc+result.phone,100)
assert.equal((await (await run('phone',12)).json()).phone,72)
assert.equal((await run('pc',28,undefined,101)).status,400)
assert.equal((await run('phone',-1)).status,400)
assert.equal((await run('phone',1,'a/b')).status,400)
const next=await (await run('phone',0,'20261225')).json()
assert.equal(next.pc+next.phone,0)
await Promise.all([1,5,2,3].map(n=>run('pc',n,'20261225')))
assert.equal(rows.get('20261225/pc'),'5')
console.log('Passed: 12+20+60+8, retry, locked cap, validation, midnight, concurrent updates')
