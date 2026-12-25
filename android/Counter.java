package local.reelguard.app;
import android.content.*;
import android.os.*;
import android.security.keystore.*;
import android.util.Base64;
import java.net.*;
import java.io.*;
import java.util.*;
import java.text.SimpleDateFormat;
import java.security.KeyStore;
import javax.crypto.*;
import javax.crypto.spec.GCMParameterSpec;
import org.json.*;

class Counter {
 static final String YT="com.google.android.youtube",IG="com.instagram.android";
 static final TimeZone ZONE=TimeZone.getTimeZone("Asia/Kolkata");
 static SharedPreferences p;
 static boolean busy,dirty;
 static long lastAttempt;
 static final Handler main=new Handler(Looper.getMainLooper());
 static final Runnable upload=()->sync(null);
 static void init(Context c){
   p=c.getSharedPreferences("account-v7",0);
   if(!p.contains("device"))p.edit().putString("device",UUID.randomUUID().toString().replace("-","")).apply();
   reset();
 }
 static String str(String k){return p.getString(k,"");}
 static boolean connected(){return get("limit")>0&&p.getBoolean("connected",false);}
 static boolean enabled(String app){return connected()&&(YT.equals(app)||IG.equals(app))&&p.getBoolean(app,false);}
 static int get(String key){return p.getInt(key,0);}
 static int total(){return get("phone")+get("pc");}
 static boolean night(){int h=Calendar.getInstance(ZONE).get(Calendar.HOUR_OF_DAY);return h>=22||h<7;}
 static boolean stopped(){return !connected()||night()||total()>=get("limit");}
 static String day(){SimpleDateFormat f=new SimpleDateFormat("yyyyMMdd",Locale.US);f.setTimeZone(ZONE);return f.format(new Date());}
 static void reset(){
   String d=day();if(!d.equals(str("date")))p.edit().putString("date",d).putInt("phone",0).putInt("pc",0).apply();
 }
 static void add(){
   reset();if(stopped())return;
   p.edit().putInt("phone",get("phone")+1).apply();
   if(busy){dirty=true;return;}
   long wait=4000-(SystemClock.elapsedRealtime()-lastAttempt);
   if(wait<=0||total()>=get("limit"))sync(null);
   else{main.removeCallbacks(upload);main.postDelayed(upload,wait);}
 }
 static void refresh(){if(!busy&&(lastAttempt==0||SystemClock.elapsedRealtime()-lastAttempt>=12000))sync(null);}
 interface Done{void result(String error);}
 static void sync(Done done){call("sync",str("username"),"","",0,"",done);}
 static SecretKey key()throws Exception{
   KeyStore ks=KeyStore.getInstance("AndroidKeyStore");ks.load(null);
   String alias="take-a-break-account-v7";
   if(ks.containsAlias(alias))return (SecretKey)ks.getKey(alias,null);
   KeyGenerator gen=KeyGenerator.getInstance("AES","AndroidKeyStore");
   gen.init(new KeyGenParameterSpec.Builder(alias,KeyProperties.PURPOSE_ENCRYPT|KeyProperties.PURPOSE_DECRYPT)
     .setBlockModes(KeyProperties.BLOCK_MODE_GCM).setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE).build());
   return gen.generateKey();
 }
 static String protect(String token)throws Exception{
   Cipher c=Cipher.getInstance("AES/GCM/NoPadding");c.init(Cipher.ENCRYPT_MODE,key());
   return Base64.encodeToString(c.getIV(),2)+"."+Base64.encodeToString(c.doFinal(token.getBytes("UTF-8")),2);
 }
 static String auth()throws Exception{
   String[] pair=str("session").split("\\.");
   Cipher c=Cipher.getInstance("AES/GCM/NoPadding");
   c.init(Cipher.DECRYPT_MODE,key(),new GCMParameterSpec(128,Base64.decode(pair[0],2)));
   return new String(c.doFinal(Base64.decode(pair[1],2)),"UTF-8");
 }
 static void logout(){
   String device=str("device");
   p.edit().clear().putString("device",device).apply();main.removeCallbacks(upload);dirty=false;
   if(Guard.instance!=null)Guard.instance.configure();
 }
 static void call(String action,String user,String password,String mail,int limit,String next,Done done){
   if(busy){if(done!=null)done.result("Sync in progress. Try again shortly.");return;}
   boolean login=action.equals("signup")||action.equals("login");
   if(!login&&get("limit")==0)return;
   busy=true;main.removeCallbacks(upload);reset();lastAttempt=SystemClock.elapsedRealtime();
   int local=get("phone");String date=day(),device=str("device");
   new Thread(()->{
     HttpURLConnection c=null;
     try{
       c=(HttpURLConnection)new URL("https://reelguard-sync-6b2d47.netlify.app/.netlify/functions/account").openConnection();
       c.setInstanceFollowRedirects(false);c.setConnectTimeout(10000);c.setReadTimeout(18000);c.setRequestMethod("POST");
       if(!login)c.setRequestProperty("Authorization","Bearer "+auth());
       c.setRequestProperty("Content-Type","application/json");c.setDoOutput(true);
       JSONObject body=new JSONObject().put("username",user).put("password",password).put("email",mail).put("next",next).put("limit",limit)
         .put("action",action).put("device",device).put("platform","Android").put("date",date).put("count",local);
       try(OutputStream out=c.getOutputStream()){out.write(body.toString().getBytes("UTF-8"));}
       int status=c.getResponseCode();
       if(status==401&&!login){main.post(()->{logout();finish(done,"Sign in again.");});return;}
       if(status==429){main.post(()->finish(done,"Too many requests. Please wait a minute."));return;}
       JSONObject a;
       try(BufferedReader in=new BufferedReader(new InputStreamReader(status==200?c.getInputStream():c.getErrorStream(),"UTF-8"))){a=new JSONObject(in.readLine());}
       if(status!=200){main.post(()->finish(done,a.optString("error","Try again.")));return;}
       if(action.equals("logout")){main.post(()->{logout();finish(done,null);});return;}
       String token=(login||action.equals("password"))?protect(a.getString("token")):str("session");
       String d=a.getString("date"),name=a.getString("username");
       int own=a.getInt("own"),all=a.getInt("total"),cap=a.getInt("limit");
       boolean on=a.getBoolean("connected");
       JSONArray devices=a.getJSONArray("devices");StringBuilder labels=new StringBuilder();
       for(int i=0;i<devices.length();i++){
         JSONObject x=devices.getJSONObject(i);
         if(i>0)labels.append("\n");
         labels.append(x.getBoolean("here")?"This phone":x.getString("platform")).append("   ").append(x.getInt("count"));
       }
       main.post(()->{
         if(d.equals(day())){
           p.edit().putString("username",name).putString("session",token).putString("date",d).putBoolean("connected",on)
             .putInt("limit",cap).putInt("pc",all-own).putInt("phone",Math.max(own,login?0:get("phone")))
             .putString("devices",labels.toString()).putLong("due",a.optLong("due")).putInt("pending",a.optInt("pending"))
             .putLong("last",System.currentTimeMillis()).apply();
           finish(done,null);
         }else finish(done,"Check the phone date and retry.");
       });
     }catch(Exception e){main.post(()->finish(done,"Could not sync. Check your connection and try again."));}
     finally{if(c!=null)c.disconnect();}
   }).start();
 }
 static void finish(Done done,String error){
   busy=false;if(done!=null)done.result(error);
   if(dirty){dirty=false;main.postDelayed(upload,1000);}
 }
}