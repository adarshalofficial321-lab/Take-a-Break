import {account} from './server/account.mjs'
import {randomBytes} from 'node:crypto'
import assert from 'node:assert/strict'
const rows=new Map()
const store={
 async getWithMetadata(k){return structuredClone(rows.get(k))},
 async setJSON(k,data,opts){
   if(opts.onlyIfNew?rows.has(k):rows.get(k)?.etag!==opts.onlyIfMatch)return {modified:false}
   rows.set(k,{data:structuredClone(data),etag:Math.random().toString()});return {modified:true}
 }
}
const username='test'+randomBytes(9).toString('hex'),password=randomBytes(18).toString('hex')
const base={username,password,limit:100,email:username+'@example.invalid',device:'1'.repeat(32),platform:'Windows'}
let now=Date.now()
async function call(body,token,status=200){
 const req=new Request('https://localhost/',{method:'POST',headers:{'content-type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},body:JSON.stringify({username,...body})})
 const res=await account(store,req,now)
 assert.equal(res.status,status)
 assert.equal(res.headers.get('cache-control'),'no-store')
 return res.json()
}
const u=await call({...base,action:'signup'})
assert.equal(u.connected,false)
await call({...base,action:'login',password:'incorrect-password'},null,401)
const v=await call({...base,device:'2'.repeat(32),platform:'Android',action:'login'})
assert.equal((await call({action:'sync',date:u.date,count:50},v.token)).total,0)
await call({action:'connect'},u.token);await call({action:'connect'},v.token)
await Promise.all([call({action:'sync',date:u.date,count:20},u.token),call({action:'sync',date:u.date,count:12},v.token)])
assert.equal((await call({action:'sync',date:u.date,count:8},v.token)).total,32)
await call({action:'limit',limit:60},u.token)
now+=23*3600000
assert.equal((await call({action:'sync',date:u.date,count:20},u.token)).limit,100)
now+=3600000
const state=await call({action:'sync',date:u.date,count:20},u.token)
assert.equal(state.limit,60);assert.equal(state.total,0)
await call({action:'password',password,next:password},v.token,400)
const changed=await call({action:'password',password,next:password+'z'},v.token)
assert.match(changed.token,/^[0-9a-f]{64}$/)
assert.notEqual(changed.token,v.token)
assert.equal(changed.connected,true)
assert.deepEqual(changed.devices,[{platform:"Android",count:0,here:true}])
await call({action:'sync'},v.token,401)
await call({action:'sync'},u.token,401)
await call({action:'logout'},changed.token)
await call({action:'sync'},changed.token,401)
await call({...base,action:'signup',username:'other',password:'twelve-chars'},null,400)
await call({...base,action:'login',device:[base.device]},null,400)
await call({action:'sync',extra:'🌲'.repeat(1100)},null,413)
assert.equal((await account(store,new Request('https://localhost/'))).status,405)
assert.equal((await account(store,new Request('https://localhost/',{method:'POST',body:'{}'}))).status,415)
const other=await call({...base,action:'signup',username:'other'})
await call({action:'sync'},other.token,401)
const row=rows.values().next().value
row.data.failures=Array(5).fill(now)
const login={...base,action:'login',password:password+'z'}
await call(login,null,429)
now+=61000
const restored=await call(login)
assert.equal(rows.values().next().value.data.failures,undefined)
now+=91*86400000
await call({action:'sync'},restored.token,401)
console.log('PASS account isolation, signup, view-only, sync, delayed limit, rotation, revocation, logout, expiry, throttling, request limits and headers')