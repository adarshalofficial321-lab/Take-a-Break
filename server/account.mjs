import {randomBytes,createHash,scrypt,timingSafeEqual} from 'node:crypto'
import {promisify} from 'node:util'
const derive=promisify(scrypt)
const pass=(p,salt)=>derive(p,salt,32,{N:131072,r:8,p:1,maxmem:192*1024*1024})
const hash=s=>createHash('sha256').update(s).digest('hex')
const random=()=>randomBytes(32).toString('hex')
const day=86400000
import {readBody,headers} from './http.mjs'
const reply=(data,status=200)=>Response.json(data,{status,headers})
const fail=(error,status=400)=>reply({error},status)
const validLimit=n=>Number.isInteger(n)&&n>=1&&n<=100000
export async function account(store,req,now=Date.now()){
 if(req.method!=='POST')return fail('JSON POST required',405)
 if(req.headers.get('content-type')?.split(';')[0].trim().toLowerCase()!=='application/json')return fail('JSON required',415)
 const raw=await readBody(req)
 if(raw===null)return fail('Request too large',413)
 let b
 try{b=JSON.parse(raw)}catch{return fail('Invalid request')}
 const username=typeof b?.username==='string'?b.username.trim().toLowerCase():''
 if(!/^[a-z0-9][a-z0-9_.-]{2,31}$/.test(username))return fail('Use 3–32 letters, digits, dots, underscores or hyphens. Start with a letter or number.')
 const {action,device,platform,password,limit,count,date}=b
 const key='user/'+hash(username)
 const auth=['signup','login'].includes(action)
 const bearer=req.headers.get('authorization')||''
 if(!auth&&!/^Bearer [0-9a-f]{64}$/.test(bearer))return fail('Sign in again',401)
 const token=auth?random():bearer.slice(7)
 const session=hash(token)
 if(auth){
   if(!['Windows','Android'].includes(platform)||typeof device!=='string'||!/^[a-f0-9]{32}$/.test(device))return fail('Invalid device')
   if(typeof password!=='string'||password.length>128||password.length<12)return fail('Use a password of 12–128 characters.')
 }
 let fresh,verified,rotated
 if(action==='signup'){
   if(typeof b.email!=='string'||b.email.length>254||!/^\S+@[^@\s]+\.[^@\s]+$/.test(b.email))return fail('Enter a valid email address.')
   if(!validLimit(limit))return fail('Enter a daily limit from 1 to 100000.')
   if([...password].length<15)return fail('Use at least 15 characters.')
   const salt=random()
   fresh={salt,verifier:(await pass(password,salt)).toString('hex'),email:b.email.trim().toLowerCase(),limit,sessions:{},counts:{}}
 }
 for(let attempt=0;attempt<6;attempt++){
   const row=await store.getWithMetadata(key,{type:'json'})
   if(fresh&&row)return fail('Username unavailable. Try another.',409)
   const a=row?.data||fresh
   const failures=(a?.failures||[]).filter(t=>t>now-60000)
   if(action==='login'&&failures.length>=5)return fail('Please wait a minute before trying again.',429)
   async function recordFailure(){
     a.failures=[...failures,now]
     return (await store.setJSON(key,a,{onlyIfMatch:row.etag})).modified
   }
   if(action==='login'&&(!a||a.verifier!==verified)){
     const result=await pass(password,a?.salt||random())
     if(!a||!timingSafeEqual(result,Buffer.from(a.verifier,'hex'))){
       if(a&&!await recordFailure())continue
       return fail('Incorrect username or password.',401)
     }
     verified=a.verifier
   }
   if(!a)return fail('Sign in again',401)
   const previous=JSON.stringify(a)
   delete a.devices
   for(const [k,s] of Object.entries(a.sessions))if(s.until<=now)delete a.sessions[k]
   if(auth){
     delete a.failures
     for(const [k,s] of Object.entries(a.sessions))if(s.id===device)delete a.sessions[k]
     a.sessions[session]={id:device,platform,until:now+90*day,connected:false}
   }
   const s=a.sessions[session]
   if(!s)return fail('Sign in again',401)
   const today=new Date(now+330*60000).toISOString().slice(0,10).replaceAll('-','')
   if(a.date!==today){a.date=today;a.counts={}}
   if(a.pending&&a.pending.due<=now){a.limit=a.pending.value;delete a.pending}
   if(action==='connect')s.connected=true
   else if(action==='sync'&&s.connected){
     if(!Number.isSafeInteger(count)||count<0||count>100000)return fail('Invalid count')
     if(date===today)a.counts[s.id]=Math.max(a.counts[s.id]||0,count)
   }else if(action==='limit'){
     if(!validLimit(limit)||limit===a.limit)return fail('Choose a different limit from 1 to 100000.')
     if(a.pending?.value!==limit)a.pending={value:limit,due:now+day}
   }else if(action==='logout')delete a.sessions[session]
   else if(action==='password'){
     if(failures.length>=5)return fail('Please wait a minute before trying again.',429)
     if(typeof password!=='string'||password.length>128||typeof b.next!=='string'||b.next.length>128||[...b.next].length<15)return fail('New password must be 15–128 characters.')
     if(!timingSafeEqual(await pass(password,a.salt),Buffer.from(a.verifier,'hex'))){
       if(!await recordFailure())continue
       return fail('Current password is incorrect.')
     }
     if(password===b.next)return fail('Choose a different new password.')
     delete a.failures
     rotated=random()
     a.salt=random();a.verifier=(await pass(b.next,a.salt)).toString('hex');a.sessions={[hash(rotated)]:{...s,until:now+90*day}}
   }else if(!auth&&action!=='sync')return fail('Invalid action')
   if(previous!==JSON.stringify(a)){
     const saved=await store.setJSON(key,a,row?{onlyIfMatch:row.etag}:{onlyIfNew:true})
     if(!saved.modified)continue
   }
   if(action==='logout')return reply({ok:true})
   const total=Object.values(a.counts).reduce((x,y)=>x+y,0)
   const devices=Object.values(a.sessions).filter(v=>v.connected).map(v=>({platform:v.platform,count:a.counts[v.id]||0,here:s.id===v.id}))
   return reply({username,token:auth?token:rotated,limit:a.limit,date:today,own:a.counts[s.id]||0,total,connected:s.connected,devices,
     pending:a.pending?.value||0,due:a.pending?.due||0})
 }
 return fail('Busy. Please retry.',409)
}