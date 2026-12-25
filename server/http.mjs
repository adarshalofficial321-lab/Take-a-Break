export const headers={'Cache-Control':'no-store','X-Content-Type-Options':'nosniff','Content-Security-Policy':"default-src 'none'; frame-ancestors 'none'",'Referrer-Policy':'no-referrer'}
export async function readBody(req){
 const max=4096
 if(Number(req.headers.get('content-length'))>max)return null
 if(!req.body)return ''
 const reader=req.body.getReader(),bytes=new Uint8Array(max)
 let size=0
 try{
   for(;;){
     const {done,value}=await reader.read()
     if(done)break
     if(size+value.byteLength>max){await reader.cancel();return null}
     bytes.set(value,size);size+=value.byteLength
   }
 }finally{reader.releaseLock()}
 return new TextDecoder().decode(bytes.subarray(0,size))
}