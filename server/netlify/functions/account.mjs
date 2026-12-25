import {headers} from '../../http.mjs'
import {getStore} from '@netlify/blobs'
import {account} from '../../account.mjs'
export const config={rateLimit:{action:'rate_limit',aggregateBy:['ip','domain'],windowLimit:60,windowSize:60}}
export default async req=>{
 try{return await account(getStore({name:'take-a-break-accounts-v1',consistency:'strong'}),req)}
 catch{return Response.json({error:'Service unavailable. Try again.'},{status:503,headers})}
}