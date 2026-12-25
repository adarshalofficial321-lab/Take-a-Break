using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Net;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Forms;
using System.Linq;
using System.Security.Cryptography;
using System.Runtime.InteropServices;

partial class Guard : Form {
 static readonly string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ReelGuard");
 static readonly string file=Path.Combine(dir,"account-v7");
 static readonly object gate=new object();
 static string date;
 static int cap,pc,mobile;
 static volatile bool paused;
 static bool autoExit;
 static HashSet<string> heavyNames;
 static string games="Resolve,Premiere Pro,Adobe Premiere Pro,AfterFX,blender,Photoshop,CapCut,FortniteClient-Win64-Shipping,VALORANT-Win64-Shipping,cs2,GTA5,GTA5_Enhanced,Minecraft.Windows,RobloxPlayerBeta,eldenring,RDR2,Cyberpunk2077";
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 NotifyIcon tray=new NotifyIcon();

 System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=3000};

 void quit(){timer.Stop();tray.Visible=false;Application.Exit();}
 void showApp(){Show();WindowState=FormWindowState.Normal;Activate();refresh();}
 static void loadNames(){
   heavyNames=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(var item in games.Split(',')){
     string n=item.Trim();
     if(n.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))n=n.Substring(0,n.Length-4);
     if(n.Length>0&&!n.Equals("Take a Break",StringComparison.OrdinalIgnoreCase))heavyNames.Add(n);
   }
 }
 static bool heavyProgramRunning(){
   if(!autoExit||heavyNames.Count==0)return false;
   int session;
   using(var self=Process.GetCurrentProcess())session=self.SessionId;
   Process[] processes;
   try{processes=Process.GetProcesses();}catch(InvalidOperationException){return false;}
   bool found=false;
   foreach(var p in processes)using(p){
     if(found)continue;
     try{found=heavyNames.Contains(p.ProcessName)&&p.SessionId==session;}
     catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}catch(ArgumentException){}
   }
   return found;
 }
 void tick(){
   if(connected&&heavyProgramRunning()){
     timer.Stop();
     lock(gate){paused=true;save();}
     badge.Hide();tray.Visible=false;
     Application.Exit();return;
   }
   if(DateTime.UtcNow>=due){requestSync();due=DateTime.UtcNow.AddSeconds(badge.Visible?4:45);}
   if(Visible)refresh();
 }
 Guard(bool startupLaunch){
   Text="Take a Break";ClientSize=new Size(506,636);prepare();
   FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
   tray.Icon=Icon;tray.Text="Take a Break";tray.Visible=true;tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)showApp();};
   var menu=new ContextMenuStrip();menu.Items.Add("Open Take a Break",null,(s,e)=>showApp());
   var startupItem=new ToolStripMenuItem("Start with Windows"){CheckOnClick=true};
   menu.Opening+=(s,e)=>startupItem.Checked=startupEnabled();
   startupItem.Click+=(s,e)=>{wantStartup=startupItem.Checked;setStartup();if(startupBox!=null&&!startupBox.IsDisposed)startupBox.Checked=wantStartup;};
   menu.Items.Add(startupItem);
   menu.Items.Add("Exit Take a Break",null,(s,e)=>quit());
   string uninstall=Path.Combine(Application.StartupPath,"unins000.exe");
   if(File.Exists(uninstall)&&String.Equals(Application.StartupPath,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Take a Break"),StringComparison.OrdinalIgnoreCase))
     menu.Items.Add("Uninstall Take a Break",null,(s,e)=>{Process.Start(uninstall);quit();});
   tray.ContextMenuStrip=menu;
   FormClosing+=(s,e)=>{if(cap>0&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
   Directory.CreateDirectory(dir);
   string oldProfile=Path.Combine(dir,"profile");
   if(!File.Exists(file)&&File.Exists(oldProfile)){var old=File.ReadAllLines(oldProfile);if(old.Length>=8)games=old[7];autoExit=old.Length>9&&old[9]=="1";}
   loadDevice();timer.Tick+=(s,e)=>tick();
   if(File.Exists(file)){
     var a=File.ReadAllLines(file);
     try{session=readToken(a[1]);}catch(CryptographicException){loginScreen(false);return;}
     user=a[0];cap=int.Parse(a[2]);date=a[3];pc=int.Parse(a[4]);mobile=int.Parse(a[5]);paused=a[6]=="1";games=a[7];connected=a[8]=="1";autoExit=a[9]=="1";pending=a[10];
     if(paused&&startupLaunch){tray.Visible=false;Environment.Exit(0);}
     if(paused){paused=false;save();}
     dashboard();requestSync();return;
   }
   if(startupLaunch){tray.Visible=false;Environment.Exit(0);}
   loginScreen(false);
 }
 [STAThread] static void Main(string[] args){
   bool created;using(var mutex=new Mutex(true,"Local\\ReelGuard_v1",out created)){
    if(!created){foreach(var p in Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName))if(p.Id!=Process.GetCurrentProcess().Id){using(var ev=EventWaitHandle.OpenExisting("Local\\ReelGuard_show"))ev.Set();break;}return;}
    ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;Application.EnableVisualStyles();
    using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\ReelGuard_show")){
      bool startup=args.Contains("--tray");var f=new Guard(startup);if(startup&&cap>0)f.Shown+=(s,e)=>f.Hide();
      var h=f.Handle;
      ThreadPool.RegisterWaitForSingleObject(signal,(o,t)=>f.BeginInvoke((Action)f.showApp),null,-1,false);
      Application.Run(f);
    }
   }
 }
}