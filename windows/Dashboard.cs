using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;
using System.Runtime.InteropServices;

partial class Guard {
 static Color C(int n){return Color.FromArgb(255,n>>16,(n>>8)&255,n&255);}
 static readonly Color paper=C(0xf1f4ef),ink=C(0x113d35),gray=C(0x516d65),green=C(0x117554),mint=C(0xa1efc3),light=C(0xe2f4e9),white=Color.White;
 static Font F(float size,bool bold=false){return new Font(bold?"Segoe UI Semibold":"Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel);}
 static void word(Graphics g,string s,float size,Color color,int x,int y,int w,int h,bool bold=false,int align=0){
   using(var f=F(size,bold)) TextRenderer.DrawText(g,s,f,new Rectangle(x,y,w,h),color,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis|(align==1?TextFormatFlags.HorizontalCenter:align==2?TextFormatFlags.Right:TextFormatFlags.Left));
 }
 static void box(Graphics g,Color c,int x,int y,int w,int h,int r){
   if(w<1||h<1)return;
   int d=Math.Min(Math.Min(w,h),r*2);
   using(var b=new SolidBrush(c))using(var p=new GraphicsPath()){
     p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
     p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);
     p.CloseFigure();g.FillPath(b,p);
   }
 }
 static void dot(Graphics g,Color c,int x,int y,int r){
   using(var b=new SolidBrush(c))g.FillEllipse(b,x-r,y-r,r*2,r*2);
 }
 static void brain(Graphics g,float x,float y,float scale,float mood){
   var saved=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
   Color pink=mood>.84f?C(0xb4acb8):mood>.55f?C(0xe5a4ad):C(0xffa6b5);
   Color dark=C(0x472a3a);
   dot(g,pink,33,32,23);dot(g,pink,67,32,23);dot(g,pink,24,49,22);dot(g,pink,76,49,22);
   dot(g,pink,36,59,22);dot(g,pink,64,59,22);dot(g,pink,50,44,25);
   using(var p=new Pen(C(0xbf6d88),3)){
     p.StartCap=p.EndCap=LineCap.Round;
     g.DrawBezier(p,50,17,51,23,44,23,49,30);g.DrawArc(p,12,17,21,16,8,94);g.DrawArc(p,67,17,21,16,79,93);
     p.Color=dark;p.Width=4;
     g.DrawBezier(p,40,57,46,66-18*mood,54,66-18*mood,60,57);
     for(int i=32;i<=68;i+=36){
       p.Width=7;g.DrawLine(p,i,41+4*mood,i,47);
       if(mood<.8)dot(g,white,i-1,42,1);
     }
   }
   dot(g,C(0xe98196),23,54,4);dot(g,C(0xe98196),77,54,4);
   g.Restore(saved);
 }
 static void sparkle(Graphics g,int x,int y,int r){
   using(var b=new SolidBrush(mint))g.FillPolygon(b,new[]{new Point(x,y-r),new Point(x+2,y-2),new Point(x+r,y),new Point(x+2,y+2),new Point(x,y+r),new Point(x-2,y+2),new Point(x-r,y),new Point(x-2,y-2)});
 }
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
 static Icon appIcon(){
   using(var bmp=new Bitmap(64,64)){
     using(var g=Graphics.FromImage(bmp)){g.SmoothingMode=SmoothingMode.AntiAlias;box(g,ink,0,0,64,64,15);brain(g,4,6,.56f,0);}
     var h=bmp.GetHicon();try{return (Icon)Icon.FromHandle(h).Clone();}finally{DestroyIcon(h);}
   }
 }
 class Pill:Button{
   public Color Fill,TextInk;
   public Pill(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;DoubleBuffered=true;}
   protected override void OnPaint(PaintEventArgs e){
     var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);
     bool over=ClientRectangle.Contains(PointToClient(Cursor.Position));
     box(g,over&&Enabled?ControlPaint.Dark(Fill,.055f):Fill,0,0,Width-1,Height-1,12);
     word(g,Text,14,Enabled?TextInk:gray,0,0,Width,Height,true,1);
     if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(6,5,Width-12,Height-10),TextInk,Fill);
   }
 }
 class Toggle:CheckBox{
   public Toggle(){DoubleBuffered=true;Cursor=Cursors.Hand;BackColor=white;AccessibleName="Exit automatically during gaming or editing";}
   protected override void OnPaint(PaintEventArgs e){
     var g=e.Graphics;g.Clear(white);g.SmoothingMode=SmoothingMode.AntiAlias;
     box(g,Checked?green:C(0xadc1b9),2,5,48,26,13);dot(g,white,Checked?37:15,18,10);
     if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
   }
 }
 Pill button(string title,int x,int y,int w,int h,Color bg,Color fg,Color surface,Action click){
   var b=new Pill{Text=title,BackColor=surface,Fill=bg,TextInk=fg};
   b.SetBounds(x,y,w,h);b.Click+=(s,e)=>click();Controls.Add(b);return b;
 }
 Pill home,settings,syncButton;
 Toggle toggle;
 TextBox list;
 bool options;
 string state="";
 void prepare(){
   DoubleBuffered=true;BackColor=paper;ForeColor=ink;Icon=appIcon();Paint+=paintLayout;
   AutoScaleMode=AutoScaleMode.None;
 }
 void refresh(){
   if(cap==0)return;
   lock(gate){
     reset();
     string key=pc+" "+mobile+" "+DateTime.Now.ToString("yyyyMMddHH")+" "+syncStatus+" "+syncing+" "+autoExit;
     key+=connected+" "+pending+" "+cap;
     if(key==state)return;
     state=key;
     syncButton.Enabled=syncing==0;connectButton.Visible=!connected&&!options;toggle.Visible=connected&&!options;
     syncButton.Text=syncing==0?"Sync now":"Syncing...";
     Invalidate();
   }
 }
 void switchTab(bool showOptions){
   options=showOptions;
   home.Fill=options?paper:ink;home.TextInk=options?gray:white;
   settings.Fill=options?ink:paper;settings.TextInk=options?white:gray;
   home.Invalidate();settings.Invalidate();
   foreach(Control c in Controls)if(c.Tag as string=="settings")c.Visible=options;
   toggle.Visible=!options&&connected;connectButton.Visible=!options&&!connected;Invalidate();
 }

 void dashboard(){
   AcceptButton=null;Controls.Clear();ClientSize=new Size(780,604);CenterToScreen();loadNames();
   home=button("Overview",527,21,110,38,ink,white,paper,()=>switchTab(false));
   settings=button("Settings",644,21,108,38,paper,gray,paper,()=>switchTab(true));
   syncButton=button("Sync now",643,548,109,36,white,ink,paper,()=>{requestSync();refresh();});
   toggle=new Toggle{Checked=autoExit};toggle.SetBounds(671,469,53,36);Controls.Add(toggle);
   toggle.CheckedChanged+=(s,e)=>{lock(gate){autoExit=toggle.Checked;save();}refresh();};
   connectButton=button("Connect this device",510,468,215,43,ink,white,white,()=>dispatch("connect"));
   button("Devices",54,174,118,42,light,ink,white,()=>MessageBox.Show(this,devices,"Connected devices")).Tag="settings";
   button("Change password",183,174,176,42,light,ink,white,()=>accountAction(true)).Tag="settings";
   button("Change daily limit",370,174,184,42,light,ink,white,()=>accountAction(false)).Tag="settings";
   button("Sign out",565,174,158,42,ink,white,white,()=>{
     if(MessageBox.Show(this,"Sync first if you have offline counts. Sign out and stop monitoring?","Sign out",MessageBoxButtons.YesNo)==DialogResult.Yes)dispatch("logout");
   }).Tag="settings";
   list=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,Font=F(15),BorderStyle=BorderStyle.None,BackColor=paper,ForeColor=ink,Text=games,Tag="settings"};
   list.SetBounds(69,350,644,95);Controls.Add(list);
   button("Save program list",542,470,184,42,ink,white,white,()=>{
     lock(gate){games=String.Join(", ",list.Text.Split(',','\r','\n').Select(n=>n.Trim()).Where(n=>n.Length>0).Distinct(StringComparer.OrdinalIgnoreCase));loadNames();save();}
     list.Text=games;switchTab(false);
   }).Tag="settings";
   switchTab(false);if(connected&&!monitorStarted){monitorStarted=true;startMonitor();}
   state="";refresh();timer.Start();
 }
 void paintLayout(object sender,PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   brain(g,27,18,.47f,0);word(g,"Take a Break",24,ink,84,19,265,40,true);
   if(cap==0){
     box(g,white,26,81,454,544,23);
     word(g,registering?"Create account":"Sign in",27,ink,52,101,394,44,true);
     word(g,registering?"Use a separate Take a Break password.":"Sign in to view your shared count.",15,gray,52,145,390,26);
     return;
   }
   if(options){
     box(g,white,28,80,724,158,21);
     word(g,"Account   /   "+user,22,ink,54,96,510,35,true);
     word(g,(connected?"Connected":"View only")+"    ·    "+(pending==""?"Limit changes take 24 hours":"New limit: "+pending),15,gray,54,133,665,28);
     box(g,paper,54,173,484,44,12);
     box(g,white,28,252,724,280,21);
     word(g,"Games and editors",22,ink,54,266,560,34,true);
     word(g,"Separate program names with commas. Use the names shown in Task Manager.",15,gray,54,302,674,26);
     box(g,paper,54,338,672,119,12);
     word(g,autoExit?"Automatic exit is on":"Automatic exit is off",15,gray,54,473,470,35,true);
   }else{
     int n=pc+mobile;float ratio=Math.Min(1f,(float)n/cap);
     bool night=localNow().Hour>=22||localNow().Hour<7;
     box(g,ink,28,80,724,190,24);
     word(g,"DAILY LIMIT    /    "+localNow().ToString("ddd, d MMM").ToUpperInvariant(),13,mint,56,100,440,24,true);
     word(g,n+" / "+cap,cap>9999?39:52,white,54,122,460,68,true);
     box(g,C(0x376258),57,202,407,10,5);
     if(n>0)box(g,mint,57,202,Math.Max(10,(int)(407*ratio)),10,5);
     word(g,(n>=cap?"Limit reached":(cap-n)+" left today")+"    ·    Resets at midnight",15,C(0xd2e8df),57,222,450,28);
     dot(g,C(0x1b5046),625,175,79);dot(g,C(0x286354),625,175,65);
     sparkle(g,548,129,9);sparkle(g,698,206,12);sparkle(g,685,112,6);
     brain(g,565,119,1.22f,ratio);
     box(g,white,28,286,354,143,20);
     word(g,"By device",20,ink,52,301,270,31,true);
     using(var p=new Pen(green,2)){
       g.DrawRectangle(p,55,350,18,12);g.DrawLine(p,52,366,76,366);
       g.DrawRectangle(p,58,384,12,20);g.DrawLine(p,62,400,66,400);
     }
     word(g,"This laptop",16,gray,90,339,154,35);word(g,pc.ToString(),19,ink,225,339,130,35,true,2);
     word(g,"Other devices",16,gray,90,376,154,35);word(g,mobile.ToString(),19,ink,225,376,130,35,true,2);
     box(g,white,398,286,354,143,20);
     word(g,"Night break",20,ink,422,301,197,31,true);
     box(g,night?C(0xece9fc):light,626,302,102,28,14);
     word(g,night?"Active now":"Scheduled",13,night?C(0x5b4990):green,626,302,102,28,true,1);
     dot(g,C(0x7f70bc),435,362,12);dot(g,white,441,357,11);
     word(g,"10 PM  –  7 AM IST",22,ink,463,340,255,40,true);
     word(g,night?"Short feeds are paused until 7 AM.":"Short feeds pause every night.",15,gray,422,382,316,30);
     box(g,white,28,445,724,87,20);
     word(g,connected?"Exit automatically during gaming or editing":"View only",18,ink,52,455,600,32,true);
     word(g,connected?"Choose programs in Settings. Reopen Take a Break manually afterward.":"Connect to count short videos on this laptop.",15,gray,52,490,connected?610:435,25);
   }
   bool good=syncStatus.StartsWith("Last sync");
   dot(g,syncing!=0?green:good?C(0x239160):C(0xd08b39),38,566,5);
   word(g,syncing!=0?"Syncing device counts…":good?syncStatus:"Sync unavailable  ·  Counts saved on this laptop",14,gray,53,547,570,37);
 }
}