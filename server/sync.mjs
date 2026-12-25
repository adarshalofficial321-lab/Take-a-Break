export async function sync(store,{device,date,count,limit}){
  const bad=()=>new Response('Invalid request',{status:400})
  if(!['pc','phone'].includes(device)||!/^\d{8}$/.test(date)||typeof date!=='string'||
     !Number.isSafeInteger(count)||count<0||count>100000)return bad()
  let cap=Number(await store.get('limit'))
  if(!cap&&device==='pc'&&Number.isSafeInteger(limit)&&limit>=1&&limit<=100000){
    await store.set('limit',String(limit),{onlyIfNew:true})
    cap=Number(await store.get('limit'))
  }
  if(!cap||count>cap||(device==='pc'&&limit!==cap))return bad()
  const path=date+'/'+device
  const other=date+'/'+(device==='pc'?'phone':'pc')
  for(let attempt=0;attempt<4;attempt++){
    const row=await store.getWithMetadata(path,{type:'text'})
    if(Number(row?.data||0)>=count)break
    const result=await store.set(path,String(count),row?{onlyIfMatch:row.etag}:{onlyIfNew:true})
    if(result.modified)break
  }
  const [mine,theirs]=await Promise.all([store.get(path),store.get(other)])
  const pc=Number((device==='pc'?mine:theirs)||0)
  const phone=Number((device==='phone'?mine:theirs)||0)
  return Response.json({date,limit:cap,pc,phone},{headers:{'Cache-Control':'no-store'}})
}
