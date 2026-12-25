import {readBody,headers} from '../../http.mjs'
export const config={rateLimit:{action:'rate_limit',aggregateBy:['ip','domain'],windowLimit:60,windowSize:60}}
import {createHash} from 'node:crypto'
import {getStore} from '@netlify/blobs'
import {sync} from '../../sync.mjs'
export default async req=>{
  try{
    const response=await legacy(req)
    for(const [k,v] of Object.entries(headers))response.headers.set(k,v)
    return response
  }catch{return new Response('Service unavailable',{status:503,headers})}
}
async function legacy(req){
  const key=process.env.REELGUARD_DIGEST
  const bearer=req.headers.get('authorization')||''
  const digest=createHash('sha256').update(bearer.slice(7)).digest('hex')
  if(req.method!=='POST'||!key||!bearer.startsWith('Bearer ')||digest!==key)
    return new Response('Denied',{status:403})
  const raw=await readBody(req)
  if(raw===null)return new Response('Request too large',{status:413})
  let data
  try{data=JSON.parse(raw)}catch{return new Response('Invalid request',{status:400})}
  if(typeof data?.profile!=='string'||!/^[a-f0-9]{32}$/.test(data?.profile||''))return new Response('Invalid profile',{status:400})
  const store=getStore({name:'reelguard-'+data.profile,consistency:'strong'})
  if(data.device==='ping')return Response.json({ready:true,initialized:!!(await store.get('limit'))})
  return sync(store,data)
}