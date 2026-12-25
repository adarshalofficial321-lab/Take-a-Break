using System;
using System.IO;
using System.Text;
using System.Net;
using System.Threading;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Security.Cryptography;
using System.Collections.Generic;

partial class Guard {
 const string endpoint="https://reelguard-sync-6b2d47.netlify.app/.netlify/functions/account";
 static string syncStatus="Waiting for sync",user="",session="",device="",pending="",devices="No connected devices";
 static bool connected,monitorStarted;
 static DateTime due=DateTime.MinValue;
 int syncing;
 static DateTime localNow(){return DateTime.UtcNow.AddMinutes(330);}
 static string day(){return localNow().ToString("yyyyMMdd",System.Globalization.CultureInfo.InvariantCulture);}
 static string protect(string s){return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s),null,DataProtectionScope.CurrentUser));}
 static string readToken(string s){return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s),null,DataProtectionScope.CurrentUser));}
 static void save(){
   if(cap<=0||session=="")return;
   File.WriteAllLines(file+".tmp",new[]{user,protect(session),cap.ToString(),date,pc.ToString(),mobile.ToString(),paused?"1":"0",games,connected?"1":"0",autoExit?"1":"0",pending});
   if(File.Exists(file))File.Replace(file+".tmp",file,null);else File.Move(file+".tmp",file);
 }
 static void reset(){if(date!=day()){date=day();pc=mobile=0;save();}}
 static void loadDevice(){
   string f=Path.Combine(dir,"installation");
   if(!File.Exists(f))File.WriteAllText(f,Guid.NewGuid().ToString("N"));
   device=File.ReadAllText(f).Trim();
 }
 class Reply{
   public string username{get;set;}public string token{get;set;}public string date{get;set;}
   public string error{get;set;}public int limit{get;set;}public int own{get;set;}public int total{get;set;}
   public int pending{get;set;}public long due{get;set;}public bool connected{get;set;}public Device[] devices{get;set;}
 }
 class Device{public string platform{get;set;}public int count{get;set;}public bool here{get;set;}}
 static Reply send(string payload,string auth){
   var r=(HttpWebRequest)WebRequest.Create(endpoint);
   r.AllowAutoRedirect=false;r.Timeout=18000;r.ReadWriteTimeout=18000;r.Method="POST";r.ContentType="application/json";
   if(auth!="")r.Headers["Authorization"]="Bearer "+auth;
   var js=new JavaScriptSerializer();
   try{
     using(var stream=r.GetRequestStream()){var data=Encoding.UTF8.GetBytes(payload);stream.Write(data,0,data.Length);}
     using(var res=r.GetResponse())using(var input=new StreamReader(res.GetResponseStream()))return js.Deserialize<Reply>(input.ReadToEnd());
   }catch(WebException ex){
     if(ex.Response==null)throw;
     if((int)((HttpWebResponse)ex.Response).StatusCode==429){ex.Response.Close();return new Reply{error="Too many requests. Wait a minute and try again."};}
     using(var res=ex.Response)using(var input=new StreamReader(res.GetResponseStream()))return js.Deserialize<Reply>(input.ReadToEnd());
   }
 }
 void requestSync(){if(cap>0&&!paused&&syncing==0)dispatch("sync");}
 void dispatch(string action,string name="",string password="",string mail="",int limit=0,string next=""){
   if(syncing!=0){if(action!="sync")MessageBox.Show(this,"Sync is in progress. Try again in a moment.");return;}
   bool login=action=="signup"||action=="login";
   if(!login)reset();
   var auth=login?"":session;
   var json=new JavaScriptSerializer().Serialize(new{action,username=login?name:user,password,email=mail,limit,next,device,platform="Windows",date,count=pc});
   syncing=1;
   if(login)authMessage.Text="Connecting…";
   if(cap>0)refresh();
   ThreadPool.QueueUserWorkItem(_=>{
     Reply result;
     try{result=send(json,auth);if(result==null)throw new IOException();}
     catch{result=new Reply{error="Could not reach the service. Check your connection."};}
     if(IsDisposed||!IsHandleCreated)return;
     try{BeginInvoke((Action)(()=>{
       syncing=0;due=DateTime.UtcNow.AddSeconds(35);
       if(result.error=="Sign in again"||action=="logout"&&result.error==null){clearAccount();return;}
       if(result.error!=null){
         if(login)authMessage.Text=result.error;
         else{syncStatus="Offline";refresh();if(action!="sync")MessageBox.Show(this,result.error);}
         return;
       }
       if(result.limit<=0||result.date==null)return;
       lock(gate){
         if(login||action=="password")session=result.token??session;
         if(login){user=result.username;pc=0;}
         if(result.date!=date)pc=0;
         date=result.date;cap=result.limit;connected=result.connected;
         pc=Math.Max(pc,result.own);mobile=result.total-result.own;
         pending=result.pending>0?result.pending+" from "+new DateTime(1970,1,1).AddMilliseconds(result.due).AddMinutes(330).ToString("dd MMM HH:mm")+" IST":"";
         var labels=new List<string>();
         foreach(var d in result.devices)labels.Add((d.here?"This laptop":d.platform)+"   "+d.count);
         devices=labels.Count==0?"No connected devices":String.Join(Environment.NewLine,labels);
         save();
       }
       syncStatus="Last sync "+DateTime.Now.ToString("HH:mm:ss");
       if(login){setStartup();dashboard();}
       if(connected&&!monitorStarted){monitorStarted=true;startMonitor();}
       refresh();Invalidate();
       if(action=="password")MessageBox.Show(this,"Password changed. Other sessions have been signed out.");
     }));}catch(InvalidOperationException){}
   });
 }
 void clearAccount(){
   connected=false;badge.Hide();timer.Stop();File.Delete(file);session=user="";pc=mobile=cap=0;current="";state="";loginScreen(false);
 }
}