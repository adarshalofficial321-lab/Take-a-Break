using System;
using System.Drawing;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

partial class Guard {
 class Badge:Form{
   public bool block;
   public string label;
   public float progress;
   public IntPtr target;
   public Badge(){
     FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;
     BackColor=Color.FromArgb(18,36,32);
   }
   protected override bool ShowWithoutActivation{get{return true;}}
   protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x80;return p;}}
   protected override void OnMouseDown(MouseEventArgs e){if(block&&GetForegroundWindow()==target)PostMessage(target,0x319,target,(IntPtr)(1<<16));}
   protected override void OnPaint(PaintEventArgs e){
     var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
     float x=block?Width/2-30:6,y=block?Height/2-100:1;
     using(var brush=new SolidBrush(progress>.8?Color.FromArgb(180,166,178):progress>.5?Color.LightPink:Color.FromArgb(255,149,174))){
       foreach(int dx in new[]{6,20,29})foreach(int dy in new[]{3,16})g.FillEllipse(brush,x+dx,y+dy,26,26);
       g.FillEllipse(brush,x+2,y+10,22,23);g.FillEllipse(brush,x+36,y+10,22,23);
     }
     foreach(int dx in new[]{18,37})g.FillEllipse(Brushes.Black,x+dx,y+15+3*progress,6,8-6*progress);
     using(var pen=new Pen(Color.Black,2.6f))g.DrawBezier(pen,x+23,y+31,x+26,y+39-progress*16,x+34,y+39-progress*16,x+39,y+31);
     using(var font=new Font("Segoe UI",block?18:13,FontStyle.Bold))
     using(var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
       g.DrawString(label,font,Brushes.White,block?new RectangleF(0,Height/2-50,Width,140):new RectangleF(64,0,Width-64,46),sf);
   }
 }
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr hwnd,uint msg,IntPtr a,IntPtr b);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr hwnd,out RECT rect);
 [StructLayout(LayoutKind.Sequential)]struct RECT{public int l,t,r,b;}
 Badge badge=new Badge();
 IntPtr previous;
 string current="",savedItem="";
 bool library;
 long libraryAt;
 static readonly Regex shortUrl=new Regex(@"^(?:https?://)?(?:www\.|m\.)?(youtube\.com/shorts/|instagram\.com/reels?/)([\w-]+)",RegexOptions.IgnoreCase);
 static readonly Regex savedUrl=new Regex(@"^(?:https?://)?(?:www\.|m\.)?(?:youtube\.com/(?:playlist\?|feed/playlists)|instagram\.com/(?:[^/]+/)?saved(?:/|$))",RegexOptions.IgnoreCase);
 static string address(IntPtr handle){
   var w=AutomationElement.FromHandle(handle);
   var cond=new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit);
   var toolbar=w.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ToolBar));
   if(toolbar!=null){
     var field=toolbar.FindFirst(TreeScope.Descendants,cond);
     string v=value(field);if(v!=""&&!field.Current.HasKeyboardFocus)return v;
   }
   var doc=w.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document));
   return value(doc);
 }
 static string value(AutomationElement field){
   object pattern;
   if(field==null||!field.TryGetCurrentPattern(ValuePattern.Pattern,out pattern))return "";
   return ((ValuePattern)pattern).Current.Value.Trim();
 }
 static readonly string[] browsers={"chrome","brave","msedge","firefox"};
 void startMonitor(){
   new Thread(()=>{
     while(true){
       Thread.Sleep(550);
       if(paused||!connected)continue;
       IntPtr hwnd=GetForegroundWindow();
       string url="";bool browser;
       try{
         uint pid;GetWindowThreadProcessId(hwnd,out pid);
         using(var proc=Process.GetProcessById((int)pid)){
           browser=browsers.Contains(proc.ProcessName.ToLowerInvariant());
         }
         if(browser)url=address(hwnd);
       }catch{}
       if(!paused&&GetForegroundWindow()==hwnd){
         try{Invoke((Action)(()=>process(hwnd,url)));}catch(InvalidOperationException){return;}
       }
     }
   }){IsBackground=true,Name="Foreground browser",Priority=ThreadPriority.BelowNormal}.Start();
 }
 void process(IntPtr hwnd,string url){
   if(paused||!connected||url==""){badge.Hide();return;}
   if(previous!=hwnd){library=false;savedItem="";previous=hwnd;}
   Match m=shortUrl.Match(url);
   if(!m.Success){
     library=savedUrl.IsMatch(url);libraryAt=DateTime.UtcNow.Ticks;
     badge.Hide();current=savedItem="";return;
   }
   string item=m.Groups[1].Value+m.Groups[2].Value;
   if(library&&DateTime.UtcNow.Ticks-libraryAt<TimeSpan.TicksPerSecond*5)savedItem=item;
   library=false;
   if(item==savedItem||(item.StartsWith("youtube")&&Regex.IsMatch(url,@"[?&]list=(WL|LL)(?:&|$)"))){current="";badge.Hide();return;}
   savedItem="";
   RECT rect;if(!GetWindowRect(hwnd,out rect))return;
   lock(gate){
     reset();
     bool night=localNow().Hour>=22||localNow().Hour<7;
     if(!night&&current!=item&&pc+mobile<cap){pc++;save();requestSync();}
     current=item;
     bool stop=night||pc+mobile>=cap;
     badge.progress=Math.Min(1f,(pc+mobile)/(float)cap);badge.target=hwnd;
     badge.block=stop;badge.label=(stop?(night?"Night break until 7 AM":"Daily limit reached")+"\n":"")+(pc+mobile)+" / "+cap+(stop?" today\nClick to go back":"");
     var bounds=Rectangle.Intersect(Screen.FromHandle(hwnd).Bounds,Rectangle.FromLTRB(rect.l,rect.t,rect.r,rect.b));
     if(bounds.Width<100||bounds.Height<100){badge.Hide();return;}
     badge.Bounds=stop?new Rectangle(bounds.X,bounds.Y+Math.Min(88,bounds.Height/4),bounds.Width,bounds.Height-Math.Min(88,bounds.Height/4)):new Rectangle(bounds.X+(bounds.Width-220)/2,bounds.Y+94,220,46);
     badge.Invalidate();if(!badge.Visible)badge.Show();
   }
 }
}